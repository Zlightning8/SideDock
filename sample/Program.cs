using System;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using SideDock.Controls;

namespace Example;

static class Program
{
    [STAThread]
    static void Main()
    {
        var app = new Application();
        var items = new ObservableCollection<Entry> {
            new("Inbox", "收件箱"), new("Today", "今日任务"), new("Notes", "笔记")
        };
        var dock = new QuickDock { Items = items };
        var status = new TextBlock { Margin = new Thickness(28), FontSize = 17, Foreground = Brushes.White,
            Text = "拖入文件或拖动图标。点击图标可查看事件。", TextWrapping = TextWrapping.Wrap, MaxWidth = 330,
            HorizontalAlignment = HorizontalAlignment.Left };
        dock.LaunchRequested += (_, e) => status.Text = "点击了 " + e.Item!.Name;
        dock.ContextRequested += (_, e) => status.Text = "右键位置 " + e.Index;
        dock.AddRequested += (_, _) => items.Add(new Entry("Notes", "笔记"));
        dock.MoveRequested += (_, e) => {
            if (e.Destination is int to) items.Move(e.Source, to);
            else items.RemoveAt(e.Source);
        };
        dock.FilesDropped += (_, e) => {
            int i = e.Index;
            foreach (var path in e.Paths) items.Insert(i++, new Entry(path));
        };
        var grid = new Grid { Background = new SolidColorBrush(Color.FromRgb(45, 69, 96)) };
        grid.Children.Add(status);
        grid.Children.Add(dock);
        app.Run(new Window { Title = "QuickDock 嵌入示例", Width = 680, Height = 540, Content = grid });
    }
}
