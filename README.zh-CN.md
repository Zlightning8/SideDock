# 侧边快捷栏 SideDock

**简体中文** · [English](README.md)

SideDock 是一款 Windows 桌面快捷栏。把鼠标移到屏幕边缘，就能启动应用、打开文件或浏览文件夹。它支持四向停靠、多显示器、自动隐藏和拖放排序。

![快捷栏停靠在屏幕底部，鼠标悬停时“画图”图标放大](docs/screenshots/zh-CN/dock.png)

## 下载与启动

下表提供 v1.9.7 的 Windows x64 下载包。可在 [GitHub Releases](https://github.com/Zlightning8/SideDock/releases/latest) 查看最新版本和更新说明。

| 下载包 | 适用情况 |
| --- | --- |
| [完整版](https://github.com/Zlightning8/SideDock/releases/download/v1.9.7/SideDock-v1.9.7-win-x64.zip) | 推荐。自带运行时，解压即可使用 |
| [精简版](https://github.com/Zlightning8/SideDock/releases/download/v1.9.7/SideDock-v1.9.7-win-x64-framework-dependent.zip) | 已安装 .NET 9 Windows 桌面运行时（x64） |

[SHA-256 校验值](https://github.com/Zlightning8/SideDock/releases/download/v1.9.7/SHA256SUMS.txt)

解压到准备长期使用的文件夹，双击 `SideDock.exe`。升级时先从托盘菜单退出旧版，再将新包解压到原目录，保留随附的许可证。快捷方式列表和设置保存在用户目录中。

首次启动时快捷栏为空，保持隐藏。默认停靠在右侧。把鼠标移到主屏最右边，停留约 150 毫秒就会看到添加入口。也可以单击托盘图标或再次运行程序，显示约 3 秒。程序不会修改 RocketDock，开机启动默认关闭。

首次启动、旧配置缺少语言设置或语言值无效时，程序默认使用英文。已保存的语言选择会保留。要切换到简体中文，右键托盘图标，选择 **Dock settings…**，在 **Language** 下点击“简体中文”，再点“保存”。

## 使用截图

快捷栏和文件夹截图使用了带自定义图标的示例快捷方式。点击截图可查看大图。

<table>
  <tr>
    <td width="50%" align="center" valign="top">
      <strong>快捷栏设置</strong><br>
      <a href="docs/screenshots/zh-CN/settings.png"><img src="docs/screenshots/zh-CN/settings.png" alt="快捷栏停靠在下方，手动设置为 860 × 100 像素，悬停时放大 1.6 倍"></a>
    </td>
    <td width="50%" align="center" valign="top">
      <strong>悬停展开文件夹</strong><br>
      <a href="docs/screenshots/zh-CN/folders.png"><img src="docs/screenshots/zh-CN/folders.png" alt="鼠标悬停在右侧快捷栏的“工具”文件夹上，向左展开 12 个项目"></a><br>
      <strong>自定义文件夹图标</strong><br>
      <a href="docs/screenshots/zh-CN/icons.png"><img src="docs/screenshots/zh-CN/icons.png" alt="为“设计”文件夹选择紫罗兰色图标"></a>
    </td>
  </tr>
</table>

## 使用

右键单击托盘图标或快捷栏空白处，即可打开下图中的菜单。**快捷栏设置…** 位于 **退出快捷栏** 正上方。右键单击栏内图标时，菜单顶部还会显示该快捷方式的专属操作。

<p align="center">
  <a href="docs/screenshots/zh-CN/menu.png"><img src="docs/screenshots/zh-CN/menu.png" alt="右键菜单中的快捷栏设置位于退出快捷栏正上方"></a>
</p>

- **界面语言**　右键托盘图标或栏内图标 → 快捷栏设置… → 界面语言 / Language，可选English、简体中文、繁體中文和日本語。选择后立即预览，点击“保存”后下次启动继续使用。点击“取消”、按 Esc 或关闭设置窗口会恢复原语言。语言切换保留快捷方式名称、文件路径和外观设置，Windows 自带的对话框按钮跟随系统语言。
- **停靠位置**　右键托盘图标或栏内图标 → 快捷栏设置… → 停靠位置，选择上方、下方、左侧或右侧。选择时立即预览，点保存后下次启动继续使用。取消或按 Esc 恢复原位置。若同侧有任务栏，可在任务栏与工作区交界处或屏幕最外沿唤出快捷栏。
- **容器尺寸**　在“快捷栏设置”里选择“自动调整”或“手动调整”。自动模式显示主栏当前的宽高。首次切到手动时沿用当前尺寸，输入宽度和高度即可预览，点“保存”生效。左右停靠时的 80 × 600 切到上下停靠会变成 600 × 80。左、右之间或上、下之间切换时宽高保持不变。
- **选择显示器**　右键托盘图标 → 固定屏幕。可跟随系统主屏，也可按编号和物理分辨率选定某一块。选择后快捷栏会在对应屏幕上短暂显示。若旧 RocketDock 占用同一边缘，可以先通过托盘选择另一块屏幕。
- **添加**　从资源管理器拖住应用、快捷方式、文件或文件夹，碰到选定的停靠边缘，等快捷栏展开后拖到栏内再松开。支持一次拖入多个项目。也可以点击空栏或从右键菜单选择文件。请以和资源管理器相同的权限运行，避免 Windows 阻止跨权限拖放。
- **文件夹名称**　主栏中的文件夹和指向文件夹的快捷方式会在图标下方显示文件夹名。点击名称也可以打开文件夹。已有自定义名称时优先显示自定义名称，长名称自动省略。竖排时栏宽与同列数的普通图标列表一致。上下停靠时横栏高度和换行规则与纯图标栏一致，图标和名称整体居中。悬停时两者同步放大，空间不足时自动限制放大倍数，避免文字被裁切。
- **备份与迁移**　右键托盘图标或栏内图标，选择“导出快捷方式列表…”或“导入快捷方式列表…”。
- **打开与管理**　左键启动。按住图标在栏内拖到另一个图标上可排序。拖出主栏后，图标跟随鼠标并出现红色减号。松手时图标缩小，白烟在约 420 毫秒内消散。移除只影响快捷栏列表，磁盘上的文件保持原样。拖回栏内可取消移除，按 Esc 可取消整个拖动。
- **更改文件夹图标**　右键主栏里的文件夹 → “更改图标…” → 选择七种彩色文件夹之一，或点“选择图片…”使用 ICO、PNG、JPG、JPEG 文件。预览满意后点“保存”。要撤销自定义图标，点“恢复默认”再保存。取消或按 Esc 会放弃本次更改。快捷方式和应用也可以这样更换图标。
- **图标范围**　只影响主栏中选中的项目，资源管理器和展开面板中的原文件夹保持原样。内置配色会随列表导出。自选图片只保存路径，请保留原图。重新加载时若图片不可用，会显示系统默认图标。
- **查看路径**　右键图标 → 属性。点击路径会在资源管理器中定位该项目，也能复制路径。可解析的 .lnk 会另外显示目标路径。快捷栏直接保存原路径，移动或删除源快捷方式后需要重新添加。
- **排列与翻页**　左右停靠时从上到下竖排，上下停靠时从左到右横排。放不下时向屏幕内侧换列或换行，再超出容量时使用滚轮翻页。
- **退出**　右键托盘图标 → 退出快捷栏。

## 导入与导出快捷方式列表

**导出**时选择 JSON 文件的保存位置。列表按栏内顺序保存路径、名称、启动参数、工作目录和自定义图标路径。文件中可能含有敏感参数，请妥善保管。列表只记录路径，换电脑时需要另行准备对应的应用、文件夹、快捷方式和图标。

**导入**时可选择导出的 JSON、旧版的 `shortcuts.json` 或 `shortcuts.json.bak`。如需从 RocketDock 迁移，在文件选择框里将类型切换为“RocketDock 配置”，选取 `Settings.ini`。预览中可核对名称、路径和启动参数，请仅导入可信来源的文件。

<p align="center">
  <a href="docs/screenshots/zh-CN/import.png"><img src="docs/screenshots/zh-CN/import.png" width="524" alt="导入预览显示将追加 3 个新项目，并跳过已有的“记事本”快捷方式"></a>
</p>

- **追加**为默认选项。保留当前列表，将新项目按文件中的顺序加到末尾。同一路径（忽略大小写）且启动参数相同的项目只保留第一项，已有项目保留本机名称和图标。`.lnk` 与它指向的 `.exe` 视为两个项目。
- **替换**会按导入文件的顺序和内容重建列表，文件内的重复项保留第一项。勾选后点击“确认替换”生效。两种方式都会保留暂时不可用的绝对路径，不改动屏幕、外观或开机启动设置。
- 取消、空列表或无效 JSON 都不会清空快捷栏。导入生效时，原配置会保存到本机的 `shortcuts.json.bak`，下次保存配置时会更新。若要撤回本次导入，可在下次修改前导入该备份并选择替换。

## 悬停展开文件夹

把文件夹或指向它的 Windows `.lnk` 快捷方式拖入快捷栏，也可以从托盘或图标右键菜单选择“添加文件夹…”。停留约 0.3 秒，文件夹面板会向屏幕内侧展开。单击主栏的文件夹图标或面板右上角的“打开”可以在资源管理器里查看文件夹。

- 面板先列出当前层的子文件夹，再列出应用程序与快捷方式，各组按名称排序。单击子文件夹进入，左上角返回。单击程序或快捷方式原样启动，保留快捷方式参数。
- 将程序或快捷方式拖出文件夹面板后松手，也会播放消散动画。项目只在当前列表中临时隐藏，重新打开文件夹会再次显示。原文件和快捷方式都保留在原处。
- 每页最多 16 个项目，滚轮或底部箭头翻页。应用和子文件夹的名称常驻图标下方。名称较长时自动省略，悬停可在底栏查看更长的名称，稍停可查看完整名称和路径。移出或按 Esc 收起。拖动图标和调整外观期间暂停展开。
- 只在进入某一层时读取其内容。重新展开会重新读取，子项不会写入快捷栏配置。列表不包含隐藏项、系统项和普通文档。支持 .exe、.com、.lnk、.url、.appref-ms、.bat、.cmd、.msc 和 .cpl。

## 开机启动

右键托盘图标或栏内图标，选择“快捷栏设置…”，打开“界面语言”下方的“开机启动”并点击“保存”。下次当前用户登录 Windows 时，SideDock 会自动运行，快捷栏保持隐藏。关闭开关并保存即可取消自动运行。点击“取消”、按 Esc 或关闭设置窗口都会放弃本次修改。

启动项使用当前用户“启动”文件夹中的 `SideDock.lnk`，可以通过 Win + R 输入 `shell:startup` 查看。开关每次打开设置时读取该快捷方式，单独更改它不会重写快捷栏配置。若在 Windows 的“启动应用”中另行禁用过 SideDock，也要在系统中允许它启动。

## 实时调整外观

右键托盘图标或栏内图标，选择“快捷栏设置…”。也可运行 `SideDock.exe --settings` 打开。主快捷栏与各层文件夹面板共用同一套图标大小、间距、放大倍数、背景与透明度。文件夹面板会为下方名称与悬停放大预留位置。拖动滑块时两者会同步预览。文件夹预览使用快捷栏的前八个项目，不会更改真实目录。预览期间暂停启动和拖放，空栏会临时借用三个系统图标。

| 设置 | 范围 | 默认 |
| --- | --- | --- |
| 界面语言 | English、简体中文、繁體中文、日本語 | English |
| 开机启动 | 开启、关闭 | 关闭 |
| 停靠位置 | 上方、下方、左侧、右侧 | 右侧 |
| 容器尺寸 | 自动调整、手动输入宽高（逻辑像素） | 自动调整 |
| 图标大小 | 24–96 逻辑像素 | 50 |
| 图标间距 | 0–48 逻辑像素 | 20 |
| 悬停放大倍数 | 1.00–2.00 倍 | 1.60 倍 |
| 背景透明度 | 0–100% | 46% |

手动尺寸只作用于主栏。增删图标、翻页和悬停时容器保持固定，展开的文件夹面板仍按内容布局。尺寸过小或超出屏幕可用范围时，设置页会提示实际显示尺寸，保留输入值。切回自动后仍记得上次的手动宽高。“恢复默认外观”会清除手动尺寸并切回自动。

主栏按设置的间距排列，文件夹名称显示在图标下方。悬停时图标和名称同步放大，同一行或同一列的相邻图标平滑让开，移开后回到原位。靠近快捷栏两端时，放大的项目会向内调整以便完整显示。透明度只影响栏背景。点击“保存”将外观更改写入 JSON 文件。“恢复默认外观”可先预览，不影响开机启动。点“取消”、Esc 或关闭窗口会放弃本次更改。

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

SideDock 自行绘制半透明背景和白烟动画，不再自动查找 RocketDock 的皮肤和动画文件。仍可手动选择 `Settings.ini` 导入快捷方式。悬停时背景框保持固定，默认图标尺寸为 50–80 个 WPF 逻辑像素，悬停动画 200 毫秒，边缘滑动 250 毫秒。

## 作为控件嵌入

在 .NET 9 WPF 项目中引用 [SideDock.Controls.csproj](controls/SideDock.Controls.csproj) 或构建生成的 `dist/controls/SideDock.Controls.dll`。构建后可运行 `dist/sample/Embed.exe`，对应[示例源码](sample/Program.cs)。示例在内存中演示事件，点击时只显示项目名称。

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

控件默认在宿主分配的区域内靠右绘制，建议放入能够拉伸的 Grid。为悬停文字和空栏留出约 525 个逻辑像素的宽度。控件不创建窗口、访问配置文件或执行应用。

| 接口 | 用途 |
| --- | --- |
| Items | 可绑定的 `IReadOnlyList<Entry>`。`ObservableCollection` 会自动刷新，原地修改普通列表后调用 `Refresh()` |
| Appearance / PreviewHover | 通过可绑定的 DockAppearance 统一设置停靠位置（Edge）、尺寸、间距、倍率、透明度。PreviewHover 开启时演示放大并暂停启动、拖放 |
| IconProvider | 提供缓存的 ImageSource，未提供时使用名称首字。异步加载后调用 InvalidateVisual() |
| CaptionProvider | 返回需要常驻显示在图标下方的名称，返回 null 则保留原有间距。名称更新后调用 Refresh() |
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

在 Windows x64 上安装 .NET 9 SDK，克隆仓库后，在项目根目录用 PowerShell 运行 [构建脚本](build.ps1)。

```powershell
./build.ps1
```

脚本会构建项目、运行测试，并生成 `dist/SideDock.exe`。默认单文件版需要 .NET 9 Windows 桌面运行时。执行 `./build.ps1 -SelfContained` 可生成包含运行时的版本。单独运行测试可使用 `dotnet run --project tests`。

自包含版保留未压缩的程序集，方便 Windows 从磁盘映射，减少常驻时的私有内存占用。可执行文件会更大，分发时仍可打包为 ZIP。

要在本机观察内存变化，请先在快捷栏添加至少一个项目，运行 `dotnet run --project tests -c Release -- --memory`，并将鼠标留在快捷栏以外。测试进程读取当前列表，在临时目录中写入测试数据，依次显示快捷栏、模拟悬停、展开预览和测试文件夹。输出包括私有工作集、累计托管分配量和 WPF 渲染回调间隔。比较不同打包方式时，请用对应的发布参数构建测试项目，再运行 `SideDock.Tests.exe --memory`。

要复查连续滑动时的内存变化，确保至少有两个可见项目，把参数换成 `--sweep`。测试进程模拟 60 秒往返移动，再做三轮 10 秒滑动。比较各轮收起后 `idle` 行的 `privateWS` 和 `heap`。其中 `allocated` 是进程启动以来的累计分配量，回收后仍会继续增长。快捷栏完全隐藏两秒后，若临时分配和堆空间都达到阈值，程序会尝试将空闲内存归还系统。期间重新唤出会取消这次回收。

用 `--cycles` 测试 24 轮唤出、滑过图标和收起。每 6 轮等候 3 秒，记录进程私有提交量 `commit`、私有工作集 `privateWS` 和托管堆提交量 `gcCommit`。测试最后输出 CPU 用时和 WPF 渲染回调间隔。比较版本时请使用相同的图标、显示器、缩放比例和打包方式，并依次运行测试。

## 开源协议

SideDock 和 [QuickDock WPF 控件](controls) 采用 [MIT 许可证](LICENSE)。你可以在个人或商业项目中使用、修改和分发它们。分发软件副本或其中的实质性部分时，请保留版权和许可声明。

## 致谢

感谢 RocketDock 为桌面快捷栏的交互设计提供灵感。SideDock 是独立开发的项目，与 RocketDock 及其开发团队无隶属关系。所有第三方产品名称、商标及图标均归各自权利人所有。

## 第三方声明

有关 .NET 组件、RocketDock 兼容性和图标使用的说明，请参阅[第三方声明](THIRD-PARTY-NOTICES.md)。Windows 压缩包的 `licenses/` 目录中附有适用的许可文件。
