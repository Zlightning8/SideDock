using System;
using System.Buffers;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace SideDock;

internal static class Shell
{
    public static void Open(Entry entry)
    {
        var start = new ProcessStartInfo(entry.Path) { UseShellExecute = true, Arguments = entry.Arguments ?? "" };
        var folder = entry.WorkingDirectory ?? Path.GetDirectoryName(entry.Path);
        if (Directory.Exists(folder)) start.WorkingDirectory = folder;
        Process.Start(start)?.Dispose();
    }

    public static void Reveal(string path)
    {
        if (File.Exists(path) || Directory.Exists(path))
            Process.Start(new ProcessStartInfo("explorer.exe", "/select,\"" + path + "\"") { UseShellExecute = true })?.Dispose();
        else if (Path.GetDirectoryName(path) is string dir && Directory.Exists(dir)) Open(new(dir));
        else throw new FileNotFoundException(Tr("MissingFolder"));
    }

    public static string? LinkTarget(string path)
    {
        if (!path.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase) || !File.Exists(path)) return null;
        try {
            string target = WithShortcut<string>(path, link => link.TargetPath);
            return Path.IsPathFullyQualified(target) ? target : null;
        } catch { return null; }
    }

    internal static T WithShortcut<T>(string path, Func<dynamic, T> use)
    {
        object? shell = null, link = null;
        try {
            shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell")!);
            link = ((dynamic)shell!).CreateShortcut(path);
            return use(link!);
        }
        finally {
            if (link != null) Marshal.ReleaseComObject(link);
            if (shell != null) Marshal.ReleaseComObject(shell);
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    struct NativeSize { internal int Width, Height; }
    [ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b")]
    interface IShellItemImageFactory
    {
        [PreserveSig] int GetImage(NativeSize size, uint flags, out IntPtr bitmap);
    }
    [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = false)]
    static extern void SHCreateItemFromParsingName(string name, IntPtr context, ref Guid iid,
        [MarshalAs(UnmanagedType.Interface)] out IShellItemImageFactory factory);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr handle);

    internal static BitmapSource? ReadCustom(string path)
    {
        if (FolderIcons.Find(path) is { } preset) return preset.Image;
        if (!File.Exists(path)) return null;
        using var stream = File.OpenRead(path);
        if (Path.GetExtension(path).ToLowerInvariant() == ".ico") {
            var frames = new IconBitmapDecoder(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad).Frames;
            foreach (var frame in frames.OrderByDescending(f => f.PixelWidth).ThenByDescending(f => f.Format.BitsPerPixel))
                if (IconSizing.Fit(frame) is { } icon) return icon;
        } else if (Path.GetExtension(path).ToLowerInvariant() is ".png" or ".jpg" or ".jpeg") {
            // Bound the longer side before Fit pads a portrait or landscape image to a square.
            var frame = BitmapFrame.Create(stream, BitmapCreateOptions.DelayCreation, BitmapCacheOption.None);
            int w = frame.PixelWidth, h = frame.PixelHeight;
            stream.Position = 0;
            var image = new BitmapImage();
            image.BeginInit();
            image.StreamSource = stream;
            image.CacheOption = BitmapCacheOption.OnLoad;
            if (w >= h) image.DecodePixelWidth = Math.Min(256, w);
            else image.DecodePixelHeight = Math.Min(256, h);
            image.EndInit();
            return IconSizing.Fit(image);
        }
        return null;
    }

    internal static BitmapSource? ReadIcon(Entry item)
    {
        if (!string.IsNullOrEmpty(item.IconPath)) {
            try {
                if (ReadCustom(item.IconPath) is { } custom) return custom;
            } catch { /* Fall back to the shell icon. */ }
        }
        IShellItemImageFactory? factory = null;
        try {
            var iid = typeof(IShellItemImageFactory).GUID;
            SHCreateItemFromParsingName(item.Path, IntPtr.Zero, ref iid, out factory);
            var large = Extract(factory, 256);
            if (large != null && large.PixelWidth > 64) return large;
            // The 256px image list sometimes surrounds a 48px icon with a faint
            // square. Request the native small frame to avoid magnifying the square.
            var native = Extract(factory, 48);
            if (native != null && (large == null || native.PixelWidth >= large.PixelWidth * .8)) return native;
            return large;
        } catch { return null; }
        finally {
            if (factory != null) Marshal.ReleaseComObject(factory);
        }
    }

    static BitmapSource? Extract(IShellItemImageFactory factory, int size)
    {
        IntPtr bitmap = IntPtr.Zero;
        try {
            const uint iconOnly = 0x04;
            if (factory.GetImage(new NativeSize { Width = size, Height = size }, iconOnly, out bitmap) != 0 ||
                bitmap == IntPtr.Zero) return null;
            var source = Imaging.CreateBitmapSourceFromHBitmap(bitmap, IntPtr.Zero, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
            // Some shell handlers return 32-bit DIBs labelled BGR even with an alpha channel.
            if (source.Format == PixelFormats.Bgr32) {
                int stride = source.PixelWidth * 4;
                int length = checked(stride * source.PixelHeight);
                byte[] pixels = ArrayPool<byte>.Shared.Rent(length);
                try {
                    source.CopyPixels(pixels, stride, 0);
                    for (int i = 3; i < length; i += 4)
                        if (pixels[i] != 0)
                            return IconSizing.Crop(pixels, source.PixelWidth, source.PixelHeight);
                } finally { ArrayPool<byte>.Shared.Return(pixels); }
            }
            return IconSizing.Fit(source);
        } catch { return null; }
        finally {
            if (bitmap != IntPtr.Zero) DeleteObject(bitmap);
        }
    }
}

// Slow shell extensions and unavailable drives must not hold up the animation.
internal sealed class Icons(Dispatcher dispatcher, Action refresh) : IDisposable
{
    readonly Dictionary<Entry, ImageSource?> images = [];
    readonly BlockingCollection<Entry> queue = new();
    public void Start()
    {
        var worker = new Thread(() => {
            foreach (var item in queue.GetConsumingEnumerable()) {
                var icon = Shell.ReadIcon(item);
                if (icon != null) DockPaint.ShadowBitmap(icon);
                dispatcher.BeginInvoke(() => {
                    if (images.TryGetValue(item, out var current) && current == null) {
                        images[item] = icon;
                        refresh();
                    }
                });
            }
        }) { IsBackground = true, Name = "Shell icons" };
        worker.SetApartmentState(ApartmentState.STA);
        worker.Start();
    }
    public ImageSource? Get(Entry item)
    {
        if (!images.TryGetValue(item, out var icon)) {
            images[item] = null;
            queue.Add(item);
        }
        return icon;
    }
    internal void Set(Entry item, ImageSource image)
    {
        images[item] = image;
        refresh();
    }
    public void Trim(List<Entry> items)
    {
        foreach (var key in new List<Entry>(images.Keys)) if (!items.Contains(key)) images.Remove(key);
    }
    public void Dispose() => queue.CompleteAdding();
}
