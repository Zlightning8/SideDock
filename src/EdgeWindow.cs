using System;
using System.Diagnostics;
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
    bool closed;

    public EdgeWindow(Shelf shelf)
    {
        Folders = new(this);
        Preferred = shelf.MonitorId;
        Screen = Display.Select(Desktop.Screens(), Preferred);
        Title = "侧边快捷栏";
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ShowInTaskbar = ShowActivated = false;
        Topmost = true;
        Width = Height = 1;
        Dock.Items = shelf.Items;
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
        Dock.Measure(new Size(work.Width / dpi * .87, work.Height / dpi * .9));
        Width = Dock.DesiredSize.Width;
        Height = Dock.DesiredSize.Height;
        var w = Math.Ceiling(Width * dpi);
        var h = Math.Ceiling(Height * dpi);
        var left = work.Right - w;
        var top = work.Top + (work.Height - h) / 2;
        Desktop.Position(this, left, top, w, h);
        // A DPI change may have applied the system's suggested rectangle during SetWindowPos.
        Desktop.Position(this, left, top, w, h);
        slide.X = (1 - progress) * Width;
    }

    internal void Preview(DockAppearance appearance)
    {
        var previous = Dock.Appearance;
        if (previous == appearance) return;
        Dock.Appearance = appearance;
        if (previous.IconSize != appearance.IconSize || previous.Spacing != appearance.Spacing ||
            previous.HoverScale != appearance.HoverScale) Position();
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
            Opacity = 0;
            Show();
            Position();
        }
        timer.Interval = TimeSpan.FromMilliseconds(15);
    }

    internal void Tick(Point cursor)
    {
        double now = watch.Elapsed.TotalMilliseconds;
        bool edge = Screen.AtEdge(cursor);
        if (edge && edgeAt < 0) edgeAt = now;
        if (!edge) edgeAt = -1;
        if (Dock.IsInteracting && Desktop.Cancel) Dock.ResetInteraction();
        if (!Busy && edge && now - edgeAt >= (Desktop.LeftDown ? 45 : 150) && target == 0)
            Reveal(480);

        if (!IsVisible) return;
        if (Dock.PreviewHover && progress == 1) Folders.Preview();
        else if (Busy || Dock.IsInteracting || progress < 1 || target == 0) Folders.Dismiss();
        else if (Folders.Track(cursor, now, Desktop.Cancel)) insideAt = now;
        var local = PointFromScreen(cursor);
        bool corridor = Screen.Bounds.Contains(cursor) && cursor.X >= Screen.Work.Right - 22 * Screen.Dpi;
        if (Busy || Dock.IsInteracting || corridor || Dock.ContainsPointer(local, 6)) {
            insideAt = now;
            if (target == 0 && !Busy) Change(1, now);
        }
        if (now > holdUntil && now - insideAt > 280 && !Busy) Change(0, now);
        if (progress == target) return;
        double t = Math.Clamp((now - started) / (250 * Math.Abs(target - from)), 0, 1);
        progress = from + (target - from) * (target > from ? 1 - Math.Pow(1 - t, 3) : t * t);
        if (t >= 1) progress = target;
        slide.X = (1 - progress) * (Dock.PanelBounds.Width + 28);
        Opacity = Math.Min(1, progress * 2);
        if (target == 0 && t >= 1) Hide();
        if (t >= 1) timer.Interval = TimeSpan.FromMilliseconds(progress == 0 ? 50 : 35);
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
