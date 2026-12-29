# 侧边快捷栏 SideDock

双击 [dist/SideDock.exe](dist/SideDock.exe) 运行。首次启动时快捷栏为空，保持隐藏。把鼠标移到主屏最右边，停留约 150 毫秒就会看到添加入口。也可以单击托盘图标或再次运行程序，显示约 3 秒。程序不会修改 RocketDock，开机启动默认关闭。

## 使用

- **选择显示器**　右键托盘图标 → 固定屏幕。可跟随系统主屏，也可按编号和物理分辨率选定某一块。选择后快捷栏会在对应屏幕上短暂显示。若旧 RocketDock 占用同一边缘，可以先通过托盘选择另一块屏幕。
- **添加**　从资源管理器拖住应用、快捷方式、文件或文件夹，碰到选定屏幕右缘，等快捷栏展开后拖到栏内再松开。支持一次拖入多个项目。也可以点击空栏或从右键菜单选择文件。请以和资源管理器相同的权限运行，避免 Windows 阻止跨权限拖放。
- **备份与迁移**　右键托盘图标或栏内图标，选择“导出快捷方式列表…”或“导入快捷方式列表…”。
- **打开与管理**　左键启动。按住图标在栏内拖到另一个图标上可排序。拖出主栏后，图标跟随鼠标并出现红色减号。松手时图标缩小，白烟在约 420 毫秒内消散。移除只影响快捷栏列表，磁盘上的文件保持原样。拖回栏内可取消移除，按 Esc 可取消整个拖动。
- **查看路径**　右键图标 → 属性。点击路径会在资源管理器中定位该项目，也能复制路径。可解析的 .lnk 会另外显示目标路径。快捷栏直接保存原路径，移动或删除源快捷方式后需要重新添加。
- **多列**　从右往左逐列排列，每列从上往下。高度按当前屏幕工作区和缩放计算。超过横向容量时使用滚轮翻页。
- **退出**　右键托盘图标 → 退出快捷栏。

## 导入与导出快捷方式列表

**导出**时选择 JSON 文件的保存位置。列表按栏内顺序保存路径、名称、启动参数、工作目录和自定义图标路径。文件中可能含有敏感参数，请妥善保管。列表只记录路径，换电脑时需要另行准备对应的应用、文件夹、快捷方式和图标。

**导入**时可选择导出的 JSON、旧版的 `shortcuts.json` 或 `shortcuts.json.bak`。如需从 RocketDock 迁移，在文件选择框里将类型切换为“RocketDock 配置”，选取 `Settings.ini`。预览中可核对名称、路径和启动参数，请仅导入可信来源的文件。

- **追加**为默认选项。保留当前列表，将新项目按文件中的顺序加到末尾。同一路径（忽略大小写）且启动参数相同的项目只保留第一项，已有项目保留本机名称和图标。`.lnk` 与它指向的 `.exe` 视为两个项目。
- **替换**会按导入文件的顺序和内容重建列表，文件内的重复项保留第一项。勾选后点击“确认替换”生效。两种方式都会保留暂时不可用的绝对路径，不改动屏幕、外观或开机启动设置。
- 取消、空列表或无效 JSON 都不会清空快捷栏。导入生效时，原配置会保存到本机的 `shortcuts.json.bak`，下次保存配置时会更新。若要撤回本次导入，可在下次修改前导入该备份并选择替换。

## 悬停展开文件夹

把文件夹或指向它的 Windows `.lnk` 快捷方式拖入快捷栏，也可以从托盘或图标右键菜单选择“添加文件夹…”。停留约 0.3 秒，左侧会展开文件夹面板。单击主栏的文件夹图标或面板右上角的“打开”可以在资源管理器里查看文件夹。

- 面板按名称列出当前层的子文件夹、应用程序与快捷方式。单击子文件夹进入，左上角返回。单击程序或快捷方式原样启动，保留快捷方式参数。
- 将程序或快捷方式拖出文件夹面板后松手，也会播放消散动画。项目只在当前列表中临时隐藏，重新打开文件夹会再次显示。原文件和快捷方式都保留在原处。
- 每页最多 16 个项目，滚轮或底部箭头翻页。应用和子文件夹的名称常驻图标下方。名称较长时自动省略，悬停可在底栏查看更长的名称，稍停可查看完整名称和路径。移出或按 Esc 收起。拖动图标和调整外观期间暂停展开。
- 只在进入某一层时读取其内容。重新展开会重新读取，子项不会写入快捷栏配置。列表不包含隐藏项、系统项和普通文档。支持 .exe、.com、.lnk、.url、.appref-ms、.bat、.cmd、.msc 和 .cpl。

## 开机启动

右键托盘图标或栏内图标，选择“快捷栏设置…”，打开“开机启动”并点击“保存”。下次当前用户登录 Windows 时，SideDock 会自动运行，快捷栏保持隐藏。关闭开关并保存即可取消自动运行。点击“取消”、按 Esc 或关闭设置窗口都会放弃本次修改。

启动项使用当前用户“启动”文件夹中的 `SideDock.lnk`，可以通过 Win + R 输入 `shell:startup` 查看。开关每次打开设置时读取该快捷方式，单独更改它不会重写快捷栏配置。若在 Windows 的“启动应用”中另行禁用过 SideDock，也要在系统中允许它启动。

## 实时调整外观

