using System;
using System.IO;

namespace SideDock;

// Windows owns the startup list. Read it each time the settings window opens.
internal sealed class StartupShortcut(string folder, string executable)
{
    internal static StartupShortcut CurrentUser() => new(
        Environment.GetFolderPath(Environment.SpecialFolder.Startup, Environment.SpecialFolderOption.DoNotVerify),
        Environment.ProcessPath ?? "");

    string LinkPath => Path.Combine(folder, "SideDock.lnk");

    internal bool IsEnabled()
    {
        if (!Path.IsPathFullyQualified(folder) || !Path.IsPathFullyQualified(executable))
            throw new InvalidOperationException("无法定位 Windows 启动文件夹或程序路径。");
        if (!File.Exists(LinkPath)) return false;
        bool ours = Shell.WithShortcut<bool>(LinkPath, link =>
            string.Equals((string)link.TargetPath, executable, StringComparison.OrdinalIgnoreCase) &&
            string.IsNullOrEmpty((string)link.Arguments));
        if (!ours) throw new IOException("启动文件夹中已有其他同名快捷方式，请先检查 SideDock.lnk。");
        return true;
    }

    internal void SetEnabled(bool enabled)
    {
        if (IsEnabled() == enabled) return;
        if (!enabled) {
            File.Delete(LinkPath);
            return;
        }
        Directory.CreateDirectory(folder);
        Shell.WithShortcut<bool>(LinkPath, link => {
            link.TargetPath = executable;
            link.WorkingDirectory = Path.GetDirectoryName(executable);
            link.Description = "侧边快捷栏";
            link.Save();
            return true;
        });
    }
}
