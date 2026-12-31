using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace SideDock;

internal partial class FolderWindow : Window
{
    readonly Icons icons;
    readonly Action<Entry> launch;
    readonly EdgeWindow host;
    Button? pressedTile;
    Point pressAt;
    bool draggingTile;
    readonly List<(Entry Item, DockGlyph Glyph)> images = [];
    readonly Stack<(FolderListing Listing, int Page)> history = new();
    CancellationTokenSource? cancel;
    Task<FolderListing>? read;
    FolderListing listing = new("", "", []);
    Display screen = null!;
    Point anchor;
    int page, maxRows;
    internal DockAppearance Appearance { get; private set; } = DockAppearance.Default;
    internal bool Preview { get; private set; }
    internal int? ItemCount => read == null ? listing.Items.Count : null;
    double FrameHeight => 24 + 36 + 32 + 2 * Appearance.Padding;
    // Reserve the full hover height above the caption, so its baseline never moves.
    internal double TileWidth => Math.Max(68, Appearance.IconSize) + Appearance.Spacing;
    internal double TileHeight => Math.Max(Appearance.Step, Math.Ceiling(Appearance.IconSize * Appearance.HoverScale)) + 8 + 24;
    int Capacity => maxRows * Tiles.Columns;
    int Pages => Math.Max(1, (listing.Items.Count + Capacity - 1) / Capacity);
    internal Rect ScreenBounds { get; private set; }

    internal FolderWindow(Action<Entry> launch, EdgeWindow host)
    {
        InitializeComponent();
        this.launch = launch;
        this.host = host;
        icons = new Icons(Dispatcher, RefreshImages);
        icons.Start();
        Desktop.Prepare(this);
    }

    internal void Present(string path, Display display, Point anchorOnScreen, QuickDock dock)
    {
        Configure(display, anchorOnScreen, dock, false);
        LoadDirectory(path);
        Reveal();
    }

    internal void ShowPreview(Display display, Point anchorOnScreen, QuickDock dock)
    {
        if (Preview && IsVisible && screen == display && anchor == anchorOnScreen &&
            Appearance == dock.Appearance && listing.Name == Tr("FolderPreview")) return;
        StopRead();
        Configure(display, anchorOnScreen, dock, true);
        page = 0;
        listing = new("", Tr("FolderPreview"), dock.Items.Take(8).Select(x => new FolderItem(x, false)).ToList());
        RenderPage();
        Reveal();
        // A large preview on a small display must leave Save and Cancel accessible.
        if (Application.Current.Windows.OfType<SettingsWindow>().FirstOrDefault(w => w.IsVisible) is { } editor)
            Desktop.Raise(editor);
    }

    void Configure(Display display, Point anchorOnScreen, QuickDock dock, bool preview)
    {
        Appearance = dock.Appearance;
        Glass.Configure(Appearance, dock.Skin);
        Preview = preview;
        Open.Visibility = preview ? Visibility.Collapsed : Visibility.Visible;
        bool darkLabels = Appearance.Transparency >= 50;
        Resources["CaptionBackground"] = darkLabels
            ? new SolidColorBrush(Color.FromArgb(212, 32, 43, 64)) : Brushes.Transparent;
        Foreground = darkLabels ? Brushes.White : new SolidColorBrush(Color.FromRgb(23, 44, 70));
        screen = display;
        anchor = anchorOnScreen;
        history.Clear();
        var work = screen.Work;
        double available = (Appearance.Edge switch {
            DockEdge.Left => work.Right - anchor.X, DockEdge.Right => anchor.X - work.Left, _ => work.Width
        }) / screen.Dpi;
        double availableHeight = (Appearance.Edge switch {
            DockEdge.Top => work.Bottom - anchor.Y, DockEdge.Bottom => anchor.Y - work.Top, _ => work.Height
        }) / screen.Dpi;
        double margin = 24 + 2 * Appearance.Padding;
        Tiles.Columns = Math.Clamp((int)((available - margin) / TileWidth), 1, 4);
        Tiles.Width = TileWidth * Tiles.Columns;
        Width = Math.Max(250, margin + Tiles.Width);
        maxRows = Math.Clamp((int)((availableHeight - FrameHeight) / TileHeight), 1, 4);
        Height = FrameHeight + TileHeight;
    }

