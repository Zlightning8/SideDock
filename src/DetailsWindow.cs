using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace SideDock;

internal sealed class DetailsWindow : Window
{
    readonly StackPanel panel = new() { Margin = new Thickness(24, 22, 24, 20) };
    public DetailsWindow(Entry entry, ImageSource? icon, Display display)
    {
        Title = "快捷方式属性";
        Width = 510;
        SizeToContent = SizeToContent.Height;
        MaxHeight = display.Work.Height / display.Dpi * .85;
        ResizeMode = ResizeMode.NoResize;
        Topmost = true;
        FontFamily = new FontFamily("Microsoft YaHei UI");
        FontSize = 14;
        Background = new SolidColorBrush(Color.FromRgb(247, 249, 252));
        Content = new ScrollViewer { Content = panel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        var header = new DockPanel();
        header.Children.Add(new Image { Width = 48, Height = 48, Source = icon, Margin = new Thickness(0,0,14,0) });
        header.Children.Add(new TextBlock { Text = entry.Name, FontSize = 19, FontWeight = FontWeights.SemiBold,
            VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap });
        panel.Children.Add(header);
        AddPath(entry.Path.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase) ? "快捷方式路径" : "项目路径", entry.Path);
        if (Shell.LinkTarget(entry.Path) is string target) AddPath("目标路径", target);
        var close = new Button { Content = "关闭", Width = 88, Padding = new Thickness(5), IsCancel = true,
            IsDefault = true, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 23, 0, 0) };
        close.Click += (_,_) => Close();
        panel.Children.Add(close);
        Loaded += (_,_) => Desktop.Position(this, display.Work.X + (display.Work.Width - ActualWidth * display.Dpi) / 2,
            display.Work.Y + (display.Work.Height - ActualHeight * display.Dpi) / 2,
            ActualWidth * display.Dpi, ActualHeight * display.Dpi);
    }

    void AddPath(string title, string path)
    {
        var line = new DockPanel { Margin = new Thickness(0, 21, 0, 6) };
        var copy = new Hyperlink(new Run("复制路径")) { TextDecorations = null };
        copy.Click += (_,_) => {
            try { Clipboard.SetText(path); copy.Inlines.Clear(); copy.Inlines.Add("已复制"); }
            catch (Exception ex) { MessageBox.Show(this, ex.Message, "未能复制"); }
        };
        var action = new TextBlock(copy) { FontSize = 13 };
        DockPanel.SetDock(action, Dock.Right);
        line.Children.Add(action);
        line.Children.Add(new TextBlock { Text = title, FontWeight = FontWeights.SemiBold });
        panel.Children.Add(line);
        var link = new Hyperlink(new Run(path)) { ToolTip = "在文件资源管理器中显示" };
        link.Click += (_,_) => {
            try { Shell.Reveal(path); Close(); }
            catch (Exception ex) { MessageBox.Show(this, ex.Message, "无法打开位置"); }
        };
        panel.Children.Add(new Border { Padding = new Thickness(12), CornerRadius = new CornerRadius(6),
            Background = Brushes.White, Child = new TextBlock(link) { TextWrapping = TextWrapping.Wrap } });
        if (!File.Exists(path) && !Directory.Exists(path))
            panel.Children.Add(new TextBlock { Text = "当前找不到该项目，请检查磁盘连接或路径。", Foreground = Brushes.Firebrick });
    }
}
