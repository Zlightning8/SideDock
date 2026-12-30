using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using SideDock.Controls;
using Forms = System.Windows.Forms;

namespace SideDock.Tests;

internal static partial class Program
{
    static void TestLanguages()
    {
        var store = new Library(Path.Combine(Temp, "languages"));
        Check(store.Load().Language == "en-US", "first launch uses English");
        Check(File.ReadAllText(store.FileName).Contains("en-US"), "persist English in a new settings file");
        File.WriteAllText(store.FileName, """{"Items":[]}""");
        Check(store.Load().Language == "en-US", "legacy settings without language");
        File.WriteAllText(store.FileName, """{"Items":[],"Language":null}""");
        Check(store.Load().Language == "en-US", "null language fallback");
        var entry = new Entry(Path.Combine(Environment.SystemDirectory, "notepad.exe"), "我的记事本");
        var shelf = new Shelf(null, [entry]) { Appearance = new(36, 10) { ManualSize = true, PanelLength = 601, PanelDepth = 81 } };
        store.Save(shelf with { Language = "unknown" });
        Check(store.Load().Language == "en-US", "unsupported language fallback");
        store.Save(shelf);
        var original = File.ReadAllText(store.FileName);
        var startup = new StartupShortcut(Path.Combine(Temp, "lang-startup"), Environment.ProcessPath!);
        using var menu = new Forms.ContextMenuStrip();
        using (var host = new DesktopHost(store, shelf, startup)) {
            host.OpenSettings();
            var editor = host.Settings!;
            var window = Application.Current.Windows.OfType<EdgeWindow>().Single();
            Pump(400);
            Check(editor.LanguageChoice.Items.Cast<KeyValuePair<string, string>>().SequenceEqual([
                new("en-US", "English"), new("zh-CN", "简体中文"), new("zh-TW", "繁體中文"), new("ja-JP", "日本語")
            ]), "language button order and labels");
            Check((string)editor.LanguageChoice.SelectedValue == "en-US" && editor.Title == "SideDock settings",
                "default language");
            foreach (var (code, title, save) in new[] {
                ("en-US", "SideDock settings", "Save"), ("ja-JP", "SideDock の設定", "保存"),
                ("zh-TW", "快捷列設定", "儲存"), ("zh-CN", "快捷栏设置", "保存")
            }) {
                editor.LanguageChoice.SelectedValue = code;
                Pump(130);
                Check(editor.Title == title && (string)editor.Save.Content == save, $"translation {code}: {editor.Title}");
                double Top(FrameworkElement element) => element.TranslatePoint(new Point(), editor).Y;
                Check(Top(editor.LanguageChoice) + editor.LanguageChoice.ActualHeight <= Top(editor.LaunchOnLogin)
                    && Top(editor.LaunchOnLogin) + editor.LaunchOnLogin.ActualHeight <= Top(editor.EdgeTop),
                    "startup switch between language and position " + code);
                Check(editor.PanelHint.Text == UiText.Tr("ManualHint") && editor.Current == shelf.Appearance,
                    "manual settings changed while switching language");
                Check(window.Folders.Panel?.Heading.Text == UiText.Tr("FolderPreview"), "folder preview language " + code);
                Check(window.Title == UiText.Tr("App") && window.Dock.Items[0].Name == entry.Title, "preserve name");
                host.Build(menu, new(0,entry));
                Check(menu.Items.OfType<Forms.ToolStripMenuItem>().Any(i => i.Text == UiText.Tr("SettingsMenu")),
                    "menu language " + code);
                foreach (var (key, text) in UiText.Catalog) {
                    var translated = text.For(code);
                    Check(!string.IsNullOrWhiteSpace(translated) && translated == (string)editor.FindResource("Ui." + key),
                        "resource " + key + "/" + code);
                    Check(System.Text.CompositeFormat.Parse(translated).MinimumArgumentCount ==
                        System.Text.CompositeFormat.Parse(text.Simplified).MinimumArgumentCount, "format " + key);
                }
                var bitmap = new RenderTargetBitmap((int)editor.ActualWidth, (int)editor.ActualHeight, 96, 96, PixelFormats.Pbgra32);
                bitmap.Render(editor);
                var png = new PngBitmapEncoder();
                png.Frames.Add(BitmapFrame.Create(bitmap));
                using var output = File.Create($"artifacts/language-{code}.png");
                png.Save(output);
            }
            editor.LanguageChoice.SelectedValue = "ja-JP";
            editor.Cancel.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Check(UiText.CurrentLanguage == "en-US" && File.ReadAllText(store.FileName) == original, "cancel language");
            host.OpenSettings();
            editor = host.Settings!;
            editor.LanguageChoice.SelectedValue = "zh-CN";
            editor.Save.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Check(store.Load().Language == "zh-CN" && store.Load().Items.Single() == entry, "save language");
        }
        using (var host = new DesktopHost(store, store.Load(), startup)) {
            host.OpenSettings();
            var editor = host.Settings!;
            Pump(140);
            Check(editor.Title == "快捷栏设置" && (string)editor.LanguageChoice.SelectedValue == "zh-CN", "restart language");
            editor.Defaults.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Check(UiText.CurrentLanguage == "zh-CN", "appearance defaults changed language");
            editor.ManualSize.IsChecked = true;
            editor.PanelWidth.Text = "";
            editor.LanguageChoice.SelectedValue = "ja-JP";
            Check(!editor.Save.IsEnabled && editor.PanelHint.Text == UiText.Tr("InvalidSize"), "translate validation message");
            editor.Close();
            Check(UiText.CurrentLanguage == "zh-CN", "restore saved language");
        }
        UiText.ApplyLanguage(UiText.DefaultLanguage);
    }
}
