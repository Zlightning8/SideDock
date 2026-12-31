using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Diagnostics;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace SideDock.Controls;

public sealed class DockItemEventArgs(int index, Entry? item) : EventArgs
{
    public int Index { get; } = index;
    public Entry? Item { get; } = item;
}
public sealed class DockMoveEventArgs(int source, int? destination) : EventArgs
{
    public int Source { get; } = source;
    // Null indicates removal. The destination is the final zero-based index.
    public int? Destination { get; } = destination;
}
public sealed class DockFilesEventArgs(string[] paths, int index) : EventArgs
{
    public IReadOnlyList<string> Paths { get; } = paths;
    public int Index { get; } = index;
}
public sealed class DockDragEventArgs(Entry item, Point position) : EventArgs
{
    public Entry Item { get; } = item;
    public Point Position { get; } = position;
}

/// <summary>An edge-aligned WPF launcher surface. The host owns the item list and all side effects.</summary>
public sealed partial class QuickDock : FrameworkElement
{
    public event EventHandler<DockItemEventArgs>? LaunchRequested;
    public event EventHandler<DockItemEventArgs>? ContextRequested;
    public event EventHandler<DockMoveEventArgs>? MoveRequested;
    public event EventHandler<DockFilesEventArgs>? FilesDropped;
    public event EventHandler<DockDragEventArgs>? DragOutside;
    public event EventHandler? OutsideDragEnded;
    public event EventHandler? AddRequested;
    public static readonly DependencyProperty ItemsProperty = DependencyProperty.Register(
        nameof(Items), typeof(IReadOnlyList<Entry>), typeof(QuickDock),
        new FrameworkPropertyMetadata(Array.Empty<Entry>(), FrameworkPropertyMetadataOptions.AffectsMeasure,
            (d,e) => ((QuickDock)d).Watch(e.OldValue, e.NewValue)), value => value != null);
    public IReadOnlyList<Entry> Items {
        get => (IReadOnlyList<Entry>)GetValue(ItemsProperty);
        set => SetValue(ItemsProperty, value);
    }
    public static readonly DependencyProperty AppearanceProperty = DependencyProperty.Register(
        nameof(Appearance), typeof(DockAppearance), typeof(QuickDock),
        new FrameworkPropertyMetadata(DockAppearance.Default, FrameworkPropertyMetadataOptions.AffectsMeasure,
            (d,_) => ((QuickDock)d).Refresh(), (_,v) => (v as DockAppearance ?? DockAppearance.Default).Normalize()));
    public DockAppearance Appearance {
        get => (DockAppearance)GetValue(AppearanceProperty);
        set => SetValue(AppearanceProperty, value);
    }

    bool preview;
    public bool PreviewHover {
        get => preview;
        set {
            if (preview == value) return;
            preview = value;
            ResetInteraction();
        }
    }

    public Func<Entry, ImageSource?>? IconProvider { get; set; }
    /// <summary>Optional text below an icon. Call Refresh after changing the provider or its data.</summary>
    public Func<Entry, string?>? CaptionProvider { get; set; }
    readonly Dictionary<int, string> names = [];
    readonly Dictionary<int, DrawingGroup> captions = [];
    Func<int, bool>? HasCaption => names.Count == 0 ? null : names.ContainsKey;
    public ImageSource? Skin { get; set; }
    public Rect PanelBounds => layout.Panel;
    public bool IsInteracting => pressed >= 0 || incoming;
    public bool ContainsPointer(Point local, double margin = 0) => layout.Inside(local, margin);
    public int ItemAt(Point local) => dirty ? -1 : layout.Hit(local, hover);
    public Point? ItemCenter(int index) => !dirty && index >= layout.First && index < layout.First + layout.Count
        ? layout.Cells[index - layout.First].Center : null;

    bool suppressHint;
    public bool SuppressHint {
        get => suppressHint;
        set { if (suppressHint != value) { suppressHint = value; InvalidateVisual(); } }
    }

    readonly Layout layout = new();
    readonly DispatcherTimer frames;
    readonly Stopwatch clock = Stopwatch.StartNew();
    int FocusIndex => preview && hover < 0 ? layout.First + Math.Min(layout.Rows - 1, 1) : hover;
    long zoomStart = -1000, bounceStart = -1000;
    int hover = -1, pressed = -1, bouncing = -1, insertion = -1, page;
    Point down, pointer;
    bool dragging, outside, incoming, dirty = true;

