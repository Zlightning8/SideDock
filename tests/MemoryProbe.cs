using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;

namespace SideDock.Tests;

internal static partial class Program
{
    // PROCESS_MEMORY_COUNTERS_EX2 on x64. Older Windows versions can reject EX2.
    [StructLayout(LayoutKind.Explicit, Size = 96)]
    struct Counters
    {
        [FieldOffset(0)] public uint Size;
        [FieldOffset(80)] public ulong PrivateWorkingSet;
    }
    [DllImport("kernel32.dll")]
    static extern bool K32GetProcessMemoryInfo(IntPtr process, ref Counters data, uint size);

    static void Snapshot(string stage)
    {
        using var p = Process.GetCurrentProcess();
        var data = new Counters { Size = (uint)Marshal.SizeOf<Counters>() };
        const double mb = 1024 * 1024;
        double resident = K32GetProcessMemoryInfo(p.Handle, ref data, data.Size)
            ? data.PrivateWorkingSet / mb : double.NaN;
        Console.WriteLine($"{stage} MiB privateWS={resident:F1} WS={p.WorkingSet64/mb:F1} " +
            $"commit={p.PrivateMemorySize64/mb:F1} gcCommit={GC.GetGCMemoryInfo().TotalCommittedBytes/mb:F1} " +
            $"allocated={GC.GetTotalAllocatedBytes()/mb:F1} heap={GC.GetTotalMemory(false)/mb:F1} " +
            $"collections={GC.CollectionCount(0)}/{GC.CollectionCount(1)}/{GC.CollectionCount(2)} handles={p.HandleCount}");
    }

    // Opt-in. Read the current shelf, but direct writes to the test directory.
    static void MeasureDock(string mode)
    {
        var source = new Library(Library.Home);
        if (!File.Exists(source.FileName)) throw new FileNotFoundException();
        var shelf = source.Load();
        Check(shelf.Items.Count > 0, "The memory probe needs a non-empty shelf");
        using var host = new DesktopHost(new Library(Temp), shelf,
            new StartupShortcut(Path.Combine(Temp, "startup"), Environment.ProcessPath!));
        var edge = Application.Current.Windows.OfType<EdgeWindow>().Single();
        var dock = edge.Dock;
        Pump(1300);
        Snapshot("startup");
        edge.Reveal(1000);
        Pump(700);
        Snapshot("shown");
        if (mode == "--cycles") {
            MeasureCycles(edge, shelf.Items.Count);
            return;
        }
        if (mode == "--sweep") {
            Sweep(edge, shelf.Items.Count);
            return;
        }
        var gaps = new List<double>();
        var clock = Stopwatch.StartNew();
        double last = 0;
        void Frame(object? sender, EventArgs args)
        {
            double now = clock.Elapsed.TotalMilliseconds;
            if (last > 0 && now - last > 1) gaps.Add(now - last);
            last = now;
        }
        edge.Busy = true;
        CompositionTarget.Rendering += Frame;
        try {
            for (int i = 0; i < 24; i++) {
                if (dock.ItemCenter(i % Math.Min(5, shelf.Items.Count)) is Point center)
                    dock.UpdatePointer(center);
                Pump(100);
            }
        } finally { CompositionTarget.Rendering -= Frame; }
        gaps.Sort();
        if (gaps.Count > 0)
            Console.WriteLine($"WPF frames={gaps.Count} p50={gaps[gaps.Count/2]:F1}ms p95={gaps[gaps.Count*95/100]:F1}ms");
        Snapshot("hover");
        for (int i = 0; i < 6; i++) {
            dock.PreviewHover = true;
            Pump(300);
            Check(edge.Folders.Visible, "Preview did not open");
            dock.PreviewHover = false;
            Pump(60);
            Check(!edge.Folders.Visible, "Preview did not close");
        }
        Snapshot("previews");
        var root = Path.Combine(Temp, "folders");
        for (int i = 0; i < 16; i++) Directory.CreateDirectory(Path.Combine(root, $"Item {i}"));
        var panel = new FolderWindow(_ => { }, edge) { Owner = edge };
        for (int i = 0; i < 12; i++) {
            panel.Present(root, edge.Screen, dock.PointToScreen(dock.PanelBounds.TopLeft), dock);
            for (int j = 0; j < 10; j++) { Pump(25); panel.Poll(); }
            Check(panel.ItemCount == 16, "Folder did not load");
            panel.Dismiss();
            Pump(60);
        }
        panel.Close();
        edge.Busy = false;
        Snapshot("folders");
        Pump(4500);
        Check(!edge.IsVisible, "Keep pointer away from the dock during measurement");
        Snapshot("hidden");
    }

