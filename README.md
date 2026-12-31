# SideDock

[简体中文](README.zh-CN.md) · **English**

SideDock is an auto-hiding launcher for Windows. Move the pointer to a screen edge to launch apps, open files, or browse folders. You can dock it on any edge of any connected display and drag items to rearrange them.

![SideDock at the bottom of the screen with the Paint icon enlarged on hover](docs/screenshots/en/dock.png)

## Download and launch

Choose a Windows x64 package for v1.9.7 below. See [GitHub Releases](https://github.com/Zlightning8/SideDock/releases/latest) for the latest version and release notes.

| Package | When to choose it |
| --- | --- |
| [Self-contained](https://github.com/Zlightning8/SideDock/releases/download/v1.9.7/SideDock-v1.9.7-win-x64.zip) | Recommended. Includes the runtime. |
| [Framework-dependent](https://github.com/Zlightning8/SideDock/releases/download/v1.9.7/SideDock-v1.9.7-win-x64-framework-dependent.zip) | Smaller download for systems with the .NET 9 Desktop Runtime (x64) installed. |

[SHA-256 checksums](https://github.com/Zlightning8/SideDock/releases/download/v1.9.7/SHA256SUMS.txt)

Extract the archive to a folder where you plan to keep the app, then double-click `SideDock.exe`. To upgrade, quit SideDock from the system tray and extract the new package into the same folder, keeping the included licenses. Your shortcuts and settings stay in your Windows user profile.

**On first launch**, the dock is empty and hidden. Move the pointer to the right edge of your primary display and wait about 150 ms for the add button. You can also click the tray icon or run the executable again to show the dock for about three seconds. SideDock leaves RocketDock unchanged. Starting with Windows is off by default.

SideDock defaults to English if no supported language is saved. Upgrading preserves your existing language choice. If your interface is in Simplified Chinese, right-click the tray icon, choose **快捷栏设置…**, select **English** under **界面语言 / Language**, and click **Save**.

## Screenshots

The dock and folder previews use sample shortcuts with custom icons. Click a screenshot for the full-size view.

<table>
  <tr>
    <td width="50%" align="center" valign="top">
      <strong>Dock settings</strong><br>
      <a href="docs/screenshots/en/settings.png"><img src="docs/screenshots/en/settings.png" alt="Bottom dock with a manual size of 860 × 100 pixels and 1.6× hover magnification"></a>
    </td>
    <td width="50%" align="center" valign="top">
      <strong>Browse a folder on hover</strong><br>
      <a href="docs/screenshots/en/folders.png"><img src="docs/screenshots/en/folders.png" alt="The Tools folder opens beside the right dock to show 12 items"></a><br>
      <strong>Custom folder icons</strong><br>
      <a href="docs/screenshots/en/icons.png"><img src="docs/screenshots/en/icons.png" alt="Choosing a violet icon for the Design folder"></a>
    </td>
  </tr>
</table>

## Using the dock

Right-click the tray icon or an empty area of the dock to open this menu. **Dock settings…** sits directly above **Exit SideDock**. Right-clicking an item adds commands for that shortcut at the top.

<p align="center">
  <a href="docs/screenshots/en/menu.png"><img src="docs/screenshots/en/menu.png" alt="SideDock context menu with Dock settings immediately above Exit SideDock"></a>
</p>

- **Language** — Right-click the tray icon or a dock item and choose **Dock settings…**. Select **English**, **简体中文**, **繁體中文**, or **日本語**. Click **Save** to keep the change. **Cancel**, Esc, or closing the window restores the previous language. Switching languages preserves shortcut names, paths, and appearance. Native Windows dialog buttons follow the system language.
- **Dock position** — In **Dock settings…**, choose **Top**, **Bottom**, **Left**, or **Right**. Preview the position immediately, then save or cancel. If the taskbar shares the edge, move the pointer to either the outer screen edge or the boundary between the taskbar and the work area.
- **Dock size** — **Automatic** shows the current width and height. The first time you select **Manual**, the fields start with those dimensions. Enter a width and height to preview, then click **Save**. Switching from a side edge to the top or bottom turns an 80 × 600 dock into a 600 × 80 dock. Moving between left and right or between top and bottom keeps the dimensions unchanged.
- **Display** — Right-click the tray icon and select **Choose display**. Follow the primary display or pick a monitor by number and physical resolution. The dock briefly appears on the selected screen. If RocketDock already occupies the same edge, use this menu to choose another display.
- **Add items** — Drag one or more apps, shortcuts, files, or folders from File Explorer to the dock edge. Wait for the dock to appear, then drop them inside. You can also click the empty dock or use the context menu. Run SideDock and File Explorer at the same privilege level so Windows allows drag and drop.
- **Folder names** — Folders and shortcuts to folders display a clickable name below the icon. Custom names take precedence. Long names are truncated. Labels preserve the width of a vertical dock and the height and wrapping of a horizontal dock. The icon and label enlarge together on hover, with magnification limited to keep the text visible.
- **Back up or migrate** — Right-click the tray icon or a dock item and select **Export shortcuts…** or **Import shortcuts…**.
- **Launch, reorder, or remove** — Click an item to open it. Drag it onto another item to reorder. When you drag outside the dock, the icon follows the pointer with a red minus sign. Release to remove the entry with a brief smoke animation. The original file stays on disk. Drag back inside to keep the item or press Esc to cancel the drag.
- **Change an icon** — Right-click a folder, app, or shortcut and select **Change icon…**. Pick one of seven folder colors or use **Choose image…** to select an ICO, PNG, JPG, or JPEG file. Click **Save** to apply it. To restore the original icon, click **Reset** and save. **Cancel** or Esc discards the change.
- **Custom icon storage** — The change applies only to the selected dock item. File Explorer and folder panels keep their original icons. Exported lists include built-in color choices. For custom images, SideDock stores the path, so keep the image in place. If the image is unavailable when reloaded, SideDock uses the system icon.
- **Inspect paths** — Right-click an item and choose **Properties…**. Click a path to locate the item in File Explorer or use **Copy path**. For a resolvable `.lnk` file, the dialog also shows its target. SideDock stores the original path. If you move or delete the source shortcut, add it again from its new location.
- **Layout and paging** — Side docks fill from top to bottom. Top and bottom docks fill from left to right. Extra columns or rows extend inward. Use the mouse wheel to change pages when the dock fills up.
- **Quit** — Right-click the tray icon and select **Exit SideDock**.

## Import and export shortcuts

**Export shortcuts…** saves a JSON file in dock order, including paths, names, launch arguments, working directories, and custom icon references. Launch arguments may contain sensitive information. Keep the file private. When moving to another PC, transfer or install the referenced apps, folders, shortcuts, and images separately.

**Import shortcuts…** accepts an exported JSON list, an older `shortcuts.json`, or `shortcuts.json.bak`. To migrate from RocketDock, select the **RocketDock settings** file type and open `Settings.ini`. Review the names, paths, and arguments in the preview. Only import files you trust.

<p align="center">
  <a href="docs/screenshots/en/import.png"><img src="docs/screenshots/en/import.png" width="524" alt="Import preview showing three new shortcuts and one duplicate, Notepad, that will be skipped"></a>
</p>

- **Append** is the default. It keeps your current list and adds new items at the end in file order. Entries with the same path, ignoring case, and identical launch arguments count as duplicates. The first entry wins. Existing items keep their local names and icons. A `.lnk` and its target `.exe` count as separate entries.
- **Replace** rebuilds the list in file order, keeping the first occurrence of each duplicate. Click **Confirm replacement** to apply it. Both modes preserve temporarily unavailable absolute paths and leave your language, display, appearance, and startup settings unchanged.
- Canceling, importing an empty list, or selecting invalid JSON leaves the dock intact. On import, SideDock backs up the previous configuration to `shortcuts.json.bak`. The next settings write updates that backup. To undo an import, import the backup in **Replace** mode before making another change.

## Browse folders on hover

Drag a folder or a Windows `.lnk` pointing to a folder onto the dock, or choose **Add folder…** from the tray or item menu. Hover over the folder for about 0.3 seconds to open a panel toward the center of the screen. Click the folder on the dock or **Open** in the panel to view it in File Explorer.

- Each level lists subfolders first, followed by apps and shortcuts, sorted by name within each group. Click a subfolder to enter it or use the upper-left arrow to go back. Launching a shortcut preserves its arguments.
- Drag an app or shortcut out of the panel and release it to hide it temporarily. Reopen the folder to see the item again. Its file stays in place.
- Each page holds up to 16 items. Use the wheel or the arrows at the bottom to change pages. Names appear below icons. Hover over a truncated name to see more in the footer, then pause for the full name and path. Move away or press Esc to close the panel. Hover expansion pauses during dragging and appearance previews.
- SideDock reads each level when you enter it and refreshes it when you reopen the folder. It does not save child entries in the dock configuration. The panel skips hidden and system items and ordinary documents. Supported file types are `.exe`, `.com`, `.lnk`, `.url`, `.appref-ms`, `.bat`, `.cmd`, `.msc`, and `.cpl`.

## Start with Windows

Open **Dock settings…**, enable **Start with Windows** directly below **Language**, and click **Save**. SideDock will start hidden the next time you sign in. Turn the switch off and save to disable it. **Cancel**, Esc, or closing the window discards the change.

SideDock uses `SideDock.lnk` in the current user's Startup folder. Press Win + R and enter `shell:startup` to inspect it. The switch reads this shortcut each time you open settings. Changing only this switch leaves the dock configuration file untouched. If you disabled SideDock in Windows Startup Apps, enable it there as well.

## Preview and adjust appearance

Right-click the tray icon or a dock item and select **Dock settings…**, or run `SideDock.exe --settings`. The main dock and folder panels share icon size, spacing, hover magnification, background, and transparency. Folder panels reserve room for labels and magnification. Both previews update as you move the sliders.

The folder preview uses the first eight dock entries and leaves real folders unchanged. An empty dock temporarily shows three system icons. While previewing, you cannot launch or drag items.

| Setting | Options or range | Default |
| --- | --- | --- |
| Language | English, 简体中文, 繁體中文, 日本語 | English |
| Start with Windows | On, off | Off |
| Dock position | Top, bottom, left, right | Right |
| Dock size | Automatic or manual width and height in logical pixels | Automatic |
| Icon size | 24–96 logical pixels | 50 |
| Icon spacing | 0–48 logical pixels | 20 |
| Hover magnification | 1.00–2.00× | 1.60× |
| Background transparency | 0–100% | 46% |

Manual dimensions apply only to the main dock. Adding or removing items, paging, and hovering leave its size fixed. Folder panels still size to their contents. If the requested dimensions are too small for the icons or too large for the display, settings show the actual size and retain your input. **Automatic** remembers your last manual dimensions. **Reset appearance** clears them and restores automatic sizing.

Icons and folder labels enlarge together on hover. Nearby icons move aside and return when the pointer leaves. Items near either end shift inward to stay visible. Transparency affects only the background. **Save** writes appearance settings to JSON. **Reset appearance** previews the defaults and preserves language and startup preferences. **Cancel**, Esc, or closing the window discards unsaved changes.

## Local configuration

Select **Open settings folder** from the tray menu to find `%LOCALAPPDATA%\SideDock\shortcuts.json`. When saving, SideDock writes a temporary file, replaces the original, and keeps the previous version as `shortcuts.json.bak`. Exit SideDock before editing or restoring the file manually. Keep it private because it may contain launch arguments.

```json
{
  "MonitorId": null,
  "Items": [
    { "Path": "C:\\Windows\\System32\\notepad.exe", "Title": "Notepad" }
  ]
}
```

With `MonitorId` set to `null`, the dock follows the primary display. Selecting a monitor stores its Windows device interface path, which distinguishes displays with identical resolutions. If the monitor disconnects, SideDock temporarily uses the primary display and switches back when the original returns. If a port or driver change alters the device ID, select the monitor again.

SideDock draws the translucent background and smoke animation itself. It no longer looks for RocketDock skins or animation files. You can still import shortcuts from a `Settings.ini` file you select. The background stays fixed on hover. Default icons grow from 50 to 80 WPF logical pixels over 200 ms. The dock slides in and out over 250 ms.

## Embed the WPF control

In a .NET 9 WPF project, reference [SideDock.Controls.csproj](controls/SideDock.Controls.csproj) or the built `dist/controls/SideDock.Controls.dll`. After building, run `dist/sample/Embed.exe` to try the [sample](sample/Program.cs). It handles events in memory and displays the item name when clicked.

```csharp
using System.Collections.ObjectModel;
using SideDock.Controls;

var items = new ObservableCollection<Entry> { new(@"C:\Windows\notepad.exe", "Notepad") };
var dock = new QuickDock { Items = items };
dock.LaunchRequested += (_, e) => System.Windows.MessageBox.Show(e.Item!.Path);
dock.FilesDropped += (_, e) => {
    int i = e.Index;
    foreach (var path in e.Paths) items.Insert(i++, new Entry(path));
};
dock.MoveRequested += (_, e) => {
    if (e.Destination is int i) items.Move(e.Source, i);
    else items.RemoveAt(e.Source);
};
Content = dock;
```

By default, the control draws against the right edge of its host. Place it in a stretchable `Grid` and allow about 525 logical pixels of width for hover labels and the empty dock. The host manages windows, configuration, and app launches.

| API | Purpose |
| --- | --- |
| Items | Bind an `IReadOnlyList<Entry>`. An `ObservableCollection` updates automatically. Call `Refresh()` after changing a plain list in place. |
| Appearance / PreviewHover | Bind a `DockAppearance` to configure the edge, dimensions, spacing, magnification, and transparency. Preview mode shows magnification and disables launching and dragging. |
| IconProvider | Supply a cached `ImageSource`. The fallback is the first character of the name. Call `InvalidateVisual()` after asynchronous loading. |
| CaptionProvider | Return a persistent label below an icon, or `null` to keep the original spacing. Call `Refresh()` when a label changes. |
| Skin | Supply an optional vertical `BitmapSource` background. |
| LaunchRequested / ContextRequested | Handle clicks and context menus. Right-clicking empty space gives an `Index` of `-1`. |
| AddRequested / FilesDropped | Handle a click on the empty dock or receive dropped paths and a suggested insertion index. |
| MoveRequested | Receive the original and final indices. A `null` destination requests removal. |
| DragOutside / OutsideDragEnded | Use the dragged entry and control-relative coordinates to draw a floating icon. Stop when the item returns, drops, or the drag is canceled. |
| ItemAt / ItemCenter / SuppressHint | Find an item by local coordinates, get its center, or hide the built-in label while showing a panel. |
| PanelBounds / ContainsPointer / IsInteracting / ResetInteraction | Inspect bounds and pointer state, manage auto-hide, or cancel an interaction. |

## Build and test

- [controls](controls) contains the WPF control, drawing and layout code, input handling, and entry model.
- [src](src) contains the desktop windows, display selection, tray menus, properties, shell icons, startup integration, JSON storage, and legacy import.
- [tests](tests) uses temporary settings to check layout, paging, drag and drop, reordering, removal, shortcut launching, display positioning, visibility, and menus. Tests briefly show windows and save previews under `artifacts`.
- [tools/Icon.ps1](tools/Icon.ps1) regenerates the app icon.

Install the .NET 9 SDK on Windows x64. Clone the repository, open PowerShell in the repository root, and run the [build script](build.ps1).

```powershell
./build.ps1
```

The script builds the solution, runs the tests, and publishes `dist/SideDock.exe`. The default single-file build requires the .NET 9 Desktop Runtime. Run `./build.ps1 -SelfContained` to bundle the runtime, or `dotnet run --project tests` to run only the tests.

The self-contained build leaves assemblies uncompressed so Windows can map them from disk and use less private memory. This increases the executable size. You can still distribute it in a ZIP archive.

To measure memory locally, add at least one shortcut, run `dotnet run --project tests -c Release -- --memory`, and keep the pointer away from the dock. The test reads the current shelf, writes test data to a temporary directory, and exercises hover, settings previews, and a test folder. It reports private working set, cumulative managed allocations, and WPF rendering callback intervals. To compare packaging options, publish the test project with the respective flags and run `SideDock.Tests.exe --memory`.

With at least two visible items, switch to `--sweep` to simulate 60 seconds of pointer sweeps followed by three 10-second runs. Compare `privateWS` and `heap` on each `idle` line. The `allocated` counter includes allocations already collected. After two seconds fully hidden, the dock checks allocation and heap thresholds before asking the runtime to release unused memory. Reopening cancels the pending check.

Use `--cycles` to show the dock, hover over icons, and hide it 24 times. Every six rounds the probe waits three seconds and records private commit (`commit`), private working set (`privateWS`), and committed GC heap memory (`gcCommit`). It reports CPU time and WPF rendering callback intervals at the end. Run versions sequentially with the same icons, display, scaling, and packaging.

## License

SideDock and the [QuickDock WPF control](controls) are available under the [MIT License](LICENSE). You can use, modify and distribute them in personal or commercial projects. Keep the copyright and license notice with copies or substantial portions of the software.

## Acknowledgements

Thanks to RocketDock for inspiring SideDock’s desktop launcher interactions. SideDock is an independent project and is not affiliated with RocketDock or its developers. All third-party product names, trademarks and icons belong to their respective owners.

## Third-party notices

See [Third-party notices](THIRD-PARTY-NOTICES.md) for .NET components, RocketDock compatibility and icon usage. The Windows ZIP packages include the applicable license files in `licenses/`.
