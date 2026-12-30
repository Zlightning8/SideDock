using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using SideDock.Controls;

namespace SideDock.Tests;

internal static partial class Program
{
    static void TestFolders()
    {
        var root = Directory.CreateDirectory(Path.Combine(Temp, "常用工具.v2")).FullName;
        var nested = Directory.CreateDirectory(Path.Combine(root, "系统工具")).FullName;
        File.WriteAllText(Path.Combine(root, "普通文件.txt"), "skip");
        File.WriteAllText(Path.Combine(root, "hidden.exe"), "");
        File.SetAttributes(Path.Combine(root, "hidden.exe"), FileAttributes.Hidden);
        var alias = Path.Combine(Temp, "我的工具.lnk");
        dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell")!)!;
        void Link(string path, string target)
        {
            dynamic link = shell.CreateShortcut(path);
            link.TargetPath = target;
            link.Save();
        }
        Link(alias, root);
        Link(Path.Combine(nested, "计算器.lnk"), Path.Combine(Environment.SystemDirectory, "calc.exe"));
        var apps = new[] { ("记事本","notepad"), ("任务管理器","Taskmgr"), ("画图","mspaint"),
            ("控制面板","control"), ("命令提示符","cmd"), ("远程桌面","mstsc"), ("计算器","calc") };
        foreach (var (name, exe) in apps)
            Link(Path.Combine(root, name + ".lnk"), Path.Combine(Environment.SystemDirectory, exe + ".exe"));
        var probe = Path.Combine(root,"启动测试.lnk");
        File.Copy(Path.Combine(Temp, "测试.lnk"), probe);
        var marker = Path.Combine(Temp, "launched");
        File.Delete(marker);
        Check(FolderCatalog.Resolve(alias) == root && FolderCatalog.Resolve(root) == root, "resolve folder link");
        Check(FolderCatalog.Resolve(probe) == null, "application treated as folder");
        Check(FolderCatalog.Read(Path.Combine(root,"Missing"),default).Error != null, "missing folder");
        var list = FolderCatalog.Read(root, default);
        Check(list.Name == "常用工具.v2" && list.Items.Count == 9 && list.Items[0].IsFolder, "folder listing");
        TestDockCaptions(root, alias, probe);

        var store = new Library(Path.Combine(Temp,"folder-store"));
        var edge = new EdgeWindow(store.Load());
        try {
            var dock = edge.Dock;
            dock.Appearance = new(36, 9, 1.6, 80);
            dock.Skin = DesktopHost.ReadSkin();
            edge.Reveal();
            Pump(290);
            edge.Tick(new Point(-9999,-9999));
            dock.FilesDropped += (_, e) => {
                var state = store.Load().Insert(e.Paths.Select(p => new Entry(p, IconPath: FolderIcons.Palette[0].Key)), e.Index);
                store.Save(state);
                edge.SetItems(state.Items);
                edge.Position();
            };
            var payload = new DataObject(DataFormats.FileDrop, new[] { root, alias });
            var ctor = typeof(DragEventArgs).GetConstructors(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .Single(c => c.GetParameters().Length==5);
            var drop = (DragEventArgs)ctor.Invoke([payload, DragDropKeyStates.None, DragDropEffects.All | DragDropEffects.Link,
                dock, new Point(dock.PanelBounds.Right - 50, dock.PanelBounds.Top + 20)]);
            drop.RoutedEvent = DragDrop.DropEvent;
            dock.RaiseEvent(drop);
            Pump(80);
            Check(dock.Items.Count == 2 && store.Load().Items[1].Path == alias && drop.Effects == DragDropEffects.Link, "folder drop");

            double now = 0;
            var browser = edge.Folders;
            void Track(Point p, int ms = 35, bool esc = false) => browser.Track(p, now += ms, esc);
            void Until(Point p, Func<bool> ready) {
                for (int i=0; i<100 && !ready(); i++) { Pump(18); Track(p); }
                Check(ready(), "folder load timeout");
            }
            Point Position(int i) => dock.PointToScreen(dock.ItemCenter(i)!.Value);
            void Hover(int index, int count)
            {
                var center = Position(index);
                Track(center);
                Track(center, 200);
                Check(!browser.Visible, "popup too soon");
                Until(center, () => browser.Visible && browser.Panel!.ItemCount == count);
                Pump(180);
            }
            void Click(Button button) => button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Point Inside(FolderWindow w) => new(w.ScreenBounds.Left + 25, w.ScreenBounds.Top + 25);
            Hover(1, 9);
            var panel = browser.Panel!;
            Check(panel.Heading.Text == list.Name && dock.SuppressHint, "link popup");
            Check(panel.ScreenBounds.Right <= Position(1).X && edge.Screen.Work.Contains(panel.ScreenBounds), "popup pin");
            Track(new Point(panel.ScreenBounds.Right+2, Position(1).Y), 180);
            var within = Inside(panel);
            Track(within, 180);
            Track(within, 1000);
            Check(browser.Visible, "popup lost on crossing");
            Pump(180);
            Check(panel.Appearance == dock.Appearance, "folder inherited settings");
            Check(panel.Tiles.Width / panel.Tiles.Columns == panel.TileWidth &&
                panel.Tiles.Height / panel.Tiles.Rows == panel.TileHeight, "folder spacing");
            DockGlyph Glyph(int n) => (DockGlyph)((Button)panel.Tiles.Children[n]).Content;
            Point CheckLabels() {
                panel.UpdateLayout();
                var first = new Point();
                for (int n = 0; n < panel.Tiles.Children.Count; n++) {
                    var tile = (Button)panel.Tiles.Children[n];
                    var label = (TextBlock)tile.Template.FindName("ItemName", tile);
                    Check(label.IsVisible && label.Text == ((FolderItem)tile.Tag).Entry.Name &&
                          label.ActualWidth > 0 && label.ActualWidth < tile.ActualWidth, "tile label missing");
                    Check(label.Foreground is SolidColorBrush fg && fg.Color == Colors.White &&
                          label.Background == null && VisualTreeHelper.GetParent(label) is Border { Background: null } &&
                          label.Effect is System.Windows.Media.Effects.DropShadowEffect, "desktop label styling");
                    var textPos = label.TranslatePoint(new Point(label.ActualWidth / 2, 0), tile);
                    var glyphPos = Glyph(n).TranslatePoint(new Point(Glyph(n).ActualWidth / 2, Glyph(n).ActualHeight / 2), tile);
                    Check(Math.Abs(textPos.X - glyphPos.X) <= 1 && textPos.Y > glyphPos.Y + Glyph(n).IconWidth / 2 &&
                          textPos.Y + label.ActualHeight <= tile.ActualHeight, "tile label obscured or off center");
                    if (n == 0) first = textPos;
                }
                return first;
            }
            var initialName = CheckLabels();
            Check(Glyph(0).IconWidth == 36, "folder icon size");
            var initialBounds = panel.ScreenBounds;
            panel.Highlight(0);
            Pump(260);
            Check(Math.Abs(Glyph(0).IconWidth - 57.6) < .01 && Math.Abs(Glyph(1).IconWidth - 40.32) < .01,
                "folder and neighbour hover");
            Check(panel.Caption.Text == UiText.Tr("Count", 9) && panel.ScreenBounds == initialBounds, "stable hover label");
            Check(initialName == CheckLabels(), "hover shifted the label");
            var bmp = new RenderTargetBitmap((int)panel.Width, (int)panel.Height, 96, 96, PixelFormats.Pbgra32);
            bmp.Render(panel);
            byte[] pixel = new byte[4];
            bmp.CopyPixels(new Int32Rect(16,(int)panel.Height/2,1,1),pixel,4,0);
            Check(Math.Abs(pixel[3] - 51) <= 3, $"folder alpha {pixel[3]}");
            var png = new PngBitmapEncoder();
            png.Frames.Add(BitmapFrame.Create(bmp));
            using (var stream = File.Create("artifacts/folders.png")) png.Save(stream);
            var comparison = new DrawingVisual();
            using (var dc = comparison.RenderOpen()) {
                for (int i = 0; i < 2; i++) {
                    var area = new Rect(i * bmp.Width, 0, bmp.Width, bmp.Height);
                    dc.DrawRectangle(i == 0 ? Brushes.WhiteSmoke : Brushes.MidnightBlue, null, area);
                    dc.DrawImage(bmp, area);
                }
            }
            var backgrounds = new RenderTargetBitmap(2 * bmp.PixelWidth, bmp.PixelHeight, 96, 96, PixelFormats.Pbgra32);
            backgrounds.Render(comparison);
            var samples = new PngBitmapEncoder();
            samples.Frames.Add(BitmapFrame.Create(backgrounds));
            using (var stream = File.Create("artifacts/folder-labels.png")) samples.Save(stream);
            Click((Button)panel.Tiles.Children[0]);
            Until(within, () => panel.ItemCount == 1);
            Check(panel.Appearance == dock.Appearance && Glyph(0).IconWidth == 36, "child inherited settings");
            Check(panel.Heading.Text=="系统工具", "enter child");
            CheckLabels();
            Click(panel.Back);
            Check(panel.Tiles.Children.Count == 9, "back from child");
            var launch = panel.Tiles.Children.OfType<Button>().Single(b => ((FolderItem)b.Tag).Entry.Path == probe);
            Click(launch);
            Check(!browser.Visible && System.Threading.SpinWait.SpinUntil(() => File.Exists(marker), 6000), "folder shortcut launch");
            var exePath = Path.Combine(nested, "SideDockProbe-长名称测试.exe");
            File.Copy(Environment.ProcessPath!, exePath);
            var empty = Directory.CreateDirectory(Path.Combine(nested, "空目录")).FullName;
            Entry? selected = null;
            edge.OpenItem = item => selected = item;
            Hover(0, 9);
            Click((Button)panel.Tiles.Children[0]);
            Until(within, () => panel.ItemCount == 3);
            Click((Button)panel.Tiles.Children[0]);
            Until(within, () => panel.ItemCount == 0);
            Check(panel.Status.IsVisible && panel.Heading.Text == Path.GetFileName(empty), "empty folder hint");
            Click(panel.Back);
            var longName = panel.Tiles.Children.OfType<Button>().Single(b => ((FolderItem)b.Tag).Entry.Path == exePath);
            panel.Highlight(panel.Tiles.Children.IndexOf(longName), false);
            CheckLabels();
            Check(panel.Caption.Text == Path.GetFileNameWithoutExtension(exePath), "long title on hover");
            Check(panel.CaptionFrame.Background == null && panel.Caption.Effect != null, "long title shadow");
            Click(longName);
            Check(selected?.Path == exePath && !browser.Visible, "executable sent to launcher");
            Hover(0, 9);
            var tile = panel.Tiles.Children.OfType<Button>().Single(b => ((FolderItem)b.Tag).Entry.Path == probe);
            var dragStart = tile.TranslatePoint(new Point(12, 12), panel);
            var outside = new Point(-125, dragStart.Y);
            panel.BeginTileDrag(tile, dragStart);
            panel.MoveTile(outside);
            Check(edge.Removal.Following, "folder drag ghost");
            panel.ReleaseTile(dragStart);
            Check(!edge.Removal.IsVisible && panel.ItemCount == 9 && tile.Opacity == 1, "folder drag back");
            panel.BeginTileDrag(tile, dragStart);
            panel.MoveTile(outside);
            Track(outside, 40, true);
            Check(!edge.Removal.IsVisible && !browser.Visible, "folder drag escape");
            Hover(0, 9);
            tile = panel.Tiles.Children.OfType<Button>().Single(b => ((FolderItem)b.Tag).Entry.Path == probe);
            panel.BeginTileDrag(tile, dragStart);
            panel.MoveTile(outside);
            panel.ReleaseTile(outside);
            Check(panel.ItemCount == 8 && File.Exists(probe) && edge.Removal.Playing && selected?.Path == exePath,
                "hide shortcut in this listing only");
            Track(Inside(panel), 40, true);
            Pump(RemovalEffect.Duration + 100);
            for (int i=0; i<12; i++) File.Copy(probe, Path.Combine(root,$"Test {i}.lnk"));
            Hover(0, 21);
            Check(panel.Pager.IsVisible && panel.Tiles.Children.Count == 16, "page size");
            Click(panel.Next);
            Check(panel.Tiles.Children.Count == 5 && !panel.Next.IsEnabled, "last page");
            CheckLabels();
            Click(panel.Prev);
            Check(!panel.Prev.IsEnabled, "first page");
            Track(Inside(panel), 40, true);
            Check(!browser.Visible && !dock.SuppressHint, "escape");
            foreach (var display in Desktop.Screens())
            foreach (var side in Enum.GetValues<DockEdge>()) {
                edge.Preview(dock.Appearance with { Edge = side });
                edge.RefreshScreen(display.Id);
                Pump(80);
                var start = dock.PointToScreen(dock.PanelBounds.TopLeft);
                var end = dock.PointToScreen(dock.PanelBounds.BottomRight);
                var work = display.Work;
                double margin = side switch {
                    DockEdge.Left => start.X - work.Left, DockEdge.Right => work.Right - end.X,
                    DockEdge.Top => start.Y - work.Top, _ => work.Bottom - end.Y
                };
                Check(Math.Abs(margin - 3 * display.Dpi) < 2, $"pin {side} {display.Label} {margin}");
                var step = Position(1) - Position(0);
                Check(dock.Appearance.Horizontal ? step.X > 0 && step.Y == 0 : step.Y > 0 && step.X == 0, "item order");
                Hover(0, 21);
                CheckLabels();
                Check(display.Work.Contains(panel.ScreenBounds), "popup out of monitor bounds");
                var bounds = panel.ScreenBounds;
                double gap = side switch {
                    DockEdge.Left => bounds.Left - end.X, DockEdge.Right => start.X - bounds.Right,
                    DockEdge.Top => bounds.Top - end.Y, _ => start.Y - bounds.Bottom
                };
                Check(Math.Abs(gap) < 2, $"folder opens inward {side} {gap}");
                var bottom = panel.PointToScreen(new Point(panel.ActualWidth,panel.ActualHeight));
                Check((bottom - panel.ScreenBounds.BottomRight).Length < 3, "DPI mismatch");
                Track(new Point(-9999,-9999), 500);
                Check(!browser.Visible, "popup did not dismiss");
            }
        } finally { edge.Close(); }
    }

    static void TestDockCaptions(string root, string alias, string app)
    {
        var store = new Library(Path.Combine(Temp, "dock-captions"));
        var shelf = new Shelf(null, []) { Appearance = new(36, 9, 1.6, 80) };
        var folder = Directory.CreateDirectory(Path.Combine(Temp, "设计")).FullName;
        var longName = Directory.CreateDirectory(Path.Combine(Temp, "一段超过图标宽度的文件夹名称")).FullName;
        void WaitForNames(QuickDock dock, string linkName)
        {
            for (int i = 0; i < 100 && dock.CaptionProvider!(dock.Items[0]) == null; i++) Pump(15);
            var names = dock.Items.Select(dock.CaptionProvider!).ToArray();
            Check(names.SequenceEqual(["设计", null, "常用工具.v2", linkName, Path.GetFileName(longName)]),
                "folder, application, dotted name, folder shortcut and long name");
        }
        using (var host = new DesktopHost(store, shelf)) {
            var dock = Application.Current.Windows.OfType<EdgeWindow>().Single().Dock;
            dock.DropFiles([folder, app, root, alias, longName], 0);
            WaitForNames(dock, "常用工具.v2");
        }
        var saved = store.Load();
        saved.Items[3] = saved.Items[3] with { IconPath = FolderIcons.Palette[0].Key, Title = "常用工具" };
        var edge = new EdgeWindow(saved);
        try {
            var dock = edge.Dock;
            WaitForNames(dock, "常用工具");
            dock.Skin = DesktopHost.ReadSkin();
            var icons = saved.Items.ToDictionary(item => item, Shell.ReadIcon);
            dock.IconProvider = item => icons[item];
            edge.Reveal();
            Pump(300);
            edge.Tick(new(-9999, -9999));
            dock.UpdateLayout();
            var first = dock.ItemCenter(0)!.Value;
            var caption = first + new Vector(0, 26);
            Check(dock.ItemAt(caption) == 0 && dock.ItemAt(dock.ItemCenter(1)!.Value) == 1, "caption hit target");
            int clicked = -1;
            dock.LaunchRequested += (_, e) => clicked = e.Index;
            dock.BeginPress(caption);
            dock.ReleaseAt(caption);
            Check(clicked == 0, "caption click");
            dock.ResetInteraction();
            dock.SuppressHint = true;
            var panel = dock.PanelBounds;
            Check(panel.Width == 73, "long caption widened single column");
            var preview = new DrawingVisual();
            using (var dc = preview.RenderOpen()) {
                for (int i = 0; i < 3; i++) {
                    if (i == 1) { dock.FocusCell(0); Pump(240); }
                    if (i == 2) { dock.UpdatePointer(dock.ItemCenter(3)!.Value); Pump(260); }
                    dock.UpdateLayout();
                    var image = new RenderTargetBitmap((int)dock.ActualWidth, (int)dock.ActualHeight, 96, 96, PixelFormats.Pbgra32);
                    image.Render(dock);
                    var pixels = new byte[40 * 18 * 4];
                    int index = i == 2 ? 3 : 0;
                    var label = dock.ItemCenter(index)!.Value + (caption - first) * (i == 0 ? 1 : dock.Appearance.HoverScale);
                    image.CopyPixels(new Int32Rect((int)label.X - 20, (int)label.Y - 9, 40, 18), pixels, 160, 0);
                    Check(pixels.Where((_, index) => index % 4 == 3).Count(a => a > 220) > 25,
                        "caption not drawn under folder");
                    Check(panel == dock.PanelBounds && dock.ItemAt(label) == index, "hover lost the caption");
                    var area = new Rect(i * 110, 0, 110, image.Height);
                    dc.DrawRectangle(Brushes.SteelBlue, null, area);
                    dc.PushClip(new RectangleGeometry(area));
                    dc.DrawImage(image, new Rect(area.Left + 55 - first.X, 0, image.Width, image.Height));
                    dc.Pop();
                }
            }
            var sample = new RenderTargetBitmap(330, (int)dock.ActualHeight, 96, 96, PixelFormats.Pbgra32);
            sample.Render(preview);
            var png = new PngBitmapEncoder();
            png.Frames.Add(BitmapFrame.Create(sample));
            using var stream = File.Create("artifacts/dock-captions.png");
            png.Save(stream);
        } finally { edge.Close(); }
    }
}
