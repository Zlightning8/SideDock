# Third-party notices / 第三方声明

## SideDock

SideDock and its reusable WPF control are distributed under the [MIT License](LICENSE). This license covers the project's own work. Each third-party component remains subject to its own terms.

SideDock 及其可复用的 WPF 控件采用 [MIT 许可证](LICENSE)。该许可证适用于本项目自身的成果。第三方组件仍按各自的许可条款使用。

## Microsoft .NET

SideDock uses .NET 9, Windows Presentation Foundation (WPF), Windows Forms and Windows system APIs. The v1.9.4 Windows x64 packages include a .NET application host. The self-contained package also includes the .NET and Windows Desktop runtimes. The framework-dependent package uses the Windows Desktop Runtime installed on the user's PC.

SideDock 使用 .NET 9、WPF、Windows Forms 和 Windows 系统 API。v1.9.4 的两个 Windows x64 下载包都包含 .NET 应用宿主。完整版还包含 .NET 和 Windows 桌面运行时，精简版使用用户电脑上已安装的 Windows 桌面运行时。

Copyright (c) .NET Foundation and Contributors

| Component / 组件 | Upstream license and notices in the ZIP / 压缩包内的原始许可与声明 |
| --- | --- |
| [.NET application host](https://www.nuget.org/packages/Microsoft.NETCore.App.Host.win-x64/) | `licenses/dotnet/LICENSE.TXT`, `licenses/dotnet/THIRD-PARTY-NOTICES.TXT` |
| [.NET runtime 9.0.23](https://www.nuget.org/packages/Microsoft.NETCore.App.Runtime.win-x64/9.0.23) | Same files as the application host / 与应用宿主共用上述文件 |
| [Windows Desktop Runtime 9.0.23](https://www.nuget.org/packages/Microsoft.WindowsDesktop.App.Runtime.win-x64/9.0.23) | `licenses/windowsdesktop/LICENSE` |

See the [.NET licensing overview](https://github.com/dotnet/core/blob/main/license-information.md) and [Microsoft .NET Library terms](https://dotnet.microsoft.com/en-us/dotnet_library_license.htm) for Windows distribution terms. Retain the applicable licenses and notices when redistributing the software.

有关 Windows 发行版的条款，请参阅 [.NET 许可说明](https://github.com/dotnet/core/blob/main/license-information.md)及 [Microsoft .NET 库许可条款](https://dotnet.microsoft.com/en-us/dotnet_library_license.htm)。再分发时请保留适用的许可证和声明。

## RocketDock

RocketDock inspired SideDock's dock interactions. SideDock is an independent project with no affiliation to RocketDock or its developers. Users can select a RocketDock `Settings.ini` file to import shortcuts. SideDock draws its own background and removal animation. The distribution includes no RocketDock code, skins, animation frames or shortcut collections.

感谢 RocketDock 为桌面快捷栏的交互设计提供灵感。SideDock 是独立开发的项目，与 RocketDock 及其开发团队无隶属关系。用户可以手动选择 RocketDock 的 `Settings.ini` 文件导入快捷方式。SideDock 自行绘制背景和移除动画，发行包不含 RocketDock 的代码、皮肤、动画素材或快捷方式集合。

## Icons and trademarks / 图标与商标

SideDock displays icons from local files, applications and user-selected images. Importing a shortcut may preserve a reference to an external icon. A reference does not grant permission to redistribute the image. All third-party product names, trademarks and icons belong to their respective owners.

SideDock 可以显示来自本地文件、应用和用户所选图片的图标。导入的快捷方式可能保留外部图标路径，路径引用不授予图片的再分发权。所有第三方产品名称、商标及图标均归各自权利人所有。
