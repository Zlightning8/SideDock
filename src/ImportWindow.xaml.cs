using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media;

namespace SideDock;

internal partial class ImportWindow : Window
{
    internal ImportWindow(Display screen, string path, List<Entry> items, int current, IEnumerable<Entry> additions)
    {
        InitializeComponent();
        Heading.Text = $"列表预览 · {items.Count} 个项目";
        SourceFile.Text = Path.GetFileName(path);
        SourceFile.ToolTip = path;
        var newItems = additions.ToHashSet();
        int added = newItems.Count;
        PreviewList.ItemsSource = items.Select(item => new { Item = item, Existing = !newItems.Contains(item) }).ToList();
        Merge.Content = $"追加 {added} 个新项目，跳过 {items.Count - added} 个已有项目";
        Replace.Content = $"替换当前 {current} 个项目，自动备份原列表";
        Replace.IsEnabled = current > 0;
        Confirm.IsEnabled = added > 0;
        var blue = Confirm.Background;
        void UpdateMode(object sender, RoutedEventArgs e)
        {
            bool replace = Replace.IsChecked == true;
            Confirm.Content = replace ? "确认替换" : "追加";
            Confirm.IsEnabled = replace || added > 0;
            Confirm.Background = Confirm.BorderBrush = replace ? Brushes.Firebrick : blue;
        }
        Replace.Checked += UpdateMode;
        Replace.Unchecked += UpdateMode;
        var work = screen.Work;
        Width = Math.Min(Width, work.Width / screen.Dpi - 24);
        Height = Math.Min(Height, work.Height / screen.Dpi - 24);
        Loaded += (_,_) => {
            double w = ActualWidth * screen.Dpi, h = ActualHeight * screen.Dpi;
            Desktop.Position(this, work.Left + (work.Width - w) / 2, work.Top + (work.Height - h) / 2, w, h);
        };
    }

    void Commit(object sender, RoutedEventArgs e) => DialogResult = true;
}
