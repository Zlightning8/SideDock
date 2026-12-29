using System;
using System.Collections.Generic;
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
    readonly List<(Entry Item, Image Icon, TextBlock Fallback)> images = [];
    readonly Stack<(FolderListing Listing, int Page)> history = new();
    CancellationTokenSource? cancel;
    Task<FolderListing>? read;
    FolderListing listing = new("", "", []);
    Display screen = null!;
    Point anchor;
    int page, maxRows;
    const int TileHeight = 82;
    int Capacity => maxRows * Tiles.Columns;
    int Pages => Math.Max(1, (listing.Items.Count + Capacity - 1) / Capacity);
    internal Rect ScreenBounds { get; private set; }

    internal FolderWindow(Action<Entry> launch)
    {
        InitializeComponent();
        this.launch = launch;
        icons = new Icons(Dispatcher, RefreshImages);
        icons.Start();
        Desktop.Prepare(this);
    }

    internal void Present(string path, Display display, Point anchorOnScreen)
    {
        screen = display;
        anchor = anchorOnScreen;
        history.Clear();
        double available = (anchor.X - screen.Work.Left) / screen.Dpi;
        Tiles.Columns = Math.Clamp((int)((available - 50) / 88), 3, 4);
        Width = 44 + 88 * Tiles.Columns;
        maxRows = Math.Clamp((int)((screen.Work.Height / screen.Dpi - 145) / TileHeight), 1, 4);
        Height = 88 + TileHeight;
        LoadDirectory(path);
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
        double left = Math.Max(work.Left, anchor.X - w);
        double top = Math.Max(work.Top, Math.Min(work.Bottom - h, anchor.Y - h / 2));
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
            listing with { Error = "暂时无法读取此文件夹" };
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
        Heading.Text = listing.Name;
        Heading.ToolTip = listing.Path;
        CountText.Text = read == null ? listing.Items.Count.ToString() : "…";
        Back.Visibility = history.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        FolderSymbol.Visibility = history.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        Pager.Visibility = Pages > 1 ? Visibility.Visible : Visibility.Collapsed;
        PageText.Text = $"{page + 1} / {Pages}";
        Prev.IsEnabled = page > 0;
        Next.IsEnabled = page + 1 < Pages;
        Status.Text = read != null ? "正在读取…" : listing.Error ?? "这里还没有应用、快捷方式或子文件夹";
        Status.Visibility = listing.Items.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

        var visible = listing.Items.Skip(page * Capacity).Take(Capacity).ToList();
        Tiles.Rows = Math.Clamp((listing.Items.Count + Tiles.Columns - 1) / Tiles.Columns, 1, maxRows);
        Tiles.Height = TileHeight * Tiles.Rows;
        // Keep the hit area steady on the last page and while browsing a smaller child folder.
        Height = Math.Max(Height, 88 + Tiles.Height + (Pages > 1 ? 37 : 0));
        Place();
        Tiles.Children.Clear();
        images.Clear();
        icons.Trim(visible.Select(x => x.Entry).ToList());
        foreach (var item in visible) AddTile(item);
        RefreshImages();
    }

    void AddTile(FolderItem item)
    {
        var entry = item.Entry;
        var button = new Button { Padding = new Thickness(3), Margin = new Thickness(2),
            ToolTip = entry.Name + "\n" + entry.Path, Tag = item };
        var content = new StackPanel();
        var slot = new Grid { Width = 40, Height = 40 };
        var fallback = new TextBlock {
            Text = item.IsFolder ? "\uE8B7" : "\uECAA", FontFamily = new FontFamily("Segoe MDL2 Assets"),
            FontSize = 30, Foreground = Brushes.SteelBlue,
            HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center
        };
        var image = new Image { Stretch = Stretch.Uniform };
        RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.HighQuality);
        slot.Children.Add(fallback);
        slot.Children.Add(image);
        images.Add((entry, image, fallback));
        content.Children.Add(slot);
        content.Children.Add(new TextBlock {
            Text = entry.Name, Margin = new Thickness(0, 5, 0, 0), TextAlignment = TextAlignment.Center,
            MaxWidth = 74, TextTrimming = TextTrimming.CharacterEllipsis, FontSize = 12
        });
        button.Content = content;
        button.Click += (_,_) => {
            if (item.IsFolder) {
                history.Push((listing, page));
                LoadDirectory(entry.Path);
            } else launch(entry);
        };
        Tiles.Children.Add(button);
    }

    void RefreshImages()
    {
        foreach (var (entry, image, fallback) in images) {
            if (image.Source != null || icons.Get(entry) is not ImageSource bitmap) continue;
            image.Source = bitmap;
            fallback.Visibility = Visibility.Collapsed;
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
        int next = Math.Clamp(page + delta, 0, Pages - 1);
        if (next == page) return;
        page = next;
        RenderPage();
    }

    internal void Dismiss()
    {
        StopRead();
        Hide();
        history.Clear();
        listing = new("", "", []);
        images.Clear();
        Tiles.Children.Clear();
        icons.Trim([]);
    }

    protected override void OnClosed(EventArgs e)
    {
        StopRead();
        icons.Dispose();
        base.OnClosed(e);
    }
}
