using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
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
        else throw new FileNotFoundException("找不到所在文件夹，请检查磁盘连接和路径。");
    }

    public static string? LinkTarget(string path)
    {
        if (!path.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase) || !File.Exists(path)) return null;
        object? shell = null, link = null;
        try {
            shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell")!);
            link = ((dynamic)shell!).CreateShortcut(path);
            string target = ((dynamic)link).TargetPath;
            return Path.IsPathFullyQualified(target) ? target : null;
        } catch { return null; }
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

    // The jumbo system image list sometimes puts a 32px icon in a mostly empty square.
    // Keep normal icon margins. Only zoom into a substantially padded shell bitmap.
    static BitmapSource TrimShellPadding(BitmapSource source)
    {
        int w = source.PixelWidth, h = source.PixelHeight;
        if (w != h || w < 64 || (source.Format != PixelFormats.Pbgra32 && source.Format != PixelFormats.Bgra32))
            return source;
        byte[] pixels = new byte[w * h * 4];
        source.CopyPixels(pixels, w * 4, 0);
        int x0 = w, y0 = h, x1 = -1, y1 = -1;
        for (int i = 0; i < w * h; i++) {
            if (pixels[4*i+3] < 22) continue;
            int x = i % w, y = i / w;
            x0 = Math.Min(x0,x);
            x1 = Math.Max(x1,x);
            y0 = Math.Min(y0,y);
            y1 = Math.Max(y1,y);
        }
        int side = Math.Max(x1-x0, y1-y0) + 3;
        if (side <= 2 || side > w * .7) return source;
        return new CroppedBitmap(source, new Int32Rect(Math.Clamp((x0+x1-side)/2,0,w-side),
            Math.Clamp((y0+y1-side)/2,0,h-side), side,side));
    }

    internal static BitmapSource? ReadIcon(Entry item)
    {
        if (item.IconPath is string icon && File.Exists(icon)) {
            try {
                if (Path.GetExtension(icon).ToLowerInvariant() is ".png" or ".ico" or ".jpg") {
                    var image = new BitmapImage();
                    image.BeginInit();
                    image.UriSource = new Uri(icon);
                    image.CacheOption = BitmapCacheOption.OnLoad;
                    image.DecodePixelWidth = 160;
                    image.EndInit();
                    image.Freeze();
                    return image;
                }
            } catch { /* Fall back to the shell icon. */ }
        }
        IShellItemImageFactory? factory = null;
        IntPtr bitmap = IntPtr.Zero;
        try {
            var iid = typeof(IShellItemImageFactory).GUID;
            SHCreateItemFromParsingName(item.Path, IntPtr.Zero, ref iid, out factory);
            if (factory.GetImage(new NativeSize { Width = 160, Height = 160 }, 0x05, out bitmap) != 0 || bitmap == IntPtr.Zero)
                return null;
            var source = Imaging.CreateBitmapSourceFromHBitmap(bitmap, IntPtr.Zero, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
            // Some shell handlers return 32-bit DIBs labelled BGR even with an alpha channel.
            if (source.Format == PixelFormats.Bgr32) {
                int stride = source.PixelWidth * 4;
                byte[] pixels = new byte[stride * source.PixelHeight];
                source.CopyPixels(pixels, stride, 0);
                for (int i = 3; i < pixels.Length; i += 4)
                    if (pixels[i] != 0) {
                        source = BitmapSource.Create(source.PixelWidth, source.PixelHeight, 96, 96,
                            PixelFormats.Pbgra32, null, pixels, stride);
                        break;
                    }
            }
            source = TrimShellPadding(source);
            source.Freeze();
            return source;
        } catch { return null; }
        finally {
            if (bitmap != IntPtr.Zero) DeleteObject(bitmap);
            if (factory != null) Marshal.ReleaseComObject(factory);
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
                dispatcher.BeginInvoke(() => {
                    if (images.ContainsKey(item)) { images[item] = icon; refresh(); }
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
    public void Trim(List<Entry> items)
    {
        foreach (var key in new List<Entry>(images.Keys)) if (!items.Contains(key)) images.Remove(key);
    }
    public void Dispose() => queue.CompleteAdding();
}
