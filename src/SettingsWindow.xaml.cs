using System;
using System.Windows;
using System.Windows.Input;

namespace SideDock;

internal partial class SettingsWindow : Window
{
    readonly Action<DockAppearance> preview;
    readonly Action<DockAppearance> save;
    readonly StartupShortcut startup;
    readonly bool initialStartup;
    bool loading;

    internal SettingsWindow(Display screen, DockAppearance initial, StartupShortcut startup, Action<DockAppearance> preview,
                            Action<DockAppearance> save)
    {
        InitializeComponent();
        this.preview = preview;
        this.save = save;
        this.startup = startup;
        try {
            initialStartup = startup.IsEnabled();
            LaunchOnLogin.IsChecked = initialStartup;
        } catch (Exception ex) {
            LaunchOnLogin.IsEnabled = false;
            StartupHint.Text = "无法读取启动项。" + ex.Message;
        }
        MaxHeight = screen.Work.Height / screen.Dpi - 24;
        Width = Math.Min(Width, screen.Work.Width / screen.Dpi - 24);
        SetValues(initial);
        foreach (var slider in new[] { IconSize, Spacing, Scale, Transparency })
            slider.ValueChanged += (_,_) => { if (!loading) UpdatePreview(); };
        Loaded += (_,_) => {
            var work = screen.Work;
            double w = ActualWidth * screen.Dpi, h = ActualHeight * screen.Dpi;
            double left = work.Left + Math.Max(12, Math.Min((work.Width - w) / 2, work.Width - w - 410 * screen.Dpi));
            Desktop.Position(this, left, work.Top + (work.Height - h) / 2, w, h);
        };
    }

    internal DockAppearance Current => new((int)IconSize.Value, (int)Spacing.Value,
        Scale.Value / 100, (int)Transparency.Value);

    void SetValues(DockAppearance values)
    {
        loading = true;
        IconSize.Value = values.IconSize;
        Spacing.Value = values.Spacing;
        Scale.Value = Math.Round(values.HoverScale * 100);
        Transparency.Value = values.Transparency;
        loading = false;
        UpdatePreview();
    }

    void UpdatePreview()
    {
        var current = Current;
        SizeValue.Text = $"{current.IconSize} px";
        SpacingValue.Text = $"{current.Spacing} px";
        ScaleValue.Text = $"{current.HoverScale:0.00} ×";
        TransparencyValue.Text = $"{current.Transparency}%";
        preview(current);
    }

    void Restore(object sender, RoutedEventArgs e) => SetValues(DockAppearance.Default);
    void Dismiss(object sender, RoutedEventArgs e) => Close();
    void Commit(object sender, RoutedEventArgs e)
    {
        bool enabled = LaunchOnLogin.IsChecked == true;
        bool change = LaunchOnLogin.IsEnabled && enabled != initialStartup;
        try {
            if (change) startup.SetEnabled(enabled);
            try { save(Current); }
            catch {
                if (change) startup.SetEnabled(initialStartup);
                throw;
            }
        }
        catch (Exception ex) {
            MessageBox.Show(this, ex.Message, "无法保存快捷栏设置", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        Close();
    }
    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        if (e.Key == Key.Escape) { e.Handled = true; Close(); }
        else base.OnPreviewKeyDown(e);
    }
}
