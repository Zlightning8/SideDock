using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace SideDock;

internal record Display(string Id, string Device, Rect Bounds, Rect Work, bool Primary, double Dpi)
{
    internal string Label => $"屏幕 {Device.Replace(@"\\.\DISPLAY", "")}    {Bounds.Width:0} × {Bounds.Height:0}" +
                             (Primary ? "   (主屏)" : "");
    internal double Right => Bounds.Right;
    internal bool AtEdge(Point cursor) => Bounds.Contains(cursor) && cursor.X < Right &&
        cursor.X >= Right - Math.Ceiling(2 * Dpi) && cursor.Y < Bounds.Bottom;

    internal static Display Select(List<Display> all, string? preferred) =>
        all.FirstOrDefault(s => s.Id.Equals(preferred, StringComparison.OrdinalIgnoreCase))
        ?? all.FirstOrDefault(s => s.Primary) ?? all.First();
}

internal static class Desktop
{
    [StructLayout(LayoutKind.Sequential)]
    struct NativeRect
    {
        public int Left, Top, Right, Bottom;
        public Rect Area => new(Left, Top, Right - Left, Bottom - Top);
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct MonitorInfo
    {
        public int Size;
        public NativeRect Bounds, Work;
        public uint Flags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string Device;
    }
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct DisplayDevice
    {
        public int Size;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string Name;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string Description;
        public uint Flags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string Id;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string Key;
    }
    [StructLayout(LayoutKind.Sequential)]
    struct NativePoint { public int X, Y; }
    delegate bool Callback(IntPtr monitor, IntPtr dc, IntPtr rect, IntPtr param);

    [DllImport("user32.dll")] static extern bool EnumDisplayMonitors(IntPtr dc, IntPtr clip, Callback cb, IntPtr param);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool GetMonitorInfo(IntPtr monitor, ref MonitorInfo mi);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool EnumDisplayDevices(string device, uint index, ref DisplayDevice info, uint flags);
    [DllImport("shcore.dll")] static extern int GetDpiForMonitor(IntPtr monitor, int type, out uint x, out uint y);
    [DllImport("user32.dll")] static extern bool GetCursorPos(out NativePoint pt);
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
    [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr hwnd, int index);
    [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr hwnd, int index, int style);
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr hwnd, IntPtr after, int x, int y, int w, int h, uint flags);

    internal static List<Display> Screens()
    {
        var list = new List<Display>();
        EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, (monitor, _, _, _) => {
            var mi = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() };
            if (!GetMonitorInfo(monitor, ref mi)) return true;
            var dd = new DisplayDevice { Size = Marshal.SizeOf<DisplayDevice>() };
            // Interface paths distinguish two panels with identical resolutions.
            string id = EnumDisplayDevices(mi.Device, 0, ref dd, 1) && !string.IsNullOrEmpty(dd.Id)
                ? dd.Id : mi.Device;
            double scale = GetDpiForMonitor(monitor, 0, out uint dpi, out _) == 0 ? dpi / 96d : 1;
            list.Add(new(id, mi.Device, mi.Bounds.Area, mi.Work.Area, (mi.Flags & 1) != 0, scale));
            return true;
        }, IntPtr.Zero);
        return list.OrderBy(s => s.Device).ToList();
    }

    internal static Point Cursor => GetCursorPos(out var p) ? new Point(p.X, p.Y) : new Point(-99999, -99999);
    internal static bool LeftDown => (GetAsyncKeyState(1) & 0x8000) != 0;
    internal static bool Cancel => (GetAsyncKeyState(27) & 0x8000) != 0;
    internal static void Prepare(Window window, bool clickThrough = false)
    {
        var hwnd = new WindowInteropHelper(window).EnsureHandle();
        SetWindowLong(hwnd, -20, GetWindowLong(hwnd, -20) | 0x80 | 0x08000000 | (clickThrough ? 0x20 : 0));
    }
    internal static void Position(Window window, double left, double top, double width, double height)
    {
        SetWindowPos(new WindowInteropHelper(window).Handle, new IntPtr(-1),
            (int)Math.Round(left), (int)Math.Round(top), (int)Math.Ceiling(width), (int)Math.Ceiling(height), 0x10);
    }
}