右键托盘图标或栏内图标，选择“快捷栏设置…”。也可运行 `SideDock.exe --settings` 打开。主快捷栏与各层文件夹面板共用同一套图标大小、间距、放大倍数、背景皮肤与透明度。文件夹面板会为下方名称与悬停放大预留位置。拖动滑块时两者会同步预览。文件夹预览使用快捷栏的前八个项目，不会更改真实目录。预览期间暂停启动和拖放，空栏会临时借用三个系统图标。

| 设置 | 范围 | 默认 |
| --- | --- | --- |
| 图标大小 | 24–96 逻辑像素 | 50 |
| 图标间距 | 0–48 逻辑像素 | 20 |
| 悬停放大倍数 | 1.00–2.00 倍 | 1.60 倍 |
| 背景透明度 | 0–100% | 46% |

图标按原间距排列，悬停时中心固定。大倍率配合小间距时，当前图标会在相邻图标上方显示。透明度只影响栏背景。点击“保存”将外观更改写入 JSON 文件。“恢复默认外观”可先预览，不影响开机启动。点“取消”、Esc 或关闭窗口会放弃本次更改。

## 本机配置

配置文件为 `%LOCALAPPDATA%\SideDock\shortcuts.json`。可用托盘菜单的“打开配置文件夹”找到它。修改条目或选屏后，程序先写入临时文件，再替换原文件并保留上一版 `shortcuts.json.bak`。如需手动编辑或恢复，请先退出程序。JSON 可能包含应用启动参数，请勿公开分享。

```json
{
  "MonitorId": null,
  "Items": [
    { "Path": "C:\\Windows\\System32\\notepad.exe", "Title": "记事本" }
  ]
}
```

`MonitorId` 为空时跟随主屏。选定屏幕后保存 Windows 设备接口路径，即使分辨率相同也可区分。屏幕断开时暂用主屏，重新检测到原设备后恢复。若更换接口或显卡驱动使设备标识改变，重新选择一次即可。

默认只读使用 `D:\Program Files\A1\RocketDock1-3-5\Skins\CrystalXP.net\bg.png`，按右侧竖栏旋转并分块绘制。找不到皮肤时使用内置半透明样式。悬停时背景框与图标中心保持固定，默认图标尺寸为 50–80 个 WPF 逻辑像素，悬停动画 200 毫秒，边缘滑动 250 毫秒。本项目没有打包原程序的皮肤和快捷项。

## 作为控件嵌入

在 .NET 9 WPF 项目中引用 [SideDock.Controls.csproj](controls/SideDock.Controls.csproj) 或 [SideDock.Controls.dll](dist/controls/SideDock.Controls.dll)。可直接运行 [示例](dist/sample/Embed.exe)，对应[示例源码](sample/Program.cs)。示例在内存中演示事件，点击时只显示项目名称。

```csharp
using System.Collections.ObjectModel;
using SideDock.Controls;

var items = new ObservableCollection<Entry> { new(@"C:\Windows\notepad.exe", "记事本") };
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

控件在宿主分配的区域内靠右绘制，建议放入能够拉伸的 Grid。为悬停文字和空栏留出约 525 个逻辑像素的宽度。控件不创建窗口、访问配置文件或执行应用。

| 接口 | 用途 |
| --- | --- |
| Items | 可绑定的 IReadOnlyList<Entry>。ObservableCollection 会自动刷新，原地修改普通列表后调用 Refresh() |
| Appearance / PreviewHover | 通过可绑定的 DockAppearance 统一设置尺寸、间距、倍率、透明度。PreviewHover 开启时演示放大并暂停启动、拖放 |
| IconProvider | 提供缓存的 ImageSource，未提供时使用名称首字。异步加载后调用 InvalidateVisual() |
| Skin | 可选的竖向 BitmapSource 背景 |
| LaunchRequested / ContextRequested | 左键请求与右键菜单请求。右键空白处时 Index 为 -1 |
| AddRequested / FilesDropped | 点击空栏，或获取拖入路径和建议插入位置 |
| MoveRequested | 获取原索引和移动后的最终索引。Destination 为空表示移除 |
| DragOutside / OutsideDragEnded | 获取拖出项目和控件内相对坐标，供宿主绘制跟随图标。拖回、松手或取消时结束跟随 |
| ItemAt / ItemCenter / SuppressHint | 宿主通过控件内坐标定位项目、取得中心点，显示扩展面板时可隐藏默认标签 |
| PanelBounds / ContainsPointer / IsInteracting / ResetInteraction | 供宿主判断边界、控制自动隐藏和取消交互 |

## 工程与验证

- [controls](controls) 包含 QuickDock 交互、绘制、布局和条目模型，仅依赖 WPF。
- [src](src) 包含桌面窗口、显示器枚举、托盘、属性、Shell 图标与启动服务、JSON 存储及旧配置导入。
- [tests](tests) 使用临时配置检测布局、分页、拖放事件、排序、移除、启动测试用的 .lnk、屏幕定位、显隐与菜单。运行时会短暂显示测试窗口，并在 artifacts 下生成预览。
- [tools/Icon.ps1](tools/Icon.ps1) 用于重新生成程序图标。

Windows x64，使用 .NET 9 SDK 构建。运行 `./build.ps1` 完成构建、测试和发布。默认单文件版需要 .NET 9 Windows 桌面运行时，本机已安装。执行 `./build.ps1 -SelfContained` 可发布包含运行时的版本。单独运行测试可使用 `dotnet run --project tests`。
