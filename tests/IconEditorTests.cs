using System;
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
    static void TestIconEditor()
    {
        var store = new Library(Path.Combine(Temp, "图标配置"));
        var folder = Directory.CreateDirectory(Path.Combine(Temp, "设计素材")).FullName;
        var item = new Entry(folder, "设计素材", WorkingDirectory: Temp);
        var other = new Entry(Temp);
        var shelf = new Shelf(null, [other, item]);
        store.Save(shelf);
        var before = File.ReadAllText(store.FileName);
        using var host = new DesktopHost(store, shelf);
        using var menu = new System.Windows.Forms.ContextMenuStrip();
        var dock = Application.Current.Windows.OfType<EdgeWindow>().Single().Dock;

        void Click(Button button)
        {
            Check(button.IsEnabled, "disabled icon action");
            button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        }
        void Edit(Action<IconWindow> edit)
        {
            host.Build(menu, new(1, dock.Items[1]));
            var task = Application.Current.Dispatcher.InvokeAsync(() => {
                var editor = Application.Current.Windows.OfType<IconWindow>().Single();
                try { edit(editor); }
                finally { if (editor.IsVisible) editor.Close(); }
            }, DispatcherPriority.ApplicationIdle);
            menu.Items.OfType<System.Windows.Forms.ToolStripMenuItem>().Single(i => i.Text == UiText.Tr("ChangeIconMenu")).PerformClick();
            task.Task.GetAwaiter().GetResult();
        }
        void Load(IconWindow editor, string path)
        {
            var task = editor.LoadFile(path);
            for (int i = 0; !task.IsCompleted && i < 200; i++) Pump(15);
            Check(task.IsCompletedSuccessfully, "icon load timed out");
        }
        void Write(string path, BitmapSource bitmap)
        {
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(bitmap));
            using var stream = File.Create(path);
            encoder.Save(stream);
        }
        var blue = FolderIcons.Palette[0];
        // A saved preset can first be rendered on the icon worker at startup.
        using (var icons = new Icons(dock.Dispatcher, () => { })) {
            icons.Start();
            var startup = item with { IconPath = blue.Key };
            for (int i = 0; i < 100 && icons.Get(startup) == null; i++) Pump(15);
            Check(icons.Get(startup) == blue.Image && blue.Image.IsFrozen, "load saved preset on worker");
        }
        Edit(editor => {
            Check(!editor.Reset.IsEnabled && !editor.Save.IsEnabled, "initial icon actions");
            Click((Button)editor.Palette.Children[0]);
            Check(editor.Preview.Source == blue.Image && editor.Save.IsEnabled, "preview preset");
            editor.UpdateLayout();
            var bitmap = new RenderTargetBitmap((int)editor.ActualWidth, (int)editor.ActualHeight, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(editor);
            Directory.CreateDirectory("artifacts");
            Write("artifacts/icon-editor.png", bitmap);
        });
        Check(File.ReadAllText(store.FileName) == before && !File.Exists(store.FileName + ".bak"), "cancel icon");
        Edit(editor => { Click((Button)editor.Palette.Children[0]); Click(editor.Save); });
        var updated = item with { IconPath = blue.Key };
        Check(store.Load().Items.SequenceEqual([other, updated]) && dock.Items[1] == updated, "saved folder icon");
        Check(dock.IconProvider!(updated) == blue.Image && Shell.ReadIcon(updated) == blue.Image, "render preset");
        var export = Path.Combine(Temp, "带图标.json");
        store.ExportList(export, store.Load());
        Check(Library.ReadList(export)[1] == updated, "portable preset");
        var file = Path.Combine(Temp, "自选图片.png");
        File.WriteAllText(file, "broken");
        Edit(editor => {
            Load(editor, file);
            Check(!editor.Save.IsEnabled && editor.IconPath == blue.Key && editor.Error.Text.Length > 0, "reject broken image");
            Write(file, blue.Image);
            Load(editor, file);
            Check(editor.IconPath == file && editor.Error.Text == "" && editor.Preview.Source != null, "preview file");
            Click(editor.Save);
        });
        var custom = store.Load().Items[1];
        Check(custom == item with { IconPath = file } && Shell.ReadCustom(file) != null, "saved custom image");
        var previous = dock.IconProvider!(custom);
        Write(file, FolderIcons.Palette[2].Image);
        Edit(editor => { Load(editor, file); Click(editor.Save); });
        Check(dock.IconProvider!(custom) != previous, "re-select edited image");
        File.Delete(file);
        Check(Shell.ReadIcon(custom) != null, "missing file falls back to shell");
        string portrait = Path.Combine(Temp, "竖图.jpeg");
        var jpeg = new JpegBitmapEncoder();
        jpeg.Frames.Add(BitmapFrame.Create(BitmapSource.Create(40, 800, 96, 96, PixelFormats.Bgr24,
            null, new byte[40 * 800 * 3], 40 * 3)));
        using (var stream = File.Create(portrait)) jpeg.Save(stream);
        Check(Shell.ReadCustom(portrait) is { PixelWidth: 256, PixelHeight: 256 }, "portrait decode bound");
        Edit(editor => { Click(editor.Reset); Click(editor.Save); });
        Check(store.Load().Items.SequenceEqual(shelf.Items) && dock.Items[1] == item, "restore default icon");
        Check(!Directory.EnumerateFileSystemEntries(folder).Any(), "changed folder contents");
    }
}
