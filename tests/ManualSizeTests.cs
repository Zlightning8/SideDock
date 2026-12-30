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
    static void TestManualSettings()
    {
        var store = new Library(Path.Combine(Temp, "manual"));
        var shelf = new Shelf(null, Enumerable.Range(0, 18).Select(i => new Entry($"Demo {i}")).ToList());
        store.Save(shelf);
        var before = File.ReadAllText(store.FileName);
        using var host = new DesktopHost(store, shelf, new StartupShortcut(Path.Combine(Temp, "manual-start"), Environment.ProcessPath!));
        host.OpenSettings();
        var editor = host.Settings!;
        var dock = Application.Current.Windows.OfType<EdgeWindow>().Single().Dock;
        Pump(370);
        var original = dock.PanelBounds;
        void Expect(int width, int height)
        {
            Pump(80);
            Check(editor.PanelWidth.Text == width.ToString() && editor.PanelHeight.Text == height.ToString(),
                $"wrong fields {editor.PanelWidth.Text} × {editor.PanelHeight.Text}, expected {width} × {height}");
            Check(dock.PanelBounds.Size == new Size(width, height),
                $"wrong panel {dock.PanelBounds} for {editor.Current.Edge} {width} × {height}");
        }
        Check(editor.AutoSize.IsChecked == true && !editor.PanelWidth.IsEnabled, "default auto sizing");
        editor.ManualSize.IsChecked = true;
        Expect((int)original.Width, (int)original.Height);
        editor.PanelWidth.Text = "80";
        editor.PanelHeight.Text = "600";
        Expect(80, 600);
        editor.EdgeLeft.IsChecked = true;
        Expect(80, 600);
        editor.EdgeTop.IsChecked = true;
        Expect(600, 80);
        var image = new RenderTargetBitmap((int)editor.ActualWidth, (int)editor.ActualHeight, 96, 96, PixelFormats.Pbgra32);
        image.Render(editor);
        var png = new PngBitmapEncoder();
        png.Frames.Add(BitmapFrame.Create(image));
        using (var output = File.Create("artifacts/settings-manual.png")) png.Save(output);
        editor.EdgeBottom.IsChecked = true;
        Expect(600, 80);
        editor.PanelHeight.Text = "120";
        editor.PanelWidth.Text = "720";
        Expect(720, 120);
        editor.EdgeRight.IsChecked = true;
        Expect(120, 720);
        foreach (string invalid in new[] { "", "0", "-1", "abc", "2.5" }) {
            editor.PanelWidth.Text = invalid;
            Check(!editor.Save.IsEnabled, "invalid manual dimension " + invalid);
        }
        editor.PanelWidth.Text = "99999";
        Pump(80);
        Check(editor.Save.IsEnabled && dock.PanelBounds.Width < 99999 &&
            editor.PanelHint.Text == UiText.Tr("LimitedSize", dock.PanelBounds.Width, dock.PanelBounds.Height),
            "oversize panel feedback");
        editor.PanelWidth.Text = "120";
        editor.AutoSize.IsChecked = true;
        Expect((int)original.Width, (int)original.Height);
        editor.ManualSize.IsChecked = true;
        Expect(120, 720);
        editor.EdgeTop.IsChecked = true;
        Expect(720, 120);
        Check(File.ReadAllText(store.FileName) == before, "manual preview persisted");
        editor.Save.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        var saved = store.Load();
        Check(saved.Appearance is { ManualSize: true, PanelLength: 720, PanelDepth: 120, Edge: DockEdge.Top }
            && saved.Items.SequenceEqual(shelf.Items), "manual save");
        host.OpenSettings();
        editor = host.Settings!;
        Expect(720, 120);
        editor.Defaults.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Expect((int)original.Width, (int)original.Height);
        Check(editor.Current == DockAppearance.Default, "reset manual sizing");
        editor.Cancel.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Pump(80);
        Check(dock.Appearance == saved.Appearance && dock.PanelBounds.Size == new Size(720, 120), "cancel restored manual size");
    }

    static void TestManualLayout()
    {
        foreach (var edge in Enum.GetValues<DockEdge>())
        foreach (var style in new DockAppearance[] { new(), new(36, 10), new(96, 0, 2), new(24, 48, 2) })
        foreach (var (length, depth) in new[] { (600, 120), (315, 218), (100, 65), (1, 1), (9000, 9000) }) {
            var look = style with { ManualSize = true, Edge = edge, PanelLength = length, PanelDepth = depth };
            var grid = new Layout { Style = look };
            void Arrange(int total, int page)
            {
                grid.Measure(total, 1100, 800, page, i => i % 2 == 0);
                grid.Measure(total, grid.Width, grid.Height, page, i => i % 2 == 0);
                grid.Arrange();
            }
            Arrange(0, 0);
            var panel = grid.Panel;
            Check(new Rect(0, 0, grid.Width, grid.Height).Contains(panel), "manual panel outside window");
            if (length == 600) Check(panel.Size == (look.Horizontal ? new Size(600, 120) : new Size(120, 600)), "manual size");
            int seen = 0;
            for (int page = 0; ; page++) {
                Arrange(43, page);
                Check(grid.Panel == panel && grid.First == seen && grid.Count > 0, "manual page resized or skipped items");
                seen += grid.Count;
                foreach (int focus in new[] { grid.First, grid.First + grid.Rows / 2, seen - 1 }) {
                    grid.StartHover(focus);
                    grid.Animate(1);
                    foreach (var cell in grid.Cells) {
                        var icon = cell.IconBox(cell.Zoom);
                        Check(panel.Contains(icon) && grid.Hit(cell.Center) == cell.Index,
                            $"manual icon {look} #{cell.Index} {icon} in {panel}");
                        if (!cell.Captioned) continue;
                        double width = grid.CaptionMaxWidth;
                        var text = Rect.Transform(new Rect(-width / 2, -7, width, 14), cell.CaptionTransform(icon));
                        Check(panel.Contains(text) && grid.Hit(new Point(text.X + text.Width / 2, text.Y + text.Height / 2)) == cell.Index,
                            $"manual caption {look} #{cell.Index} {text} in {panel}");
                    }
                }
                if (page + 1 == grid.Pages) break;
            }
            Check(seen == 43, "manual paging lost items");
        }
    }
}