    public QuickDock()
    {
        AllowDrop = true;
        ClipToBounds = true;
        RenderOptions.SetBitmapScalingMode(this, BitmapScalingMode.HighQuality);
        frames = new DispatcherTimer(DispatcherPriority.Render) { Interval = TimeSpan.FromMilliseconds(15) };
        frames.Tick += (_,_) => Animate();
        IsVisibleChanged += (_,_) => { if (!IsVisible) ResetInteraction(); };
    }

    void Watch(object old, object current)
    {
        if (old is INotifyCollectionChanged a) CollectionChangedEventManager.RemoveHandler(a, Changed);
        if (current is INotifyCollectionChanged b) CollectionChangedEventManager.AddHandler(b, Changed);
        Refresh();
    }
    void Changed(object? sender, NotifyCollectionChangedEventArgs e) => Refresh();
    public void Refresh()
    {
        ResetInteraction();
        dirty = true;
        InvalidateMeasure();
        InvalidateArrange();
        InvalidateVisual();
    }
    public void ResetInteraction()
    {
        if (dragging) EndOutsideDrag();
        pressed = hover = bouncing = insertion = -1;
        incoming = dragging = false;
        if (IsMouseCaptured) ReleaseMouseCapture();
        Cursor = null;
        frames.Stop();
        layout.StartHover(FocusIndex);
        layout.Animate(1);
        zoomStart = bounceStart = -1000;
        InvalidateVisual();
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        names.Clear();
        if (CaptionProvider != null) {
            for (int i = 0; i < Items.Count; i++) {
                if (CaptionProvider(Items[i]) is not { Length: > 0 } name) continue;
                names[i] = name;
            }
        }
        var model = new Layout { Style = Appearance };
        model.Measure(Items.Count, double.IsInfinity(availableSize.Width) ? 1200 : availableSize.Width,
            double.IsInfinity(availableSize.Height) ? 900 : availableSize.Height, page, HasCaption);
        return new Size(model.Width, model.Height);
    }
    protected override Size ArrangeOverride(Size finalSize)
    {
        if (!dirty && finalSize == RenderSize) return finalSize;
        layout.Style = Appearance;
        layout.Measure(Items.Count, finalSize.Width, finalSize.Height, page, HasCaption);
        layout.Width = finalSize.Width;
        layout.Height = finalSize.Height;
        layout.Arrange();
        hints.Clear();
        captions.Clear();
        foreach (var cell in layout.Cells)
            if (cell.Captioned) captions[cell.Index] = CreateCaption(names[cell.Index]);
        page = layout.Page;
        dirty = false;
        ResetInteraction();
        return finalSize;
    }
    internal void FocusCell(int next)
    {
        if (next == hover) return;
        hover = next;
        layout.StartHover(FocusIndex);
        zoomStart = clock.ElapsedMilliseconds;
        frames.Start();
        InvalidateVisual();
    }
    void Animate()
    {
        long now = clock.ElapsedMilliseconds;
        double t = Math.Clamp((now - zoomStart) / (double)DockAppearance.HoverMilliseconds, 0, 1);
        double mix = 1 - Math.Pow(1 - t, 3);
        layout.Animate(mix);
        if (now - bounceStart > 440) bouncing = -1;
        if (t >= 1 && bouncing == -1) frames.Stop();
        InvalidateVisual();
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        UpdatePointer(e.GetPosition(this));
    }

