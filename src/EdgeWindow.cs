using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32;

namespace SideDock;

// Native pixels are used only at the monitor boundary. The control uses device independent pixels.
internal sealed class EdgeWindow : Window
{
    internal readonly QuickDock Dock = new();
    internal FolderBrowser Folders { get; }
    RemovalEffect? removal;
    internal RemovalEffect Removal => removal ??= new RemovalEffect(this);
    internal Action<Entry> OpenItem { get; set; } = Shell.Open;
    readonly TranslateTransform slide = new();
    readonly DispatcherTimer timer = new(DispatcherPriority.Background);
    readonly Stopwatch watch = Stopwatch.StartNew();
    readonly DispatcherTimer displayDelay = new() { Interval = TimeSpan.FromMilliseconds(400) };
    internal Display Screen { get; private set; }
    internal string? Preferred { get; private set; }
    bool busy;
    internal bool Busy { get => busy || Dock.PreviewHover; set => busy = value; }
    double progress, from, target, started, insideAt, edgeAt = -1, holdUntil;
    double releaseAt;
    long releasedAtBytes;
    bool closed;
    readonly Dictionary<string, string?> folderNames = new(StringComparer.OrdinalIgnoreCase);

    public EdgeWindow(Shelf shelf)
    {
        Folders = new(this);
        Preferred = shelf.MonitorId;
        Screen = Display.Select(Desktop.Screens(), Preferred);
        Title = Tr("App");
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ShowInTaskbar = ShowActivated = false;
        Topmost = true;
        Width = Height = 1;
        Dock.CaptionProvider = item => {
            var name = folderNames.GetValueOrDefault(item.Path);
            return name == null || string.IsNullOrWhiteSpace(item.Title) ? name : item.Title;
        };
        SetItems(shelf.Items);
        Dock.Appearance = shelf.Appearance;
        Dock.DragOutside += (_,e) => Removal.Follow(Dock.PointToScreen(e.Position), e.Item,
            Dock.IconProvider?.Invoke(e.Item), Dock.Appearance);
        Dock.OutsideDragEnded += (_,_) => removal?.Cancel();
        Dock.RenderTransform = slide;
        Content = Dock;
        Desktop.Prepare(this);
        Position();
        displayDelay.Tick += (_,_) => {
            displayDelay.Stop();
            if (!closed) RefreshScreen(Preferred);
        };
        SystemEvents.DisplaySettingsChanged += OnChanged;
        SystemEvents.UserPreferenceChanged += OnChanged;
        timer.Tick += (_,_) => Tick(Desktop.Cursor);
        timer.Interval = TimeSpan.FromMilliseconds(50);
    }

    internal void Start() => timer.Start();

    internal void SetItems(IReadOnlyList<Entry> items)
    {
        Dock.Items = items;
        var paths = items.Select(item => item.Path).ToHashSet(folderNames.Comparer);
        foreach (var old in folderNames.Keys.Where(path => !paths.Contains(path)).ToArray())
            folderNames.Remove(old);
        paths.ExceptWith(folderNames.Keys);
        if (paths.Count == 0) return;
        // Resolve saved entries and folder shortcuts off the UI thread, never during painting.
        _ = Task.Run(() => {
            var names = paths.ToDictionary(path => path, path =>
                FolderCatalog.Resolve(path) is string folder ? FolderCatalog.NameOf(folder) : null);
            Dispatcher.BeginInvoke(() => {
                if (closed || Dock.Items != items) return;
                foreach (var (path, name) in names) folderNames[path] = name;
                if (names.Values.All(name => name == null)) return;
                Dock.Refresh();
                Position();
            });
        });
    }
    void OnChanged(object? sender, EventArgs e) => Dispatcher.BeginInvoke(() => {
        if (closed) return;
        displayDelay.Stop();
        displayDelay.Start();
    });

    internal void RefreshScreen(string? preferred)
    {
        Preferred = preferred;
        var all = Desktop.Screens();
        if (all.Count == 0) { displayDelay.Start(); return; }
        Screen = Display.Select(all, Preferred);
        Dock.ResetInteraction();
        Position();
    }

    internal void Position()
    {
        if (!Dock.PreviewHover) Folders.Dismiss();
        var work = Screen.Work;
        double dpi = Screen.Dpi;
        var available = new Size(work.Width / dpi, work.Height / dpi);
        Dock.Measure(Dock.Appearance.ManualSize ? available : new Size(available.Width * .87, available.Height * .9));
        // Setting Width can synchronously remeasure the dock against the old window height.
        // Keep both dimensions from the same work-area measurement.
        var desired = Dock.DesiredSize;
        Width = desired.Width;
        Height = desired.Height;
        var w = Math.Ceiling(desired.Width * dpi);
        var h = Math.Ceiling(desired.Height * dpi);
        var edge = Dock.Appearance.Edge;
        var left = edge switch {
            DockEdge.Left => work.Left, DockEdge.Right => work.Right - w, _ => work.Left + (work.Width - w) / 2
        };
        var top = edge switch {
            DockEdge.Top => work.Top, DockEdge.Bottom => work.Bottom - h, _ => work.Top + (work.Height - h) / 2
        };
        Desktop.Position(this, left, top, w, h);
        // A DPI change may have applied the system's suggested rectangle during SetWindowPos.
        Desktop.Position(this, left, top, w, h);
        MoveSlide();
    }

