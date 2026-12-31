using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using SideDock.Controls;

namespace SideDock.Tests;

internal static partial class Program
{
    static void TestEdgePreview()
    {
        var store = new Library(Path.Combine(Temp, "live-edge"));
        var items = Enumerable.Range(0, 15).Select(i => new Entry(Path.Combine(Temp, $"item{i}.exe"))).ToList();
        items.Add(new(Directory.CreateDirectory(Path.Combine(Temp, "素材")).FullName));
        items.Add(new(Directory.CreateDirectory(Path.Combine(Temp, "工具")).FullName));
        var state = new Shelf(null, items) { Appearance = new(36, 10, 1.6, 80) };
        store.Save(state);
        var before = File.ReadAllText(store.FileName);
        using var host = new DesktopHost(store, state, new StartupShortcut(Path.Combine(Temp, "preview-startup"), Environment.ProcessPath!));
        var window = Application.Current.Windows.OfType<EdgeWindow>().Single();
        var dock = window.Dock;
        var icon = new DrawingImage();
        icon.Freeze();
        dock.IconProvider = _ => icon;
        host.OpenSettings();
        var editor = host.Settings!;
        Pump(420);
        var original = dock.PanelBounds;
        Check(dock.ItemCenter(16) != null, "initial right layout");
        foreach (var choice in new[] { editor.EdgeTop, editor.EdgeBottom }) {
            choice.IsChecked = true;
            Pump(140);
            var horizontal = dock.PanelBounds;
            Check(horizontal.Width > horizontal.Height && dock.ItemCenter(16) != null, "horizontal preview");
            editor.EdgeRight.IsChecked = true;
            Pump(140);
            Check(dock.PanelBounds == original && dock.ItemCenter(16) != null,
                $"{choice.Content} to right: expected {original}, got {dock.PanelBounds}, window {window.RenderSize}");
            Check(window.Folders.Panel!.Appearance.Edge == DockEdge.Right &&
                Math.Abs(window.Folders.Panel.ScreenBounds.Right - dock.PointToScreen(original.TopLeft).X) < 2,
                "folder preview anchor after edge switch");
            var tile = (System.Windows.Controls.Button)window.Folders.Panel.Tiles.Children[0];
            Check(ReferenceEquals(((DockGlyph)tile.Content).Source, icon), "preview reuses the dock image");
            choice.IsChecked = true;
            Pump(110);
            Check(dock.PanelBounds == horizontal, "repeat horizontal preview");
            editor.EdgeLeft.IsChecked = true;
            Pump(110);
            Check(dock.PanelBounds.Size == original.Size && dock.ItemCenter(16) != null, "horizontal to left preview");
        }
        Check(File.ReadAllText(store.FileName) == before, "preview changed settings");
        editor.Close();
        Pump(80);
        Check(dock.PanelBounds == original && !window.Folders.Visible, "preview cancel did not restore right layout");
    }

