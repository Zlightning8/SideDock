using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Media.Imaging;
using Forms = System.Windows.Forms;

namespace SideDock;

internal static class Program
{
    [STAThread]
    static void Main(string[] args)
    {
        using var signal = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\SideDock.1.Show", out bool first);
        using var settingsSignal = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\SideDock.1.Settings");
        bool edit = args.Contains("--settings");
        if (!first) { (edit ? settingsSignal : signal).Set(); return; }
        var app = new Application { ShutdownMode = ShutdownMode.OnMainWindowClose };
        try {
            var library = new Library(Library.Home);
            var shelf = library.Load();
            using var host = new DesktopHost(library, shelf);
            var waiter = ThreadPool.RegisterWaitForSingleObject(signal, (_,_) =>
                app.Dispatcher.BeginInvoke(() => host.Show()), null, Timeout.Infinite, false);
            var settingsWaiter = ThreadPool.RegisterWaitForSingleObject(settingsSignal, (_,_) =>
                app.Dispatcher.BeginInvoke(() => host.OpenSettings()), null, Timeout.Infinite, false);
            if (edit) app.Dispatcher.BeginInvoke(() => host.OpenSettings());
            app.Run();
            waiter.Unregister(null);
            settingsWaiter.Unregister(null);
        } catch (Exception ex) {
            MessageBox.Show($"{ex.Message}\n\n配置位置\n{Path.Combine(Library.Home, "shortcuts.json")}\n" +
                "如果配置损坏，可在退出后用同目录下的 .bak 副本恢复。", "侧边快捷栏", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}

internal sealed class DesktopHost : IDisposable
{
    readonly Library library;
    readonly StartupShortcut startup;
    Shelf shelf;
    readonly EdgeWindow window;
    readonly Icons icons;
    readonly Forms.NotifyIcon tray;
    readonly Forms.ContextMenuStrip trayMenu = NewMenu();
    readonly Icon trayIcon;
    Forms.ContextMenuStrip? context;
    internal SettingsWindow? Settings { get; private set; }
    bool modal;
    public DesktopHost(Library library, Shelf shelf, StartupShortcut? startup = null)
    {
        this.library = library;
        this.startup = startup ?? StartupShortcut.CurrentUser();
        this.shelf = shelf;
        window = new(shelf);
        window.OpenItem = item => Try(() => Shell.Open(item));
        var dock = window.Dock;
        icons = new(window.Dispatcher, dock.InvalidateVisual);
        icons.Start();
        dock.IconProvider = icons.Get;
        dock.Skin = ReadSkin();
        dock.LaunchRequested += (_,e) => window.OpenItem(e.Item!);
        dock.ContextRequested += (_,e) => MenuAtCursor(e);
        dock.FilesDropped += (_,e) => Try(() => Add(e.Paths.ToArray(), e.Index));
        dock.MoveRequested += (_,e) => Try(() => {
            Apply(this.shelf.Move(e.Source, e.Destination));
            if (e.Destination == null) window.Removal.Commit();
        });
        dock.AddRequested += (_,_) => Try(ChooseFiles);
        trayIcon = Icon.ExtractAssociatedIcon(Environment.ProcessPath!) ?? SystemIcons.Application;
        tray = new Forms.NotifyIcon { Icon = trayIcon, ContextMenuStrip = trayMenu, Text = "侧边快捷栏", Visible = true };
        tray.MouseClick += (_,e) => { if (e.Button == Forms.MouseButtons.Left) Show(); };
        trayMenu.Opening += (_,e) => {
            Build(trayMenu, null);
            e.Cancel = false;
            window.Busy = true;
        };
        trayMenu.Closed += (_,_) => window.Busy = modal;
        Build(trayMenu, null);
        window.Start();
    }

    internal static BitmapImage? ReadSkin()
    {
        if (!File.Exists(Rocket.Skin)) return null;
        try {
            var skin = new BitmapImage();
            skin.BeginInit();
            skin.UriSource = new Uri(Rocket.Skin);
            skin.CacheOption = BitmapCacheOption.OnLoad;
            skin.Rotation = Rotation.Rotate270;
            skin.EndInit();
            skin.Freeze();
            return skin;
        } catch { return null; }
    }

    internal void Show() => window.Reveal(3200);
    internal void OpenSettings()
    {
        if (Settings != null) { Settings.Activate(); return; }
        if (modal) return;
        Try(() => {
            var editor = new SettingsWindow(window.Screen, shelf.Appearance, startup, window.Preview, value => {
                if (shelf.Appearance == value) return;
                var updated = shelf with { Appearance = value };
                library.Save(updated);
                shelf = updated;
            });
            Settings = editor;
            var dock = window.Dock;
            dock.PreviewHover = true;
            if (shelf.Items.Count == 0) {
                dock.Items = new[] { "notepad.exe", "Taskmgr.exe", "control.exe" }
                    .Select(name => new Entry(Path.Combine(Environment.SystemDirectory, name))).ToArray();
                window.Position();
            }
            editor.Closed += (_,_) => {
                Settings = null;
                if (window.Dispatcher.HasShutdownStarted || !window.IsVisible) return;
                dock.PreviewHover = false;
                dock.Items = shelf.Items;
                dock.Appearance = shelf.Appearance;
                icons.Trim(shelf.Items);
                window.Position();
                window.Reveal(900);
            };
            window.Reveal();
            editor.Show();
        });
    }
    void Try(Action action)
    {
        if (Settings != null) { Settings.Activate(); return; }
        if (modal) return;
        modal = window.Busy = true;
        try { action(); }
        catch (Exception ex) {
            MessageBox.Show(ex.Message, "侧边快捷栏", MessageBoxButton.OK, MessageBoxImage.Warning);
        } finally { modal = window.Busy = false; }
    }
    void Apply(Shelf next)
    {
        library.Save(next);
        bool moved = next.MonitorId != shelf.MonitorId;
        shelf = next;
        icons.Trim(shelf.Items);
        window.Dock.Items = shelf.Items;
        if (moved) window.RefreshScreen(shelf.MonitorId);
        else window.Position();
        window.Reveal(moved ? 2500 : 750);
    }
    void Add(string[] paths, int index)
    {
        var next = shelf.Insert(paths.Where(Path.IsPathFullyQualified).Select(p =>
            new Entry(p, Path.HasExtension(p) && Directory.Exists(p) ? FolderCatalog.NameOf(p) : null)), index);
        if (next.Items.Count > shelf.Items.Count) Apply(next);
        else Notice("快捷栏中已存在这些项目。");
    }
    void Notice(string message) => tray.ShowBalloonTip(2200, "侧边快捷栏", message, Forms.ToolTipIcon.Info);
    void ChooseFiles()
    {
        var dialog = new Microsoft.Win32.OpenFileDialog {
            Title = "添加快捷方式或文件", Multiselect = true, DereferenceLinks = false,
            Filter = "应用与快捷方式|*.exe;*.lnk;*.url;*.appref-ms|所有文件|*.*"
        };
        if (dialog.ShowDialog() == true) Add(dialog.FileNames, shelf.Items.Count);
    }
    void ChooseFolder()
    {
        var dialog = new Microsoft.Win32.OpenFolderDialog { Title = "添加文件夹到快捷栏", Multiselect = true };
        if (dialog.ShowDialog() == true) Add(dialog.FolderNames, shelf.Items.Count);
    }
    void Import()
    {
        var entries = Rocket.Read(Rocket.Ini);
        var next = shelf.Insert(entries, shelf.Items.Count);
        int count = next.Items.Count - shelf.Items.Count;
        if (count == 0) { Notice("没有可新增的项目。"); return; }
        if (MessageBox.Show($"从本机 RocketDock 添加 {count} 个项目？\n\n会保留启动参数和暂时失效的路径，跳过重复项。原配置不会更改。",
            "导入快捷方式", MessageBoxButton.OKCancel, MessageBoxImage.Question) == MessageBoxResult.OK) Apply(next);
    }

    static Forms.ContextMenuStrip NewMenu() => new() {
        Font = new Font("Microsoft YaHei UI", 10), ShowImageMargin = false, ShowCheckMargin = true
    };
    void MenuAtCursor(DockItemEventArgs item)
    {
        context?.Dispose();
        context = NewMenu();
        Build(context, item);
        window.Busy = true;
        context.Closed += (_,_) => window.Busy = modal;
        context.Show(Forms.Cursor.Position);
    }
    internal void Build(Forms.ContextMenuStrip menu, DockItemEventArgs? selection)
    {
        var items = menu.Items;
        while (items.Count > 0) items[0].Dispose();
        Forms.ToolStripMenuItem Button(string title, Action action) => new(title, null, (_,_) => Try(action));
        if (selection?.Item is Entry item) {
            items.Add(Button("打开", () => Shell.Open(item)));
            items.Add(Button("打开所在文件夹", () => Shell.Reveal(item.Path)));
            items.Add(Button("属性…", () => new DetailsWindow(item, icons.Get(item), window.Screen).ShowDialog()));
            items.Add(Button("从快捷栏移除", () => {
                int index = shelf.Items.IndexOf(item);
                if (index >= 0) Apply(shelf.Move(index, null));
            }));
            items.Add(new Forms.ToolStripSeparator());
        } else items.Add(Button("显示快捷栏", Show));
        items.Add(Button("添加快捷方式…", ChooseFiles));
        items.Add(Button("添加文件夹…", ChooseFolder));
        items.Add(new Forms.ToolStripMenuItem("快捷栏设置…", null, (_,_) => OpenSettings()));
        var screens = new Forms.ToolStripMenuItem("固定屏幕");
        var primary = Button("跟随主屏幕", () => Apply(shelf with { MonitorId = null }));
        primary.Checked = shelf.MonitorId == null;
        screens.DropDownItems.Add(primary);
        screens.DropDownItems.Add(new Forms.ToolStripSeparator());
        var all = Desktop.Screens();
        foreach (var screen in all) {
            var choice = Button(screen.Label, () => Apply(shelf with { MonitorId = screen.Id }));
            choice.Checked = screen.Id.Equals(shelf.MonitorId, StringComparison.OrdinalIgnoreCase);
            screens.DropDownItems.Add(choice);
        }
        if (shelf.MonitorId != null && !all.Any(s => s.Id.Equals(shelf.MonitorId, StringComparison.OrdinalIgnoreCase)))
            screens.DropDownItems.Add(new Forms.ToolStripMenuItem("已选屏幕离线，暂用主屏") { Enabled = false });
        items.Add(screens);
        if (File.Exists(Rocket.Ini)) items.Add(Button("从 RocketDock 导入…", Import));
        items.Add(Button("打开配置文件夹", () => Shell.Reveal(library.FileName)));
        items.Add(new Forms.ToolStripSeparator());
        items.Add(Button("退出快捷栏", () => Application.Current.Shutdown()));
    }

    public void Dispose()
    {
        if (!window.Dispatcher.HasShutdownStarted && window.IsLoaded) window.Close();
        tray.Visible = false;
        tray.Dispose();
        trayIcon.Dispose();
        trayMenu.Dispose();
        context?.Dispose();
        icons.Dispose();
    }
}