    // The same process must survive all rounds. Sample active rendering separately
    // from the pauses so a hidden dock doesn't skew the callback intervals.
    static void MeasureCycles(EdgeWindow edge, int count)
    {
        var dock = edge.Dock;
        var points = Enumerable.Range(0, count).Select(dock.ItemCenter)
            .Where(p => p.HasValue).Select(p => p!.Value).Take(12).ToArray();
        Check(points.Length >= 2, "Need at least two visible shortcuts");
        using var process = Process.GetCurrentProcess();
        var cpu = process.TotalProcessorTime;
        var gaps = new List<double>(4096);
        var clock = Stopwatch.StartNew();
        double last = 0;
        void Frame(object? sender, EventArgs args)
        {
            double now = clock.Elapsed.TotalMilliseconds;
            if (last > 0 && now - last > 1) gaps.Add(now - last);
            last = now;
        }
        for (int round = 1; round <= 24; round++) {
            last = 0;
            CompositionTarget.Rendering += Frame;
            try {
                edge.Busy = true;
                if (round > 1) { edge.Reveal(0); Pump(300); }
                Check(edge.IsVisible, "Dock failed to reopen");
                foreach (var point in points) { dock.UpdatePointer(point); Pump(38); }
                dock.UpdatePointer(new Point(-100,-100));
                edge.Busy = false;
                for (int step = 0; step < 60 && edge.IsVisible; step++) Pump(25);
                Check(!edge.IsVisible, "Keep pointer away from the dock");
            } finally { CompositionTarget.Rendering -= Frame; }
            Snapshot($"cycle={round}");
            if (round % 6 == 0) {
                Pump(3000);
                Snapshot($"idle={round}");
            }
        }
        gaps.Sort();
        Check(gaps.Count > 0, "No WPF rendering callbacks");
        Console.WriteLine($"frames={gaps.Count} p50={gaps[gaps.Count/2]:F2}ms " +
            $"p95={gaps[gaps.Count*95/100]:F2}ms p99={gaps[gaps.Count*99/100]:F2}ms " +
            $"cpu={(process.TotalProcessorTime-cpu).TotalSeconds:F2}s elapsed={clock.Elapsed.TotalSeconds:F1}s");
    }

    static void Sweep(EdgeWindow edge, int count)
    {
        var dock = edge.Dock;
        var centers = Enumerable.Range(0, count).Select(dock.ItemCenter)
            .Where(p => p.HasValue).Select(p => p!.Value).ToArray();
        Check(centers.Length >= 2, "Need at least two visible shortcuts");
        var clock = Stopwatch.StartNew();
        int moves = 0;
        var timer = new DispatcherTimer(DispatcherPriority.Input) { Interval = TimeSpan.FromMilliseconds(8) };
        timer.Tick += (_, _) => {
            double t = clock.Elapsed.TotalSeconds % 2;
            double index = (centers.Length - 1) * Math.Min(t, 2 - t);
            int i = Math.Min(centers.Length - 2, (int)index);
            dock.UpdatePointer(centers[i] + (centers[i+1] - centers[i]) * (index - i));
            moves++;
        };
        for (int round = 1; round <= 4; round++) {
            if (round > 1) {
                edge.Reveal();
                Pump(500);
                Check(edge.IsVisible, "Dock failed to reopen");
            }
            edge.Busy = true;
            timer.Start();
            try {
                int samples = round == 1 ? 12 : 2;
                for (int i = 0; i < samples; i++) {
                    Pump(5000);
                    Snapshot($"round={round} moving-{i+1} moves={moves}");
                }
            } finally {
                timer.Stop();
                dock.UpdatePointer(new Point(-100,-100));
                edge.Busy = false;
            }
            Pump(1000);
            Check(!edge.IsVisible, "Keep pointer away from the dock");
            Snapshot($"round={round} hidden");
            Pump(round == 1 ? 7000 : 3000);
            Snapshot($"round={round} idle");
        }
    }
}
