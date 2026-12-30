using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using SideDock.Controls;

namespace SideDock.Tests;

internal static partial class Program
{
    static void TestShortcutLists()
    {
        var store = new Library(Path.Combine(Temp, "列表"));
        var app = new Entry(@"D:\常用工具\编辑器.exe", "文档编辑器", "--open " + "\"项目 A\"",
            @"D:\我的文档", @"D:\图标\编辑器.ico");
        var folder = new Entry(@"D:\资料\参考文档", "参考文档");
        var link = new Entry(@"E:\外接盘\启动.lnk", "离线项目");
        var alternate = app with { Arguments = "--new", Title = "新建文档" };
        var imported = new Shelf("other", [app, folder, alternate, link]);
        var original = new Shelf("local", [new Entry(@"C:\Windows\notepad.exe"), app with { Title = "本机名称" }])
            { Appearance = new(42, 12, 1.3, 60) };
        store.Save(original);
        string before = File.ReadAllText(store.FileName);
        var file = Path.Combine(Temp, "快捷方式 列表.json");
        store.ExportList(file, new Shelf(null, []));
        Check(Library.ReadList(file).Count == 0, "empty list");
        store.ExportList(file, imported);
        using (var doc = JsonDocument.Parse(File.ReadAllText(file)))
            Check(doc.RootElement.EnumerateObject().Single().Name == "Items", "export leaked local settings");
        Check(Library.ReadList(file).SequenceEqual(imported.Items), "entry metadata and order");
        Check(Library.ReadList(store.FileName).SequenceEqual(original.Items), "existing config import");
        foreach (var target in new[] { store.FileName.ToUpperInvariant(), store.FileName + ".bak" }) {
            try { store.ExportList(target, imported); throw new Exception("exported over config"); }
            catch (IOException) { Check(File.ReadAllText(store.FileName) == before, "protected destination"); }
        }
        var bad = Path.Combine(Temp, "bad.json");
        foreach (var json in new[] { "{", "null", "{}", """{"Items":[null]}""", """{"Items":[{}]}""",
            """{"Items":[{"Path":"C:\\valid.exe"},{"Path":"relative.exe"}]}""", """{"Items":[{"Path":"C:\\bad\u0000.lnk"}]}""" }) {
            File.WriteAllText(bad, json);
            try { Library.ReadList(bad); throw new Exception("accepted invalid list"); }
            catch (InvalidDataException) { Check(File.ReadAllText(store.FileName) == before, "invalid import"); }
        }
        var ini = Path.Combine(Temp, "Settings.ini");
        File.WriteAllText(ini, """
            [Software\RocketDock\Icons]
            count=2
            0-Command=D:\工具.exe
            0-Title=工具
            0-Arguments=--open
            0-FileName=icons\工具.ico
            1-IsSeparator=1
            """);
        Check(Library.ReadList(ini).Single() == new Entry(@"D:\工具.exe", "工具", "--open",
            IconPath: Path.Combine(Temp, @"icons\工具.ico")), "RocketDock file import");

        using var host = new DesktopHost(store, original);
        void Preview(Action<ImportWindow> action)
        {
            var task = Application.Current.Dispatcher.InvokeAsync(() => {
                var dialog = Application.Current.Windows.OfType<ImportWindow>().Single();
                try { action(dialog); }
                finally { if (dialog.IsVisible) dialog.Close(); }
            }, DispatcherPriority.ApplicationIdle);
            host.ImportList(file);
            task.Task.GetAwaiter().GetResult();
        }
        Preview(dialog => {
            Check(dialog.Merge.IsChecked == true && dialog.Confirm.IsEnabled, "default to merge");
            Check(dialog.PreviewList.Items.Count == 4 && (string)dialog.Merge.Content == UiText.Tr("Merge", 3, 1), "import counts");
            var bitmap = new RenderTargetBitmap((int)dialog.ActualWidth, (int)dialog.ActualHeight, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(dialog);
            var png = new PngBitmapEncoder();
            png.Frames.Add(BitmapFrame.Create(bitmap));
            Directory.CreateDirectory("artifacts");
            using var stream = File.Create("artifacts/import.png");
            png.Save(stream);
            dialog.Replace.IsChecked = true;
        });
        Check(File.ReadAllText(store.FileName) == before && !File.Exists(store.FileName + ".bak"), "cancel import");
        Preview(dialog => dialog.Confirm.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)));
        var merged = store.Load();
        Check(merged.Items.SequenceEqual(original.Items.Concat([folder, alternate, link])), "merge order and local metadata");
        Check(File.ReadAllText(store.FileName + ".bak") == before, "merge backup");
        store.ExportList(file, imported with { Items = [.. imported.Items, link with { Path = link.Path.ToLowerInvariant() }] });
        Preview(dialog => {
            Check(!dialog.Confirm.IsEnabled && dialog.PreviewList.Items.Count == 4, "duplicate entries");
            dialog.Replace.IsChecked = true;
            Check(dialog.Confirm.IsEnabled, "replace when all entries exist");
            dialog.Confirm.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        });
        var restored = store.Load();
        Check(restored.Items.SequenceEqual(imported.Items) && restored.Appearance == original.Appearance &&
              restored.MonitorId == original.MonitorId, "replace only shortcuts");
        Check(Library.ReadList(store.FileName + ".bak").SequenceEqual(merged.Items), "replace backup");
        Check(Application.Current.Windows.OfType<EdgeWindow>().Single().Dock.Items.SequenceEqual(imported.Items),
            "import immediately applied to dock");
    }
}