    internal void UpdatePointer(Point p)
    {
        pointer = p;
        if (pressed >= 0 && (pointer - down).Length > 6) dragging = true;
        if (!dragging) FocusCell(layout.Hit(pointer, hover));
        Cursor = dragging ? Cursors.SizeAll : hover >= 0 || Items.Count == 0 ? Cursors.Hand : null;
        if (dragging) {
            TrackOutsideDrag(p);
            InvalidateVisual();
        }
    }
    void TrackOutsideDrag(Point p)
    {
        if (layout.Inside(p, 10) || pressed < 0 || pressed >= Items.Count) {
            EndOutsideDrag();
            return;
        }
        outside = true;
        DragOutside?.Invoke(this, new(Items[pressed], p));
    }
    void EndOutsideDrag()
    {
        if (!outside) return;
        outside = false;
        OutsideDragEnded?.Invoke(this, EventArgs.Empty);
    }
    protected override void OnMouseLeave(MouseEventArgs e)
    {
        if (pressed < 0) FocusCell(-1);
    }
    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        if (preview) return;
        down = pointer = e.GetPosition(this);
        if (Items.Count == 0 && layout.Inside(down)) {
            AddRequested?.Invoke(this, EventArgs.Empty);
            return;
        }
        BeginPress(down);
        if (pressed >= 0 && !CaptureMouse()) pressed = -1;
        InvalidateVisual();
    }
    internal void BeginPress(Point p)
    {
        down = pointer = p;
        pressed = layout.Hit(down, hover);
    }

    protected override void OnLostMouseCapture(MouseEventArgs e)
    {
        if (pressed >= 0) ResetInteraction();
    }

    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e) => ReleaseAt(e.GetPosition(this));

    internal void ReleaseAt(Point p)
    {
        if (pressed < 0) return;
        int index = pressed;
        bool moved = dragging;
        if (moved) TrackOutsideDrag(p);
        int target = layout.Hit(p, moved ? -1 : pressed);
        pressed = -1;
        dragging = false;
        ReleaseMouseCapture();
        Cursor = null;
        FocusCell(target);
        InvalidateVisual();
        if (moved) {
            try {
                if (!layout.Inside(p, 10)) MoveRequested?.Invoke(this, new(index, null));
                else if (target >= 0 && target != index) MoveRequested?.Invoke(this, new(index, target));
            } finally { EndOutsideDrag(); }
        } else if (target == index && index < Items.Count) {
            bouncing = index;
            bounceStart = clock.ElapsedMilliseconds;
            frames.Start();
            LaunchRequested?.Invoke(this, new(index, Items[index]));
        }
    }

    protected override void OnMouseRightButtonUp(MouseButtonEventArgs e)
    {
        if (preview) return;
        if (pressed >= 0) { ResetInteraction(); return; }
        int i = layout.Hit(e.GetPosition(this), hover);
        ContextRequested?.Invoke(this, new(i, i >= 0 && i < Items.Count ? Items[i] : null));
    }

    protected override void OnMouseWheel(MouseWheelEventArgs e)
    {
        if (layout.Pages < 2 || pressed >= 0) return;
        page = Math.Clamp(page - Math.Sign(e.Delta), 0, layout.Pages - 1);
        Refresh();
        e.Handled = true;
    }

    internal void DropFiles(string[] paths, int index) => FilesDropped?.Invoke(this, new(paths, index));

    protected override void OnDragEnter(DragEventArgs e) => OnDragOver(e);
    protected override void OnDragOver(DragEventArgs e)
    {
        var p = e.GetPosition(this);
        incoming = !preview && e.Data.GetDataPresent(DataFormats.FileDrop) && layout.Inside(p) &&
            (e.AllowedEffects & (DragDropEffects.Link | DragDropEffects.Copy)) != 0;
        e.Effects = !incoming ? DragDropEffects.None :
            e.AllowedEffects.HasFlag(DragDropEffects.Link) ? DragDropEffects.Link : DragDropEffects.Copy;
        insertion = incoming ? layout.Hit(p) : -1;
        if (insertion >= 0) {
            var center = layout.Cells[insertion - layout.First].Center;
            if (Appearance.Horizontal ? p.X >= center.X : p.Y >= center.Y) insertion++;
        }
        e.Handled = true;
        InvalidateVisual();
    }
    protected override void OnDragLeave(DragEventArgs e)
    {
        insertion = -1;
        incoming = false;
        InvalidateVisual();
    }
    protected override void OnDrop(DragEventArgs e)
    {
        OnDragOver(e);
        int index = insertion < 0 ? Items.Count : insertion;
        bool accepted = incoming;
        OnDragLeave(e);
        if (accepted && e.Data.GetData(DataFormats.FileDrop) is string[] files)
            DropFiles(files, index);
    }
}
