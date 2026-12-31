using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using SideDock.Controls;

namespace SideDock.Tests;

internal static partial class Program
{
    static readonly string Temp = Path.Combine(Path.GetTempPath(), "SideDock-test-" + Guid.NewGuid().ToString("N"));
    static int checks;
    static void Check(bool ok, string message)
    {
        if (!ok) throw new Exception(message);
        checks++;
    }
    static void Pump(int ms)
    {
        var frame = new DispatcherFrame();
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(ms) };
        timer.Tick += (_,_) => { timer.Stop(); frame.Continue = false; };
        timer.Start();
        Dispatcher.PushFrame(frame);
    }

    [STAThread]
    static int Main(string[] args)
    {
        if (args is ["--probe", string id] && Guid.TryParseExact(id,"N",out _)) {
            string path = Path.Combine(Path.GetTempPath(),"SideDock-test-" + id);
            if (Directory.Exists(path)) File.WriteAllText(Path.Combine(path,"launched"), "ok");
            return 0;
        }
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        Directory.CreateDirectory("artifacts");
        Directory.CreateDirectory(Temp);
        try {
            if (args is ["--memory"] or ["--sweep"] or ["--cycles"]) {
                MeasureDock(args[0]);
                return 0;
            }
            TestDockMenuDismissal();
            TestLanguages();
            TestManualLayout();
            TestManualSettings();
            TestEdgePreview();
            TestLibrary();
            TestShortcutLists();
            TestIconSizing();
            TestIconEditor();
            TestLayout();
            TestEdges();
            TestControl();
            TestRemoval();
            TestFolders();
            TestAppearance();
            TestDisplays();
            TestMenus();
            Console.WriteLine($"PASS {checks} checks");
            return 0;
        } catch (Exception ex) { Console.Error.WriteLine(ex); return 1; }
        finally { app.Shutdown(); Directory.Delete(Temp, true); }
    }
    static void TestRemoval()
    {
        var store = new Library(Path.Combine(Temp,"removal-store"));
        string path = Path.Combine(Temp,"测试.lnk");
        var state = new Shelf(null, [new Entry(path)]);
        store.Save(state);
        using var host = new DesktopHost(store, state);
        host.Show();
        Pump(350);
        var edge = Application.Current.Windows.OfType<EdgeWindow>().Single();
        var dock = edge.Dock;
        var start = dock.ItemCenter(0)!.Value;
        var far = new Point(-350, start.Y);
        dock.BeginPress(start);
        foreach (var screen in Desktop.Screens()) {
            Point center = screen.Work.TopLeft + (screen.Work.BottomRight - screen.Work.TopLeft) / 2;
            dock.UpdatePointer(dock.PointFromScreen(center));
            Pump(65);
            var effect = edge.Removal;
            Check(effect.Following, "drag ghost missing");
            var actual = effect.PointToScreen(new Point(effect.ActualWidth / 2, effect.ActualHeight / 2));
            Check((actual - center).Length < 3, $"ghost center {actual} should be at {center}");
        }
        dock.UpdatePointer(start);
        dock.ReleaseAt(start);
        Check(!edge.Removal.IsVisible && dock.Items.Count == 1, "drag back removed a shortcut");
        dock.BeginPress(start);
        dock.UpdatePointer(far);
        dock.ResetInteraction();
        dock.ReleaseAt(far);
        Check(!edge.Removal.IsVisible && dock.Items.Count == 1, "cancelled drag");
        dock.BeginPress(start);
        dock.UpdatePointer(far);
        Pump(50);
        var preview = new DrawingVisual();
        using var draw = preview.RenderOpen();
        draw.DrawRectangle(Brushes.SlateGray, null, new Rect(0, 0, 960, 160));
        void Snapshot(int i) {
            var bitmap = new RenderTargetBitmap(224, 224, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render((Visual)edge.Removal.Content);
            draw.DrawImage(bitmap, new Rect(160 * i - 32, -32, 224, 224));
        }
        Snapshot(0);
        dock.ReleaseAt(far);
        Check(edge.Removal.Playing && store.Load().Items.Count == 0 && File.Exists(path), "remove and animate");
        for (int i = 1; i < 6; i++) { Pump(60); Snapshot(i); }
        draw.Close();
        var strip = new RenderTargetBitmap(960, 160, 96, 96, PixelFormats.Pbgra32);
        strip.Render(preview);
        var png = new PngBitmapEncoder();
        png.Frames.Add(BitmapFrame.Create(strip));
        using (var stream = File.Create("artifacts/removal.png")) png.Save(stream);
        Pump(RemovalEffect.Duration - 300 + 180);
        Check(!edge.Removal.Playing && !edge.Removal.IsVisible, "removal animation did not end");
        Check(dock.Skin == null, "desktop dock should use built-in glass");
        TestSmoke(edge.Removal);
    }

    static void TestSmoke(RemovalEffect effect)
    {
        var smoke = new Smoke();
        smoke.Measure(new Size(effect.Width, effect.Height));
        smoke.Arrange(new Rect(0, 0, effect.Width, effect.Height));
        int PeakAlpha(double progress)
        {
            smoke.Progress = progress;
            smoke.UpdateLayout();
            var bitmap = new RenderTargetBitmap((int)effect.Width, (int)effect.Height, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(smoke);
            var pixels = new byte[bitmap.PixelWidth * bitmap.PixelHeight * 4];
            bitmap.CopyPixels(pixels, bitmap.PixelWidth * 4, 0);
            int peak = 0;
            for (int i = 3; i < pixels.Length; i += 4)
                peak = Math.Max(peak, pixels[i]);
            return peak;
        }
        foreach (int iconSize in new[] { 24, 36, 96 }) {
            smoke.Size = iconSize + 6;
            Check(PeakAlpha(0) == 0, "smoke appeared before icon shrink");
            int cloud = PeakAlpha(.3), wisps = PeakAlpha(.65), fading = PeakAlpha(.92);
            Check(cloud > 180 && cloud > wisps && wisps > fading && fading > 0,
                $"smoke opacity at {iconSize}px: {cloud}, {wisps}, {fading}");
            Check(PeakAlpha(1) == 0, "smoke did not clear");
        }
    }

    static void TestLibrary()
    {
        var store = new Library(Temp);
        var empty = store.Load();
        Check(empty.Items.Count == 0, "first boot");
        var shelf = empty.Insert([new(@"D:\中文\启动.lnk"), new(@"d:\中文\启动.lnk"), new(@"D:\abc.exe")], 0);
        Check(shelf.Items.Count == 2, "dedup");
        store.Save(shelf with { MonitorId = "panel-A" });
        var loaded = store.Load();
        Check(loaded.MonitorId == "panel-A" && loaded.Items.SequenceEqual(shelf.Items), "persistence");
        var moved = loaded.Move(0,1);
        Check(moved.Items[1].Name == "启动" && loaded.Items[1].Name == "abc", "sort");
        store.Save(moved.Move(1,null));
        Check(store.Load().Items.Count == 1 && File.Exists(store.FileName + ".bak"), "backup");
        File.WriteAllText(store.FileName, "{");
        try { store.Load(); throw new Exception("overwrote invalid JSON"); }
        catch (System.Text.Json.JsonException) { Check(File.ReadAllText(store.FileName) == "{", "invalid config"); }
        var shortcut = Path.Combine(Temp, "测试.lnk");
        dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell")!)!;
        dynamic link = shell.CreateShortcut(shortcut);
        link.TargetPath = Path.Combine(Environment.SystemDirectory, "cmd.exe");
        link.Save();
        Check(Shell.LinkTarget(shortcut) == link.TargetPath, "lnk destination");
        Check(Shell.ReadIcon(new(shortcut)) != null, "lnk image");
        link.TargetPath = Environment.ProcessPath!;
        link.Arguments = "--probe " + Temp[^32..];
        link.WindowStyle = 7;
        link.Save();
        Shell.Open(new(shortcut));
        Check(System.Threading.SpinWait.SpinUntil(() => File.Exists(Path.Combine(Temp, "launched")), 6000), "shell launch");
    }
    static void TestIconSizing()
    {
        static BitmapSource Make(int w, int h, Func<int, int, byte> alpha)
        {
            var pixels = new byte[w * h * 4];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++) pixels[(y * w + x) * 4 + 3] = alpha(x, y);
            return BitmapSource.Create(w, h, 96, 96, PixelFormats.Bgra32, null, pixels, w * 4);
        }
        var legacy = Make(256, 256, (x,y) => (byte)(x >= 104 && x < 152 && y >= 104 && y < 152
            ? 255 : x == 1 || x == 254 || y == 1 || y == 254 ? 68 : 0));
        var fitted = IconSizing.Fit(legacy)!;
        Check(fitted.IsFrozen && fitted.PixelWidth == 50 && fitted.PixelHeight == 50, "legacy shell frame");
        var narrow = Make(90, 120, (x,y) => (byte)(x < 20 && y < 80 ? 80 : 0));
        var centered = IconSizing.Fit(narrow)!;
        int side = centered.PixelWidth;
        byte[] square = new byte[side * side * 4];
        centered.CopyPixels(square, side * 4, 0);
        var solid = Enumerable.Range(0, side * side).Where(i => square[i * 4 + 3] == 80).ToArray();
        Check(side == centered.PixelHeight && solid.Length == 20 * 80, "preserve translucent strokes and aspect");
        Check(solid.Min(i => i % side) == (side - 20) / 2 && solid.Min(i => i / side) == (side - 80) / 2,
            "off-center icon");
        Check(IconSizing.Fit(Make(48,48,(_,_) => 255))!.PixelWidth == 48, "preserve full-size image");
        Check(IconSizing.Fit(Make(48,48,(_,_) => 0)) == null, "empty image fallback");
        byte[] rented = new byte[256 * 256 * 4];
        Array.Fill(rented, (byte)255, 37 * 37 * 4, rented.Length - 37 * 37 * 4);
        Check(IconSizing.Crop(rented, 37, 37) == null, "ignore unused buffer tail");
        Array.Fill(rented, (byte)255);
        var frozen = IconSizing.Crop(rented, 256, 256)!;
        Array.Clear(rented);
        frozen.CopyPixels(rented, 256 * 4, 0);
        Check(rented.All(b => b == 255), "frozen image owns its pixels");
        var stripe = IconSizing.Crop(rented, 1, 256)!;
        stripe.CopyPixels(rented, 256 * 4, 0);
        Check(rented.Count(b => b != 0) == 256 * 4, "reused icon padding stays transparent");
        var offset = IconSizing.Fit(Make(48, 48, (x, _) => (byte)(x < 16 ? 255 : 0)))!;
        offset.CopyPixels(rented, 48 * 4, 0);
        Check(Enumerable.Range(0, 48).All(x => rented[x * 4 + 3] == (x >= 16 && x < 32 ? 255 : 0)),
            "center a full-height image on a square canvas");
        var ico = Path.GetFullPath("src/SideDock.ico");
        if (File.Exists(ico))
            Check(Shell.ReadIcon(new Entry("missing", IconPath: ico))?.PixelWidth >= 220, "high-resolution ICO frame");
    }
    static void TestLayout()
    {
        foreach (var size in new Size[] { new(1080, 920), new(2700, 1252), new(1000, 2200), new(768, 430) })
        foreach (int n in new[] { 0, 1, 9, 25, 50, 399, 800 }) {
            var layout = new Layout();
            int seen = 0;
            for (int page = 0; ; page++) {
                layout.Measure(n, size.Width, size.Height, page);
                int first = layout.First;
                var frame = new Size(layout.Width, layout.Height);
                layout.Measure(n, frame.Width, frame.Height, page);
                Check(layout.First == first, "unstable page size");
                layout.Arrange();
                var zoom = Enumerable.Range(0,layout.Count).Select(i => layout.Lens(i, first + 2)).ToArray();
                Check(layout.Panel.Top >= 0 && layout.Panel.Left >= 0 && layout.Panel.Bottom <= frame.Height, "panel clipped");
                foreach (var cell in layout.Cells) {
                    Check(layout.Hit(cell.Center) == seen++, "hit mismatch");
                    Check(layout.Panel.Contains(cell.IconBox(zoom[cell.Index - first])), "icon overflow");
                }
                if (page == layout.Pages-1) break;
            }
            Check(seen == n, "missing page");
        }
        foreach (var style in new DockAppearance[] { new(36,9,1.6), new(24,48,1), new(96,0,2) }) {
            var layout = new Layout { Style = style };
            int seen = 0;
            for (int page = 0; ; page++) {
                bool HasCaption(int index) => index % 3 != 1;
                layout.Measure(123, 850, 620, page, HasCaption);
                int first = layout.First;
                layout.Measure(123, layout.Width, layout.Height, page, HasCaption);
                layout.Arrange();
                Check(layout.First == first && layout.Panel.Top >= 0, "unstable caption page");
                Check(layout.Panel.Width == layout.Columns * style.Step + 2 * style.Padding, "folder widened columns");
                foreach (var cell in layout.Cells.ToArray()) {
                    Check(cell.Index == seen++ && layout.Hit(cell.Center) == cell.Index, "mixed folder page");
                    if (!HasCaption(cell.Index)) continue;
                    foreach (int focus in new[] { cell.Index, cell.Index + 1, -1 }) {
                        layout.StartHover(focus);
                        foreach (double mix in new[] { 0, .5, 1 }) {
                            layout.Animate(mix);
                            var current = layout.Cells[cell.Index - layout.First];
                            var transform = current.CaptionTransform(current.IconBox(current.Zoom));
                            var width = layout.CaptionMaxWidth;
                            var text = Rect.Transform(new Rect(-width / 2, -7, width, 14), transform);
                            Check(current.Bounds.Contains(text) && layout.Hit(text.BottomRight) == cell.Index,
                                "caption exceeds hit target");
                            Check(layout.Panel.Contains(text) && !layout.Cells.Any(other => other.IconBox(other.Zoom).IntersectsWith(text)),
                                "zoom covers or clips caption");
                        }
                    }
                }
                if (page == layout.Pages - 1) break;
            }
            Check(seen == 123, "missing folder page");
        }
        var compact = new Layout { Style = new(36, 9, 1.6, 80) };
        compact.Measure(25, 2992, 1252, 0, index => index is 21 or 22);
        compact.Arrange();
        var folder = compact.Cells[22];
        Check(compact.Columns == 1, "compact folders need a second column");
        var idle = compact.Cells.ToArray();
        Check(folder.Center.Y - idle[21].Center.Y == 61 && idle[23].Center.Y - folder.Center.Y == 61 &&
            idle[24].Center.Y - idle[23].Center.Y == 45, "folder should add just one line at rest");
        compact.StartHover(22);
        for (int frame = 0; frame <= 10; frame++) {
            compact.Animate(frame / 10d);
            var current = compact.Cells[22];
            var box = current.IconBox(current.Zoom);
            var caption = folder.CaptionTransform(box);
            double scale = 1 + .6 * frame / 10;
            Check(Math.Abs(caption.M11 - scale) < .001 && Math.Abs(caption.M22 - scale) < .001 &&
                Math.Abs(caption.OffsetY - box.Bottom - 8 * scale) < .001, "caption zoom out of sync");
            Check(current.Center == folder.Center && compact.Hit(new Point(caption.OffsetX, caption.OffsetY), 22) == 22,
                "folder drifted or lost hover");
            if (frame > 0) Check(compact.Cells[21].Center.Y < idle[21].Center.Y &&
                compact.Cells[23].Center.Y > idle[23].Center.Y, "neighbours did not move apart");
        }
        foreach (int focus in new[] { 21, 22, 23, 21, -1 }) {
            var before = compact.Cells.ToArray();
            compact.StartHover(focus);
            compact.Animate(0);
            Check(compact.Cells.SequenceEqual(before), "jump on rapid hover");
            compact.Animate(focus < 0 ? 1 : .45);
            for (int i = 1; i < compact.Count; i++) {
                var previous = compact.Cells[i - 1];
                var current = compact.Cells[i];
                Check(previous.Center.Y + previous.Below < current.Center.Y - current.Above &&
                    compact.Hit(current.Center) == current.Index, "overlap or stale hit target");
            }
        }
        Check(compact.Cells.SequenceEqual(idle), "hover did not return to resting positions");
        var grid = new Layout();
        grid.Measure(25, 2992, 1252, 0);
        grid.Arrange();
        var top = grid.Cells[0];
        Check(grid.Columns == 2 && top.IconBox(1).Width == 80, "two-column lens");
        foreach (int next in new[] { 1, grid.Rows }) {
            var other = grid.Cells[next];
            Vector direction = (other.Center - top.Center) / grid.Step;
            Check(grid.Hit(top.Center + direction * 37, 0) == 0, "hover boundary jitter");
            Check(grid.Hit(top.Center + direction * 41, 0) == next, "hover boundary stuck");
            for (int frame = 0; frame <= 20; frame++) {
                double t = frame / 20d;
                var boxes = grid.Cells.Select(c => c.IconBox(
                    grid.Lens(c.Index, 0) * (1 - t) + grid.Lens(c.Index, next) * t)).ToArray();
                for (int i = 0; i < boxes.Length; i++) {
                    Check(grid.Panel.Contains(boxes[i]), "zoom overflow");
                    Check(!boxes.Skip(i+1).Any(boxes[i].IntersectsWith), "icons overlap during zoom");
                }
            }
        }
    }
    static void TestControl()
    {
        var image = new DrawingImage();
        var mutableMask = DockPaint.ShadowMask(image);
        Check(!image.IsFrozen && !mutableMask.IsFrozen, "respect mutable host images");
        image.Freeze();
        var frozenMask = DockPaint.ShadowMask(image);
        Check(frozenMask.IsFrozen && ReferenceEquals(frozenMask, DockPaint.ShadowMask(image)),
            "share frozen shadow masks across frames");
        var replacement = new DrawingImage();
        replacement.Freeze();
        Check(ReferenceEquals(DockPaint.ShadowMask(replacement).ImageSource, replacement),
            "a replacement icon gets its own shadow");
        Check(DockPaint.ShadowBitmap(image) == null, "keep vector shadows on the mask path");
        var dynamicIcon = new WriteableBitmap(16, 16, 96, 96, PixelFormats.Pbgra32, null);
        Check(DockPaint.ShadowBitmap(dynamicIcon) == null && !dynamicIcon.IsFrozen,
            "do not cache stale pixels from a mutable icon");
        byte[] alpha = [0,0,0,0, 12,32,64,128, 255,255,255,255];
        var bitmap = BitmapSource.Create(3, 1, 96, 96, PixelFormats.Pbgra32, null, alpha, 12);
        bitmap.Freeze();
        var shadow = DockPaint.ShadowBitmap(bitmap)!;
        Check(shadow.IsFrozen && ReferenceEquals(shadow, DockPaint.ShadowBitmap(bitmap)),
            "reuse a single frozen shadow across animated sizes");
        var sample = new byte[12];
        shadow.CopyPixels(sample, 12, 0);
        Check(sample.SequenceEqual(new byte[] {0,0,0,0, 5,3,0,19, 10,5,1,38}),
            "preserve transparent edges and premultiplied shadow tint");
        bitmap.CopyPixels(sample, 12, 0);
        Check(sample.SequenceEqual(alpha), "leave original icon pixels unchanged");
        var data = new ObservableCollection<Entry>();
        var dock = new QuickDock { Items = data };
        var canvas = new Grid { Background = new LinearGradientBrush(Color.FromRgb(39, 74, 126), Color.FromRgb(107, 173, 183), 55) };
        canvas.Children.Add(dock);
        void SizeIt() {
            canvas.Measure(new Size(580, 600));
            canvas.Arrange(new Rect(0, 0, 580, 600));
            canvas.UpdateLayout();
        }
        RenderTargetBitmap Render() {
            canvas.UpdateLayout();
            var bitmap = new RenderTargetBitmap(580, 600, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(canvas);
            return bitmap;
        }
        void Preview(string name) {
            var bitmap = Render();
            var png = new PngBitmapEncoder();
            png.Frames.Add(BitmapFrame.Create(bitmap));
            Directory.CreateDirectory("artifacts");
            using var stream = File.Create("artifacts/" + name + ".png");
            png.Save(stream);
        }
        SizeIt();
        Preview("empty");
        int launch = 0;
        dock.LaunchRequested += (_,e) => launch++;
        dock.FilesDropped += (_,e) => { int i=e.Index; foreach (var p in e.Paths) data.Insert(i++,new(p)); };
        dock.MoveRequested += (_,e) => {
            if (e.Destination is int i) data.Move(e.Source,i); else data.RemoveAt(e.Source);
        };
        string[] apps = ["notepad.exe", "mspaint.exe", "cmd.exe", "mmc.exe", "calc.exe", "control.exe",
            "Taskmgr.exe", "charmap.exe", "regedt32.exe", "mstsc.exe", "cleanmgr.exe", "winver.exe"];
        var files = apps.Select(x => Path.Combine(Environment.SystemDirectory,x)).ToArray();
        var payload = new DataObject(DataFormats.FileDrop,files);
        // WPF exposes no public constructor for the OLE drop event.
        var ctor = typeof(DragEventArgs).GetConstructors(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
            .Single(c => c.GetParameters().Length==5);
        var drop = (DragEventArgs)ctor.Invoke([payload, DragDropKeyStates.None, DragDropEffects.All | DragDropEffects.Link, dock, new Point(510,300)]);
        drop.RoutedEvent = DragDrop.DropEvent;
        dock.RaiseEvent(drop);
        Check(drop.Effects==DragDropEffects.Link && data.Count==files.Length, "non-destructive WPF drop");
        var cache = data.ToDictionary(i=>i, Shell.ReadIcon);
        dock.IconProvider = entry => cache[entry];
        SizeIt();
        Check(dock.PanelBounds.Width > 120, "second column");
        Point p = new(dock.PanelBounds.Right-36,dock.PanelBounds.Top+36);
        dock.BeginPress(p);
        dock.ReleaseAt(p);
        Check(launch==1, "launch");
        dock.BeginPress(p);
        dock.UpdatePointer(new(p.X,p.Y+60));
        dock.ReleaseAt(new(p.X,p.Y+60));
        Check(data[1].Name=="notepad","reorder");
        SizeIt();
        dock.BeginPress(p);
        dock.UpdatePointer(new(0,0));
        dock.ReleaseAt(new(0,0));
        Check(data.Count==11 && data[0].Name=="notepad","remove");
        SizeIt();
        var panel = dock.PanelBounds;
        var rim = new Int32Rect((int)panel.Left - 2, (int)panel.Top, 5, (int)panel.Height);
        byte[] EdgePixels() {
            byte[] pixels = new byte[rim.Width * rim.Height * 4];
            Render().CopyPixels(rim, pixels, rim.Width * 4, 0);
            return pixels;
        }
        var before = EdgePixels();
        foreach (int i in new[] { 0, 1, 7, 10, 6, -1, 2 }) {
            dock.FocusCell(i);
            Pump(56);
            Check(dock.PanelBounds == panel && before.SequenceEqual(EdgePixels()), $"moving glass edge at {i}: {panel} -> {dock.PanelBounds}");
        }
        Pump(310);
        Check(dock.PanelBounds == panel && before.SequenceEqual(EdgePixels()), "unstable glass after zoom");
        Preview("zoom");
    }
    static void TestDockMenuDismissal()
    {
        var store = new Library(Path.Combine(Temp, "menu-dismissal"));
        var item = new Entry(Path.Combine(Environment.SystemDirectory, "notepad.exe"));
        var shelf = new Shelf(null, [item]);
        store.Save(shelf);
        using var host = new DesktopHost(store, shelf);
        var window = Application.Current.Windows.OfType<EdgeWindow>().Single();
        var other = new Window { Title = "SideDock test", Width = 160, Height = 90,
            ShowInTaskbar = false, WindowStartupLocation = WindowStartupLocation.CenterScreen };
        try {
            other.Show();
            other.Activate();
            host.Show();
            Pump(350);
            Check(!window.IsActive, "revealing the dock stole focus");
            var work = window.Screen.Work;
            var position = new System.Drawing.Point((int)work.Left + 50, (int)work.Top + 70);
            foreach (bool submenu in new[] { false, true }) {
                var menu = host.ShowDockMenu(submenu ? new(0, item) : new(-1, null), position);
                Pump(100);
                Check(menu.Visible && window.Busy, "dock menu closed before outside interaction");
                var screens = menu.Items.OfType<System.Windows.Forms.ToolStripMenuItem>().Single(x => x.Text == UiText.Tr("Pin"));
                if (submenu) {
                    screens.ShowDropDown();
                    Pump(100);
                    Check(menu.Visible && screens.DropDown.Visible && window.Busy, "opening a submenu dismissed its parent");
                }
                other.Activate();
                Pump(120);
                Check(!menu.Visible && !screens.DropDown.Visible && !window.Busy,
                    $"outside activation left menu open (submenu={submenu}, dock active={window.IsActive}, target active={other.IsActive})");
            }
            var root = host.ShowDockMenu(new(-1, null), position);
            var pin = root.Items.OfType<System.Windows.Forms.ToolStripMenuItem>().Single(x => x.Text == UiText.Tr("Pin"));
            pin.ShowDropDown();
            Pump(100);
            var outside = new System.Drawing.Point((int)work.Right - 10, (int)work.Bottom - 10);
            host.CheckMenuPress(outside, false);
            Check(root.Visible && pin.DropDown.Visible, "moving outside dismissed the menu");
            foreach (var bounds in new[] { root.Bounds, pin.DropDown.Bounds }) {
                host.CheckMenuPress(new(bounds.Left + 10, bounds.Top + 10), true);
                host.CheckMenuPress(outside, true);
                host.CheckMenuPress(outside, false);
                Check(root.Visible && pin.DropDown.Visible, "press inside menu or submenu dismissed it");
            }
            host.CheckMenuPress(outside, true);
            Check(!root.Visible && !pin.DropDown.Visible && !window.Busy, "outside press without activation");
            Check(store.Load().Items.SequenceEqual(shelf.Items), "dismissing a menu changed shortcuts");
        } finally { other.Close(); }
    }

    static void TestMenus()
    {
        var store = new Library(Path.Combine(Temp,"menu"));
        var item = new Entry(Path.Combine(Environment.SystemDirectory, "notepad.exe"));
        var data = new Shelf(null, [item]);
        store.Save(data);
        using var host = new DesktopHost(store,data);
        using var menu = new System.Windows.Forms.ContextMenuStrip();
        void CheckListMenu(DockItemEventArgs? selection, string source)
        {
            host.Build(menu, selection);
            var names = menu.Items.OfType<System.Windows.Forms.ToolStripMenuItem>().Select(i => i.Text).ToArray();
            Check(names.Contains(UiText.Tr("ImportMenu")) && names.Contains(UiText.Tr("ExportMenu")), "shortcut list commands");
            Check(!names.Any(n => n?.Contains("RocketDock") == true), "old RocketDock menu still visible");
            Check(names.Count(n => n == UiText.Tr("SettingsMenu")) == 1 &&
                menu.Items[^3] is System.Windows.Forms.ToolStripSeparator &&
                menu.Items[^2].Text == UiText.Tr("SettingsMenu") &&
                menu.Items[^1].Text == UiText.Tr("Exit"), $"{source} menu should end with settings and exit");
        }
        CheckListMenu(null, "tray");
        CheckListMenu(new(-1, null), "dock background");
        CheckListMenu(new(0, item), "dock item");
        var list = menu.Items.OfType<System.Windows.Forms.ToolStripMenuItem>().ToList();
        Check(list.Any(x => x.Text == UiText.Tr("PropertiesMenu")), "missing properties");
        var sub = list.Single(x => x.Text == UiText.Tr("Pin"));
        Check(sub.DropDownItems.Count == Desktop.Screens().Count+2, "pin choices");
        sub.DropDownItems[2].PerformClick();
        Check(store.Load().MonitorId==Desktop.Screens()[0].Id, "pin save");
        host.Build(menu,new(0,item));
        menu.Items.OfType<System.Windows.Forms.ToolStripMenuItem>().Single(x => x.Text == UiText.Tr("Remove")).PerformClick();
        Check(store.Load().Items.Count == 0 && File.Exists(item.Path),"remove reference");
    }

    static void TestAppearance()
    {
        var store = new Library(Path.Combine(Temp, "settings"));
        var state = new Shelf(null, Enumerable.Range(1,25).Select(i => new Entry("Demo " + i)).ToList());
        store.Save(state);
        var oldJson = File.ReadAllText(store.FileName);
        var startupFolder = Path.Combine(Temp, "模拟启动目录");
        var executable = Path.Combine(Temp, "桌面 快捷图标", "SideDock.exe");
        Directory.CreateDirectory(Path.GetDirectoryName(executable)!);
        File.Copy(Environment.ProcessPath!, executable);
        var link = Path.Combine(startupFolder, "SideDock.lnk");
        var startup = new StartupShortcut(startupFolder, executable);
        using var host = new DesktopHost(store, state, startup);
        host.OpenSettings();
        var editor = host.Settings!;
        Pump(340);
        Check(editor.LaunchOnLogin.IsEnabled && editor.LaunchOnLogin.IsChecked == false, "startup default");
        var window = Application.Current.Windows.OfType<EdgeWindow>().Single();
        var dock = window.Dock;
        Check(window.IsVisible && window.Busy && dock.PreviewHover, "live preview not pinned");
        Check(window.Folders.Panel is { Preview: true, IsVisible: true }, "folder preview not shown");
        var bitmap = new RenderTargetBitmap((int)editor.ActualWidth, (int)editor.ActualHeight, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(editor);
        var png = new PngBitmapEncoder();
        png.Frames.Add(BitmapFrame.Create(bitmap));
        using (var stream = File.Create("artifacts/settings.png")) png.Save(stream);
        var bounds = dock.PanelBounds;
        Check(editor.EdgeRight.IsChecked == true, "default edge");
        foreach (var (choice, edge) in new[] { (editor.EdgeTop, DockEdge.Top), (editor.EdgeBottom, DockEdge.Bottom),
                                              (editor.EdgeLeft, DockEdge.Left), (editor.EdgeRight, DockEdge.Right) }) {
            choice.IsChecked = true;
            Pump(110);
            Check(dock.Appearance.Edge == edge && window.Folders.Panel!.Appearance.Edge == edge, "edge preview " + edge);
            Check(File.ReadAllText(store.FileName) == oldJson, "edge preview should not save");
        }
        byte Alpha(double x, double y)
        {
            dock.UpdateLayout();
            var frame = new RenderTargetBitmap((int)dock.ActualWidth, (int)dock.ActualHeight, 96, 96, PixelFormats.Pbgra32);
            frame.Render(dock);
            var pixel = new byte[4];
            frame.CopyPixels(new Int32Rect((int)x, (int)y, 1, 1), pixel, 4, 0);
            return pixel[3];
        }
        editor.Transparency.Value = 0;
        Pump(50);
        Check(Alpha(bounds.Right - 5, bounds.Top + 47) > 220, "solid glass");
        editor.Transparency.Value = 100;
        editor.Scale.Value = 100;
        Pump(50);
        Check(Alpha(bounds.Right - 5, bounds.Top + 47) < 5, "transparent glass");
        Check(Alpha(bounds.Right - 47, bounds.Top + 47) > 240, "background faded the icon");
        Check(Alpha(bounds.Right - 47 + 32, bounds.Top + 117) < 15, "unmagnified preview");
        editor.Scale.Value = 160;
        Pump(50);
        Check(Alpha(bounds.Right - 47 + 32, bounds.Top + 117) > 240, "live zoom preview");
        editor.IconSize.Value = 64;
        editor.Spacing.Value = 10;
        editor.Scale.Value = 185;
        editor.Transparency.Value = 78;
        Pump(90);
        var expected = new DockAppearance(64, 10, 1.85, 78);
        Check(dock.Appearance == expected && bounds != dock.PanelBounds, "live appearance");
        var preview = window.Folders.Panel!;
        Check(preview.Appearance == expected && preview.Tiles.Width == preview.Tiles.Columns * preview.TileWidth,
            "folder preview did not update");
        Check(Math.Abs(((DockGlyph)((Button)preview.Tiles.Children[1]).Content).IconWidth - 118.4) < .01,
            "folder preview magnification");
        Check(File.ReadAllText(store.FileName) == oldJson, "preview wrote settings");
        editor.LaunchOnLogin.IsChecked = true;
        Check(!File.Exists(link), "startup changed during preview");
        editor.EdgeLeft.IsChecked = true;
        editor.Cancel.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Pump(70);
        Check(!Directory.Exists(startupFolder), "cancel touched startup folder");
        Check(!dock.PreviewHover && dock.Appearance == state.Appearance && dock.PanelBounds == bounds, "cancel preview");
        Check(!window.Folders.Visible, "folder preview left open");
        host.OpenSettings();
        editor = host.Settings!;
        editor.EdgeBottom.IsChecked = true;
        expected = expected with { Edge = DockEdge.Bottom };
        editor.IconSize.Value = 64;
        editor.Spacing.Value = 10;
        editor.Scale.Value = 185;
        editor.Transparency.Value = 78;
        editor.LaunchOnLogin.IsChecked = true;
        editor.Save.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Check(startup.IsEnabled() && Shell.LinkTarget(link) == executable, "startup target with spaces and Chinese");
        Check(store.Load().Appearance == expected && store.Load().Items.SequenceEqual(state.Items), "settings persistence");
        host.OpenSettings();
        editor = host.Settings!;
        Check(editor.Current == expected, "settings reopen");
        Check(editor.LaunchOnLogin.IsChecked == true, "startup not restored");
        editor.Defaults.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Check(editor.LaunchOnLogin.IsChecked == true, "appearance reset changed startup");
        Check(dock.Appearance == DockAppearance.Default, "restore defaults");
        editor.LaunchOnLogin.IsChecked = false;
        editor.Close();
        Check(startup.IsEnabled(), "closing changed startup");
        Check(dock.Appearance == expected && store.Load().Appearance == expected, "discard defaults");
        host.OpenSettings();
        editor = host.Settings!;
        editor.LaunchOnLogin.IsChecked = false;
        var backup = File.ReadAllText(store.FileName + ".bak");
        editor.Save.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Check(!File.Exists(link) && File.Exists(executable), "disabling should remove only the startup link");
        Check(File.ReadAllText(store.FileName + ".bak") == backup, "startup-only save overwrote appearance backup");
        File.Copy(Path.Combine(Temp, "测试.lnk"), link);
        host.OpenSettings();
        editor = host.Settings!;
        Check(!editor.LaunchOnLogin.IsEnabled && editor.Save.IsEnabled, "conflicting shortcut");
        editor.Save.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Check(File.ReadAllBytes(link).SequenceEqual(File.ReadAllBytes(Path.Combine(Temp, "测试.lnk"))),
            "unrelated startup shortcut modified");
        foreach (var style in new DockAppearance[] { new(24,0,1,100),new(96,0,2,0),new(96,48,2,20) }) {
            var layout = new Layout { Style = style };
            layout.Measure(25, 1200, 970, 0);
            layout.Arrange();
            Check(layout.Step == style.IconSize + style.Spacing, "adjustable spacing");
            foreach (var cell in layout.Cells) {
                Check(layout.Panel.Contains(cell.IconBox(1)), "zoom clipped");
                Check(cell.IconBox(1).Width == style.IconSize * style.HoverScale, "zoom factor");
            }
            Check(layout.Hit(layout.Cells[1].Center,0) == 1, "zoom captured neighbour");
        }
    }

    static void TestDisplays()
    {
        var all = Desktop.Screens();
        Check(all.Count>0 && all.Select(s=>s.Id).Distinct().Count()==all.Count, "monitor IDs");
        var primary = all.First(s=>s.Primary);
        var other = primary with { Id="second", Primary=false };
        Check(Display.Select([primary,other],"second")==other, "identical screens");
        Check(Display.Select([primary],"second")==primary, "offline fallback");
        var items = Enumerable.Range(1,25).Select(n=>new Entry($"Entry {n}")).ToList();
        var edge = new EdgeWindow(new Shelf(null,items));
        Check(!edge.IsVisible, "start hidden");
        foreach(var s in all) {
            edge.RefreshScreen(s.Id);
            edge.Opacity = 0;
            edge.Show();
            edge.Position();
            Pump(120);
            var origin = edge.PointToScreen(new Point(0,0));
            var corner = edge.PointToScreen(new Point(edge.ActualWidth,edge.ActualHeight));
            Console.WriteLine($"{s.Label} DPI {s.Dpi} ({origin} - {corner}), work {s.Work} panel {edge.Dock.PanelBounds}");
            Check(s.AtEdge(new(s.Right-1,s.Bounds.Top+30)), "right edge");
            Check(!s.AtEdge(new(s.Right-30,s.Bounds.Top+30)), "outside edge");
            Check(Math.Abs(corner.X-s.Work.Right)<2 && origin.Y>=s.Work.Top-1 && corner.Y<=s.Work.Bottom+1,"monitor pin");
            foreach (var side in Enum.GetValues<DockEdge>()) {
                var manual = DockAppearance.Default with { Edge = side, ManualSize = true, PanelLength = 601, PanelDepth = 81 };
                edge.Preview(manual);
                Pump(75);
                var panel = edge.Dock.PanelBounds;
                var expected = manual.Horizontal ? new Size(601, 81) : new Size(81, 601);
                Check(panel.Size == expected, $"{s.Dpi}× {side} manual size {panel.Size} vs {expected}");
                // The hidden dock has a slide transform. Check its resting position in the window.
                var topLeft = edge.PointToScreen(panel.TopLeft);
                var bottomRight = edge.PointToScreen(panel.BottomRight);
                double gap = side switch {
                    DockEdge.Left => topLeft.X - s.Work.Left, DockEdge.Right => s.Work.Right - bottomRight.X,
                    DockEdge.Top => topLeft.Y - s.Work.Top, _ => s.Work.Bottom - bottomRight.Y
                };
                Check(Math.Abs(gap - 3 * s.Dpi) < 2, $"{s.Dpi}× {side} inset {gap}");
            }
            edge.Preview(DockAppearance.Default);
            edge.Hide();
        }
        edge.RefreshScreen(primary.Id);
        var border = new Point(primary.Right - 1, primary.Work.Top + 40);
        var away = new Point(primary.Work.Left + 20, primary.Work.Top + 40);
        edge.Tick(away);
        edge.Tick(border);
        Pump(170);
        edge.Tick(border);
        Check(edge.IsVisible, "first frame hidden");
        Pump(270);
        edge.Tick(border);
        Check(edge.IsVisible && edge.Opacity == 1, "edge reveal");
        edge.Tick(away);
        Pump(320);
        edge.Tick(away);
        Pump(280);
        edge.Tick(away);
        Check(!edge.IsVisible, "edge did not hide");
        edge.Close();
    }
}
