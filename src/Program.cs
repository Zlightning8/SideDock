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
            MessageBox.Show($"{ex.Message}\n\n{Tr("ConfigPath")}\n{Path.Combine(Library.Home, "shortcuts.json")}\n" +
                Tr("BackupTip"), Tr("App"), MessageBoxButton.OK, MessageBoxImage.Error);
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
    readonly Forms.Timer menuWatch = new() { Interval = 15 };
    bool mouseWasDown;
    internal SettingsWindow? Settings { get; private set; }
    bool modal;
    public DesktopHost(Library library, Shelf shelf, StartupShortcut? startup = null)
    {
        this.library = library;
        this.startup = startup ?? StartupShortcut.CurrentUser();
        this.shelf = shelf;
        ApplyLanguage(shelf.Language);
        window = new(shelf);
        window.OpenItem = item => Try(() => Shell.Open(item));
        var dock = window.Dock;
        icons = new(window.Dispatcher, dock.InvalidateVisual);
        icons.Start();
        dock.IconProvider = icons.Get;
        dock.Skin = ReadSkin();
        dock.LaunchRequested += (_,e) => window.OpenItem(e.Item!);
        dock.ContextRequested += (_,e) => ShowDockMenu(e, Forms.Cursor.Position);
        window.Deactivated += (_,_) => {
            if (context is { Visible: true }) context.Close(Forms.ToolStripDropDownCloseReason.AppFocusChange);
        };
        // A click on another non-activating surface need not change foreground windows.
        menuWatch.Tick += (_,_) => CheckMenuPress(Forms.Cursor.Position, Desktop.MouseButtonDown);
        dock.FilesDropped += (_,e) => Try(() => Add(e.Paths.ToArray(), e.Index));
        dock.MoveRequested += (_,e) => Try(() => {
            Apply(this.shelf.Move(e.Source, e.Destination));
            if (e.Destination == null) window.Removal.Commit();
        });
        dock.AddRequested += (_,_) => Try(ChooseFiles);
        trayIcon = Icon.ExtractAssociatedIcon(Environment.ProcessPath!) ?? SystemIcons.Application;
        tray = new Forms.NotifyIcon { Icon = trayIcon, ContextMenuStrip = trayMenu, Text = Tr("App"), Visible = true };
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
    void PreviewLanguage(string code)
    {
        if (code == CurrentLanguage) return;
        ApplyLanguage(code);
        tray.Text = window.Title = Tr("App");
        window.Dock.InvalidateVisual();
    }

    internal void OpenSettings()
    {
        if (Settings != null) { Settings.Activate(); return; }
        if (modal) return;
        Try(() => {
            var editor = new SettingsWindow(window.Screen, window.Dock, startup, window.Preview, PreviewLanguage, value => {
                if (shelf.Appearance == value && shelf.Language == CurrentLanguage) return;
                var updated = shelf with { Appearance = value, Language = CurrentLanguage };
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
                PreviewLanguage(shelf.Language);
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
            MessageBox.Show(ex.Message, Tr("App"), MessageBoxButton.OK, MessageBoxImage.Warning);
        } finally { modal = window.Busy = false; }
    }
    void Apply(Shelf next)
    {
        library.Save(next);
        bool moved = next.MonitorId != shelf.MonitorId;
        shelf = next;
        icons.Trim(shelf.Items);
        window.SetItems(shelf.Items);
        if (moved) window.RefreshScreen(shelf.MonitorId);
        else window.Position();
        window.Reveal(moved ? 2500 : 750);
    }
    void Add(string[] paths, int index)
    {
        var next = shelf.Insert(paths.Where(Path.IsPathFullyQualified).Select(p =>
            new Entry(p, Path.HasExtension(p) && Directory.Exists(p) ? FolderCatalog.NameOf(p) : null)), index);
        if (next.Items.Count > shelf.Items.Count) Apply(next);
        else Notice(Tr("Duplicates"));
    }
    void Notice(string message) => tray.ShowBalloonTip(2200, Tr("App"), message, Forms.ToolTipIcon.Info);
    void ChooseFiles()
    {
        var dialog = new Microsoft.Win32.OpenFileDialog {
            Title = Tr("AddFile"), Multiselect = true, DereferenceLinks = false,
            Filter = $"{Tr("FileTypes")}|*.exe;*.lnk;*.url;*.appref-ms|{Tr("AllFiles")}|*.*"
        };
        if (dialog.ShowDialog() == true) Add(dialog.FileNames, shelf.Items.Count);
    }
    void ChooseFolder()
    {
        var dialog = new Microsoft.Win32.OpenFolderDialog { Title = Tr("AddFolder"), Multiselect = true };
        if (dialog.ShowDialog() == true) Add(dialog.FolderNames, shelf.Items.Count);
    }
    void ChangeIcon(Entry item)
    {
        var dialog = new IconWindow(window.Screen, item, icons.Get(item));
        if (dialog.ShowDialog() != true) return;
        int index = shelf.Items.IndexOf(item);
        if (index < 0) return;
        var updated = item with { IconPath = dialog.IconPath };
        if (updated != item) {
            var items = shelf.Items.ToList();
            items[index] = updated;
            Apply(shelf with { Items = items });
        }
        // Re-selecting a file after editing it should also refresh the cached image.
        if (dialog.Preview.Source is { } image) icons.Set(updated, image);
    }
    void ExportList()
    {
        var dialog = new Microsoft.Win32.SaveFileDialog {
            Title = Tr("Export"), Filter = Tr("ListType") + " (*.json)|*.json",
            FileName = $"SideDock-{Tr("Shortcuts")}-{DateTime.Now:yyyyMMdd-HHmmss}.json",
            DefaultExt = ".json", OverwritePrompt = true
        };
        if (dialog.ShowDialog() != true) return;
        library.ExportList(dialog.FileName, shelf);
        Notice(Tr("ExportDone", shelf.Items.Count));
    }
    void ChooseList()
    {
        var dialog = new Microsoft.Win32.OpenFileDialog {
            Title = Tr("Import"),
            Filter = $"{Tr("BackupType")} (*.json;*.bak)|*.json;*.bak|{Tr("RocketType")} (*.ini)|*.ini"
        };
        if (dialog.ShowDialog() == true) ImportList(dialog.FileName);
    }
    internal void ImportList(string path)
    {
        var entries = Library.ReadList(path);
        if (entries.Count == 0) { Notice(Tr("EmptyList")); return; }
        var replacement = (shelf with { Items = [] }).Insert(entries, 0);
        if (replacement.Items.SequenceEqual(shelf.Items)) { Notice(Tr("SameList")); return; }
        var merged = shelf.Insert(replacement.Items, shelf.Items.Count);
        int current = shelf.Items.Count;
        var dialog = new ImportWindow(window.Screen, path, replacement.Items, current, merged.Items.Skip(current));
        if (dialog.ShowDialog() != true) return;
        Apply(dialog.Replace.IsChecked == true ? replacement : merged);
    }

    static Forms.ContextMenuStrip NewMenu() => new() {
        Font = new Font("Microsoft YaHei UI", 10), ShowImageMargin = false, ShowCheckMargin = true
    };
    internal Forms.ContextMenuStrip ShowDockMenu(DockItemEventArgs item, System.Drawing.Point location)
    {
        context?.Close();
        context?.Dispose();
        context = NewMenu();
        Build(context, item);
        window.Busy = true;
        context.Closed += (_,_) => {
            menuWatch.Stop();
            window.Busy = modal;
        };
        // The edge window normally shows without activation. Give this explicit menu
        // request a foreground owner so clicking back into the previous app dismisses it.
        window.Activate();
        context.Show(location);
        mouseWasDown = Desktop.MouseButtonDown;
        if (context.Visible) menuWatch.Start();
        return context;
    }

    internal void CheckMenuPress(System.Drawing.Point point, bool down)
    {
        bool pressed = down && !mouseWasDown;
        mouseWasDown = down;
        if (!pressed || context is not { Visible: true }) return;

        // Each visible submenu is a separate window with its own screen coordinates.
        bool ContainsPress(Forms.ToolStripDropDown menu) => menu.Bounds.Contains(point) ||
            menu.Items.OfType<Forms.ToolStripDropDownItem>().Any(item =>
                item.HasDropDownItems && item.DropDown.Visible && ContainsPress(item.DropDown));

        if (!ContainsPress(context)) context.Close(Forms.ToolStripDropDownCloseReason.AppClicked);
    }

    internal void Build(Forms.ContextMenuStrip menu, DockItemEventArgs? selection)
    {
        var items = menu.Items;
        while (items.Count > 0) items[0].Dispose();
        Forms.ToolStripMenuItem Button(string title, Action action) => new(title, null, (_,_) => Try(action));
        if (selection?.Item is Entry item) {
            items.Add(Button(Tr("Open"), () => Shell.Open(item)));
            items.Add(Button(Tr("OpenLocation"), () => Shell.Reveal(item.Path)));
            items.Add(Button(Tr("ChangeIconMenu"), () => ChangeIcon(item)));
            items.Add(Button(Tr("PropertiesMenu"), () => new DetailsWindow(item, icons.Get(item), window.Screen).ShowDialog()));
            items.Add(Button(Tr("Remove"), () => {
                int index = shelf.Items.IndexOf(item);
                if (index >= 0) Apply(shelf.Move(index, null));
            }));
            items.Add(new Forms.ToolStripSeparator());
        } else items.Add(Button(Tr("Show"), Show));
        items.Add(Button(Tr("AddShortcutMenu"), ChooseFiles));
        items.Add(Button(Tr("AddFolderMenu"), ChooseFolder));
        items.Add(new Forms.ToolStripMenuItem(Tr("SettingsMenu"), null, (_,_) => OpenSettings()));
        var screens = new Forms.ToolStripMenuItem(Tr("Pin"));
        var primary = Button(Tr("FollowPrimary"), () => Apply(shelf with { MonitorId = null }));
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
            screens.DropDownItems.Add(new Forms.ToolStripMenuItem(Tr("Offline")) { Enabled = false });
        items.Add(screens);
        items.Add(new Forms.ToolStripSeparator());
        items.Add(Button(Tr("ImportMenu"), ChooseList));
        items.Add(Button(Tr("ExportMenu"), ExportList));
        items.Add(Button(Tr("ConfigFolder"), () => Shell.Reveal(library.FileName)));
        items.Add(new Forms.ToolStripSeparator());
        items.Add(Button(Tr("Exit"), () => Application.Current.Shutdown()));
    }

    public void Dispose()
    {
        menuWatch.Stop();
        if (!window.Dispatcher.HasShutdownStarted && window.IsLoaded) window.Close();
        tray.Visible = false;
        tray.Dispose();
        trayIcon.Dispose();
        trayMenu.Dispose();
        context?.Dispose();
        menuWatch.Dispose();
        icons.Dispose();
    }
}