    void Reveal()
    {
        if (!IsVisible) {
            Opacity = 0;
            Show();
            Place();
            BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(130)));
        }
    }

    void Place()
    {
        double w = Math.Ceiling(Width * screen.Dpi), h = Math.Ceiling(Height * screen.Dpi);
        var work = screen.Work;
        double left = Appearance.Edge switch {
            DockEdge.Left => anchor.X, DockEdge.Right => anchor.X - w, _ => anchor.X - w / 2
        };
        double top = Appearance.Edge switch {
            DockEdge.Top => anchor.Y, DockEdge.Bottom => anchor.Y - h, _ => anchor.Y - h / 2
        };
        left = Math.Max(work.Left, Math.Min(work.Right - w, left));
        top = Math.Max(work.Top, Math.Min(work.Bottom - h, top));
        ScreenBounds = new Rect(Math.Round(left), Math.Round(top), w, h);
        Desktop.Position(this, ScreenBounds.Left, ScreenBounds.Top, w, h);
    }

    void LoadDirectory(string path)
    {
        StopRead();
        page = 0;
        listing = new(path, FolderCatalog.NameOf(path), []);
        cancel = new CancellationTokenSource();
        var token = cancel.Token;
        read = Task.Run(() => FolderCatalog.Read(path, token), token);
        RenderPage();
    }

    // The host polls while visible. A late result from a previous folder cannot replace the current one.
    internal void Poll()
    {
        if (read is not { IsCompleted: true }) return;
        listing = read.IsCompletedSuccessfully ? read.Result :
            listing with { Error = Tr("Unreadable") };
        StopRead();
        RenderPage();
    }

    void StopRead()
    {
        cancel?.Cancel();
        cancel?.Dispose();
        cancel = null;
        read = null;
    }

    void RenderPage()
    {
        CancelTileDrag();
        Heading.Text = listing.Name;
        Heading.ToolTip = Preview ? null : listing.Path;
        Back.Visibility = history.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        FolderSymbol.Visibility = history.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        Pager.Visibility = Pages > 1 ? Visibility.Visible : Visibility.Collapsed;
        PageText.Text = $"{page + 1} / {Pages}";
        Prev.IsEnabled = page > 0;
        Next.IsEnabled = page + 1 < Pages;
        Status.Text = read != null ? Tr("Reading") : listing.Error ?? Tr("EmptyFolder");
        MessageBoxArea.Visibility = listing.Items.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

        var visible = listing.Items.Skip(page * Capacity).Take(Capacity).ToList();
        Tiles.Rows = Math.Clamp((listing.Items.Count + Tiles.Columns - 1) / Tiles.Columns, 1, maxRows);
        Tiles.Height = TileHeight * Tiles.Rows;
        // Keep the hit area steady on the last page and while browsing a smaller child folder.
        Height = Math.Max(Height, FrameHeight + Tiles.Height);
        Place();
        Tiles.Children.Clear();
        images.Clear();
        icons.Trim(visible.Select(x => x.Entry).ToList());
        foreach (var item in visible) AddTile(item);
        RefreshImages();
        Highlight(-1, false);
    }

    void AddTile(FolderItem item)
    {
        var entry = item.Entry;
        var button = new Button { Template = (ControlTemplate)FindResource("Tile"), Padding = new Thickness(0),
            ToolTip = entry.Name + "\n" + entry.Path, Tag = item, DataContext = item };
        int index = images.Count;
        var glyph = new DockGlyph(entry, Appearance);
        images.Add((entry, glyph));
        button.Content = glyph;
        button.MouseEnter += (_,_) => Highlight(index);
        button.MouseLeave += (_,_) => Highlight(-1);
        if (!Preview && !item.IsFolder) {
            // Let Button capture the mouse and handle ordinary clicks.
            button.PreviewMouseLeftButtonDown += (_,e) => BeginTileDrag(button, e.GetPosition(this));
            button.PreviewMouseMove += (_,e) => {
                if (pressedTile == button && button.IsMouseCaptured && e.LeftButton == MouseButtonState.Pressed)
                    MoveTile(e.GetPosition(this));
            };
            button.PreviewMouseLeftButtonUp += (_,e) => {
                if (pressedTile != button || !draggingTile) return;
                e.Handled = true;
                ReleaseTile(e.GetPosition(this));
            };
            button.LostMouseCapture += (_,_) => {
                if (pressedTile == button) CancelTileDrag();
            };
        }
        button.Click += (_,_) => {
            if (Preview) return;
            if (item.IsFolder) {
                history.Push((listing, page));
                LoadDirectory(entry.Path);
            } else launch(entry);
        };
        Tiles.Children.Add(button);
    }

    internal void BeginTileDrag(Button button, Point p)
    {
        pressedTile = button;
        pressAt = p;
    }

    internal bool MoveTile(Point p)
    {
        if (pressedTile is not Button button || (!draggingTile && (p - pressAt).Length <= 6)) return false;
        draggingTile = true;
        if (new Rect(RenderSize).Contains(p)) {
            if (button.Opacity < 1) {
                host.Removal.Cancel();
                button.Opacity = 1;
                Highlight(-1);
            }
            return false;
        }
        button.Opacity = .26;
        Caption.Text = Tr("HideTemporary");
        host.Removal.Follow(PointToScreen(p), ((FolderItem)button.Tag).Entry, ((DockGlyph)button.Content).Source, Appearance);
        return true;
    }

    internal void ReleaseTile(Point p)
    {
        if (pressedTile is not Button button) return;
        bool outside = MoveTile(p);
        if (outside) host.Removal.Commit();
        CancelTileDrag();
        // Folder listings are transient. Never delete or move files on disk.
        if (!outside) return;
        listing.Items.Remove((FolderItem)button.Tag);
        page = Math.Min(page, Pages - 1);
        RenderPage();
    }

    void CancelTileDrag()
    {
        if (pressedTile is not Button button) return;
        pressedTile = null;
        if (draggingTile) {
            draggingTile = false;
            host.Removal.Cancel();
            button.Opacity = 1;
            Highlight(-1);
        }
        if (button.IsMouseCaptured) button.ReleaseMouseCapture();
    }

    void RefreshImages()
    {
        foreach (var (entry, glyph) in images) {
            if (glyph.Source != null) continue;
            // The settings preview mirrors the dock and can reuse its frozen images.
            var cached = Preview ? host.Dock.IconProvider?.Invoke(entry) : null;
            if ((cached ?? icons.Get(entry)) is ImageSource bitmap) glyph.Source = bitmap;
        }
    }

    internal void Highlight(int focus, bool animate = true)
    {
        if (images.Count != Tiles.Children.Count || focus >= images.Count) return;
        if (Preview && focus < 0) focus = Math.Min(1, images.Count - 1);
        string? longName = null;
        if (focus >= 0) {
            var name = images[focus].Item.Name;
            var text = new FormattedText(name, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight,
                new Typeface(FontFamily, FontStyles.Normal, FontWeights.Normal, FontStretches.Normal),
                12, Foreground, null, TextFormattingMode.Display, VisualTreeHelper.GetDpi(this).PixelsPerDip);
            // Allow for the caption's 3px margin and 4px padding on each side.
            if (text.Width > TileWidth - 14) longName = name;
        }
        CaptionFrame.Style = (Style)FindResource(longName == null ? "CountBackground" : "DesktopShadow");
        Caption.Style = longName == null ? null : (Style)FindResource("DesktopLabel");
        Caption.Text = longName ?? (ItemCount is int count ? Tr("Count", count) : "");
        for (int i = 0; i < images.Count; i++) {
            Panel.SetZIndex(Tiles.Children[i], i == focus ? 1 : 0);
            int distance = focus < 0 ? int.MaxValue :
                Math.Abs(i % Tiles.Columns - focus % Tiles.Columns) + Math.Abs(i / Tiles.Columns - focus / Tiles.Columns);
            images[i].Glyph.Highlight(DockAppearance.HoverWeight(distance), animate);
        }
    }

    void GoBack(object sender, RoutedEventArgs e)
    {
        if (!history.TryPop(out var parent)) return;
        StopRead();
        (listing, page) = parent;
        RenderPage();
    }
    void OpenFolder(object sender, RoutedEventArgs e) => launch(new Entry(listing.Path));
    void PreviousPage(object sender, RoutedEventArgs e) => Turn(-1);
    void NextPage(object sender, RoutedEventArgs e) => Turn(1);
    void Wheel(object sender, MouseWheelEventArgs e) { Turn(-Math.Sign(e.Delta)); e.Handled = true; }
    void Turn(int delta)
    {
        if (pressedTile != null) return;
        int next = Math.Clamp(page + delta, 0, Pages - 1);
        if (next == page) return;
        page = next;
        RenderPage();
    }

    internal void Dismiss()
    {
        CancelTileDrag();
        StopRead();
        Preview = false;
        Hide();
        history.Clear();
        listing = new("", "", []);
        images.Clear();
        Tiles.Children.Clear();
        icons.Trim([]);
    }

    protected override void OnClosed(EventArgs e)
    {
        CancelTileDrag();
        StopRead();
        icons.Dispose();
        base.OnClosed(e);
    }
}
