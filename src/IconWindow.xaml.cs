using System;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace SideDock;

internal partial class IconWindow : Window
{
    readonly Entry original;
    internal string? IconPath { get; private set; }

    internal IconWindow(Display screen, Entry entry, ImageSource? current)
    {
        InitializeComponent();
        original = entry;
        Heading.Text = entry.Name;
        Heading.ToolTip = entry.Path;
        foreach (var preset in FolderIcons.Palette) {
            var image = new Image { Source = preset.Image, Width = 34, Height = 34 };
            RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.HighQuality);
            var button = new Button { Content = image, Tag = preset.Key, ToolTip = preset.Name,
                MinWidth = 0, Height = 52, Margin = new Thickness(4, 0, 4, 0) };
            System.Windows.Automation.AutomationProperties.SetName(button, preset.Name);
            button.Click += (_,_) => SelectIcon(preset.Key, preset.Image);
            Palette.Children.Add(button);
        }
        SelectIcon(entry.IconPath, current);
        Save.IsEnabled = false;
        var work = screen.Work;
        Loaded += async (_,_) => {
            double w = ActualWidth * screen.Dpi, h = ActualHeight * screen.Dpi;
            Desktop.Position(this, work.Left + (work.Width - w) / 2, work.Top + (work.Height - h) / 2, w, h);
            if (current == null) await LoadPreview(entry);
        };
    }

    async Task LoadPreview(Entry entry)
    {
        var icon = await Task.Run(() => Shell.ReadIcon(entry));
        if (IconPath == entry.IconPath && Preview.Source == null) Preview.Source = icon;
    }

    void SelectIcon(string? path, ImageSource? icon)
    {
        IconPath = path;
        Preview.Source = icon;
        var preset = FolderIcons.Find(path);
        SourceLabel.Text = preset?.Name ?? (path == null ? Tr("DefaultIcon") : Path.GetFileName(path));
        SourceLabel.ToolTip = preset == null ? path : null;
        Error.Text = "";
        Reset.IsEnabled = path != null;
        Save.IsEnabled = path != original.IconPath || (path != null && preset == null);
        foreach (Button button in Palette.Children) {
            if ((string)button.Tag == path) {
                button.BorderBrush = Save.Background;
                button.Background = new SolidColorBrush(Color.FromRgb(227, 240, 255));
            } else {
                button.ClearValue(BorderBrushProperty);
                button.ClearValue(BackgroundProperty);
            }
        }
    }

    async void Restore(object sender, RoutedEventArgs e)
    {
        SelectIcon(null, null);
        await LoadPreview(original with { IconPath = null });
    }

    async void ChooseFile(object sender, RoutedEventArgs e)
    {
        var dialog = new Microsoft.Win32.OpenFileDialog {
            Title = Tr("ChooseIcon"), Filter = Tr("ImageType") + "|*.ico;*.png;*.jpg;*.jpeg"
        };
        if (dialog.ShowDialog(this) == true) await LoadFile(dialog.FileName);
    }

    internal async Task LoadFile(string path)
    {
        bool canSave = Save.IsEnabled, canReset = Reset.IsEnabled;
        Browse.IsEnabled = Palette.IsEnabled = Reset.IsEnabled = Save.IsEnabled = false;
        try {
            if (await Task.Run(() => Shell.ReadCustom(path)) is not { } icon)
                throw new InvalidDataException();
            SelectIcon(path, icon);
        } catch (Exception) {
            Error.Text = Tr("ImageError");
            Save.IsEnabled = canSave;
            Reset.IsEnabled = canReset;
        } finally {
            Browse.IsEnabled = Palette.IsEnabled = true;
        }
    }

    void Commit(object sender, RoutedEventArgs e) => DialogResult = true;
}