    static void TestEdges()
    {
        var store = new Library(Path.Combine(Temp, "edges"));
        Directory.CreateDirectory(Path.GetDirectoryName(store.FileName)!);
        File.WriteAllText(store.FileName, """{"Items":[],"Appearance":{"IconSize":36,"Spacing":10,"HoverScale":1.6,"Transparency":80}}""");
        var original = store.Load().Appearance;
        Check(original.Edge == DockEdge.Right && original.IconSize == 36, "legacy appearance");
        var screen = Desktop.Screens().Single(s => s.Primary);
        var app = new Entry(Path.Combine(Environment.SystemDirectory, "notepad.exe"));
        var folder = new Entry(Temp, "常用工具");
        var icons = new[] { app, folder }.ToDictionary(item => item, Shell.ReadIcon);
        foreach (var side in Enum.GetValues<DockEdge>()) {
            var style = original with { Edge = side };
            Point Border(Rect r) => side switch {
                DockEdge.Left => new(r.Left, r.Top + r.Height / 2),
                DockEdge.Right => new(r.Right - 1, r.Top + r.Height / 2),
                DockEdge.Top => new(r.Left + r.Width / 2, r.Top),
                _ => new(r.Left + r.Width / 2, r.Bottom - 1)
            };
            var border = Border(screen.Bounds);
            Check(screen.AtEdge(border, side) && screen.AtEdge(Border(screen.Work), side), "activation " + side);
            Check(!Enum.GetValues<DockEdge>().Any(other => other != side && screen.AtEdge(border, other)), "wrong edge");
            var window = new EdgeWindow(new Shelf(screen.Id, []) { Appearance = style });
            try {
                window.Tick(border);
                Pump(175);
                window.Tick(border);
                Check(window.IsVisible, "edge did not reveal " + side);
                Pump(265);
                window.Tick(border);
                var dock = window.Dock;
                Check(dock.RenderTransform.Value.IsIdentity, "stale slide offset after reveal " + side);
                Check(dock.ContainsPointer(new Point(dock.PanelBounds.Left + 15, dock.PanelBounds.Top + 15)), "empty dock");
                dock.Items = new[] { app, folder, app, app, folder, app };
                dock.CaptionProvider = item => item.Title;
                dock.IconProvider = item => icons[item];
                window.Position();
                Pump(55);
                var center = dock.ItemCenter(1)!.Value;
                dock.UpdatePointer(center);
                Pump(240);
                var label = center + new Vector(0, style.Horizontal ? 23 : 42);
                Check(dock.ItemAt(center) == 1 && dock.ItemAt(label) == 1, "hovered label " + side);
                if (style.Horizontal)
                    Check(dock.PanelBounds.Height == 72 && dock.PanelBounds.Height == style.Step + 2 * style.Padding,
                        "folder enlarged single row");
                var image = new RenderTargetBitmap((int)dock.ActualWidth, (int)dock.ActualHeight, 96, 96, PixelFormats.Pbgra32);
                image.Render(dock);
                var png = new PngBitmapEncoder();
                png.Frames.Add(BitmapFrame.Create(image));
                using (var output = File.Create($"artifacts/edge-{side}.png")) png.Save(output);
                int insertion = -1;
                dock.FilesDropped += (_, e) => insertion = e.Index;
                var ctor = typeof(DragEventArgs).GetConstructors(System.Reflection.BindingFlags.Instance |
                    System.Reflection.BindingFlags.NonPublic).Single(c => c.GetParameters().Length == 5);
                foreach (int sign in new[] { -1, 1 }) {
                    var p = center + (style.Horizontal ? new Vector(sign * 6, -2) : new Vector(-2, sign * 6));
                    var payload = new DataObject(DataFormats.FileDrop, new[] { app.Path });
                    var drop = (DragEventArgs)ctor.Invoke([payload, DragDropKeyStates.None, DragDropEffects.Link, dock, p]);
                    drop.RoutedEvent = DragDrop.DropEvent;
                    dock.RaiseEvent(drop);
                    Check(insertion == (sign == -1 ? 1 : 2), "drop position " + side);
                }
                int? move = null;
                dock.MoveRequested += (_, e) => move = e.Destination;
                dock.BeginPress(center);
                var last = dock.ItemCenter(5)!.Value;
                dock.UpdatePointer(last);
                dock.ReleaseAt(last);
                Check(move == 5, "drag reorder " + side);
                var away = screen.Work.TopLeft + new Vector(110, 120);
                window.Tick(away);
                Pump(270);
                window.Tick(away);
                Check(!window.IsVisible, "auto hide " + side);
            } finally { window.Close(); }

            if (style.Horizontal) TestRowHeight(side);
            foreach (var appearance in new[] { style, new DockAppearance(96, 0, 2) { Edge = side } }) {
                var grid = new Layout { Style = appearance };
                int seen = 0;
                for (int page = 0; ; page++) {
                    grid.Measure(417, 890, 620, page, i => i % 2 == 0);
                    grid.Measure(417, grid.Width, grid.Height, page, i => i % 2 == 0);
                    grid.Arrange();
                    grid.StartHover(grid.First);
                    grid.Animate(1);
                    foreach (var cell in grid.Cells) {
                        Check(cell.Index == seen++ && grid.Hit(cell.Center) == cell.Index, "page order " + side);
                        var box = cell.IconBox(cell.Zoom);
                        Check(grid.Panel.Contains(box), "clipped icon " + side);
                        if (cell.Captioned) {
                            var width = grid.CaptionMaxWidth;
                            var text = Rect.Transform(new Rect(-width / 2, -7, width, 14), cell.CaptionTransform(box));
                            Check(grid.Panel.Contains(text) && grid.Hit(text.BottomRight) == cell.Index,
                                $"clipped label {side} #{cell.Index} text {text} slot {cell.Bounds} panel {grid.Panel} hit {grid.Hit(text.BottomRight)}");
                        }
                    }
                    if (page + 1 == grid.Pages) break;
                }
                Check(seen == 417, "lost page " + side);
            }
        }
    }

    static void TestRowHeight(DockEdge side)
    {
        foreach (var style in new[] { new DockAppearance(36, 10, 1.6), new(24, 0, 1), new(24, 20, 1.6),
                                      new(96, 0, 2), new(50, 20, 1.6), new(24, 48, 2) }) {
            var plain = new Layout { Style = style with { Edge = side } };
            var folders = new Layout { Style = plain.Style };
            foreach (int count in new[] { 1, 6, 17, 61 }) {
                plain.Measure(count, 900, 620, 0);
                folders.Measure(count, 900, 620, 0, _ => true);
                plain.Arrange();
                folders.Arrange();
                Check(plain.Panel == folders.Panel && plain.Height == folders.Height && plain.Pages == folders.Pages,
                    "folder changed bar geometry");
                foreach (int focus in new[] { 0, folders.Rows / 2, folders.Count - 1, -1 }) {
                    folders.StartHover(focus);
                    foreach (double t in new[] { .5, 1d }) {
                        folders.Animate(t);
                        foreach (var cell in folders.Cells) {
                            var icon = cell.IconBox(cell.Zoom);
                            var width = folders.CaptionMaxWidth;
                            var text = Rect.Transform(new Rect(-width / 2, -7, width, 14), cell.CaptionTransform(icon));
                            Check(plain.Panel.Contains(icon) && plain.Panel.Contains(text) &&
                                folders.Hit(new Point(text.X + text.Width / 2, text.Y + text.Height / 2)) == cell.Index,
                                $"folder overflow {side} {style.IconSize}/{style.Spacing} #{cell.Index} {text} panel {plain.Panel}");
                        }
                    }
                }
            }
        }
    }
}