    void MoveSlide()
    {
        var edge = Dock.Appearance.Edge;
        double offset = (1 - progress) * (28 + (Dock.Appearance.Horizontal ? Dock.PanelBounds.Height : Dock.PanelBounds.Width));
        slide.X = edge switch { DockEdge.Left => -offset, DockEdge.Right => offset, _ => 0 };
        slide.Y = edge switch { DockEdge.Top => -offset, DockEdge.Bottom => offset, _ => 0 };
    }

    internal void Preview(DockAppearance appearance)
    {
        var previous = Dock.Appearance;
        if (previous == appearance) return;
        Dock.Appearance = appearance;
        if (previous with { Transparency = appearance.Transparency } != appearance) Position();
    }

    internal void Reveal(int holdMs = 1800)
    {
        double now = watch.Elapsed.TotalMilliseconds;
        holdUntil = now + holdMs;
        insideAt = now;
        Change(1, now);
    }

    void Change(double end, double now)
    {
        if (target == end) return;
        from = progress;
        target = end;
        started = now;
        if (end == 1 && !IsVisible) {
            releaseAt = 0;
            Opacity = 0;
            Show();
            Position();
        }
        timer.Interval = TimeSpan.FromMilliseconds(15);
    }

    internal void Tick(Point cursor)
    {
        double now = watch.Elapsed.TotalMilliseconds;
        bool edge = Screen.AtEdge(cursor, Dock.Appearance.Edge);
        if (edge && edgeAt < 0) edgeAt = now;
        if (!edge) edgeAt = -1;
        if (Dock.IsInteracting && Desktop.Cancel) Dock.ResetInteraction();
        if (!Busy && edge && now - edgeAt >= (Desktop.LeftDown ? 45 : 150) && target == 0)
            Reveal(480);

        if (!IsVisible) {
            if (releaseAt > 0 && now >= releaseAt && !Busy && !edge && !Folders.Visible) {
                releaseAt = 0;
                ReleaseIdleMemory();
            }
            return;
        }
        if (Dock.PreviewHover && progress == 1) Folders.Preview();
        else if (Busy || Dock.IsInteracting || progress < 1 || target == 0) Folders.Dismiss();
        else if (Folders.Track(cursor, now, Desktop.Cancel)) insideAt = now;
        var local = PointFromScreen(cursor);
        bool corridor = Screen.NearEdge(cursor, Dock.Appearance.Edge);
        if (Busy || Dock.IsInteracting || corridor || Dock.ContainsPointer(local, 6)) {
            insideAt = now;
            if (target == 0 && !Busy) Change(1, now);
        }
        if (now > holdUntil && now - insideAt > 280 && !Busy) Change(0, now);
        if (progress == target) return;
        double t = Math.Clamp((now - started) / (250 * Math.Abs(target - from)), 0, 1);
        progress = from + (target - from) * (target > from ? 1 - Math.Pow(1 - t, 3) : t * t);
        if (t >= 1) progress = target;
        MoveSlide();
        Opacity = Math.Min(1, progress * 2);
        if (target == 0 && t >= 1) {
            Hide();
            releaseAt = now + 2000;
        }
        if (t >= 1) timer.Interval = TimeSpan.FromMilliseconds(progress == 0 ? 50 : 35);
    }

    void ReleaseIdleMemory()
    {
        // A long animation can leave empty GC segments committed indefinitely when
        // the hidden process stops allocating. Only compact after substantial churn.
        const long threshold = 6 * 1024 * 1024;
        long allocated = GC.GetTotalAllocatedBytes();
        if (allocated - releasedAtBytes < threshold) return;
        var info = GC.GetGCMemoryInfo();
        long retained = info.HeapSizeBytes - info.FragmentedBytes;
        if (Math.Max(GC.GetTotalMemory(false), info.TotalCommittedBytes) - retained < threshold) return;
        releasedAtBytes = allocated;
        GC.Collect(GC.MaxGeneration, GCCollectionMode.Aggressive, blocking: true, compacting: true);
    }

    protected override void OnClosed(EventArgs e)
    {
        closed = true;
        timer.Stop();
        displayDelay.Stop();
        SystemEvents.DisplaySettingsChanged -= OnChanged;
        SystemEvents.UserPreferenceChanged -= OnChanged;
        base.OnClosed(e);
    }
}
