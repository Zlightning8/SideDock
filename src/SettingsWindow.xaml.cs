using System;
using System.Globalization;
using System.Windows;
using System.Windows.Input;

namespace SideDock;

internal partial class SettingsWindow : Window
{
    readonly Action<DockAppearance> preview;
    readonly Action<DockAppearance> save;
    readonly StartupShortcut startup;
    bool initialStartup;
    bool loading;
    Size displayedSize = Size.Empty;

    internal SettingsWindow(Display screen, QuickDock dock, StartupShortcut startup, Action<DockAppearance> preview,
                            Action<string> previewLanguage, Action<DockAppearance> save)
    {
        InitializeComponent();
        this.preview = preview;
        this.save = save;
        this.startup = startup;
        LanguageChoice.ItemsSource = Languages;
        LanguageChoice.SelectedValue = CurrentLanguage;
        LanguageChoice.SelectionChanged += (_,_) => {
            if (LanguageChoice.SelectedValue is not string code) {
                LanguageChoice.SelectedValue = CurrentLanguage;
                return;
            }
            previewLanguage(code);
            UpdatePreview();
            ShowActualSize(dock.PanelBounds);
            if (!LaunchOnLogin.IsEnabled) ReadStartup();
        };
        void ReadStartup()
        {
            try {
                initialStartup = startup.IsEnabled();
                LaunchOnLogin.IsEnabled = true;
                LaunchOnLogin.IsChecked = initialStartup;
                StartupHint.SetResourceReference(System.Windows.Controls.TextBlock.TextProperty, "Ui.StartupHint");
            } catch (Exception ex) {
                LaunchOnLogin.IsEnabled = false;
                StartupHint.Text = Tr("StartupError") + ex.Message;
            }
        }
        ReadStartup();
        MaxHeight = screen.Work.Height / screen.Dpi - 24;
        Width = Math.Min(Width, screen.Work.Width / screen.Dpi - 24);
        SetValues(dock.Appearance);
        foreach (var button in new[] { EdgeTop, EdgeBottom, EdgeLeft, EdgeRight, AutoSize, ManualSize })
            button.Checked += (_,_) => { if (!loading) UpdatePreview(); };
        foreach (var input in new[] { PanelWidth, PanelHeight }) {
            input.TextChanged += (_,_) => { if (!loading) UpdatePreview(); };
            input.GotKeyboardFocus += (_,_) => input.SelectAll();
        }
        // Read the actual arranged panel, including changes from folder captions and monitor scaling.
        LayoutUpdated += (_,_) => ShowActualSize(dock.PanelBounds);
        foreach (var slider in new[] { IconSize, Spacing, Scale, Transparency })
            slider.ValueChanged += (_,_) => { if (!loading) UpdatePreview(); };
        Loaded += (_,_) => {
            var work = screen.Work;
            double w = ActualWidth * screen.Dpi, h = ActualHeight * screen.Dpi;
            double left = work.Left + (work.Width - w) / 2;
            Desktop.Position(this, left, work.Top + (work.Height - h) / 2, w, h);
        };
    }

    internal DockAppearance Current { get; private set; } = DockAppearance.Default;

    static Size RequestedSize(DockAppearance style) => style.Horizontal
        ? new Size(style.PanelLength, style.PanelDepth) : new Size(style.PanelDepth, style.PanelLength);

    void SetDimensions(Size size) => SetDimensions($"{size.Width:0}", $"{size.Height:0}");

    void SetDimensions(string width, string height)
    {
        loading = true;
        PanelWidth.Text = width;
        PanelHeight.Text = height;
        loading = false;
    }

    void ShowActualSize(Rect panel)
    {
        if (!IsVisible || panel.Width <= 0 || panel.Height <= 0 || !Save.IsEnabled || displayedSize == panel.Size) return;
        displayedSize = panel.Size;
        if (!Current.ManualSize) {
            SetDimensions(panel.Size);
            PanelHint.Text = Tr("AutoHint");
            return;
        }
        PanelHint.Text = panel.Size == RequestedSize(Current) ? Tr("ManualHint")
            : Tr("LimitedSize", panel.Width, panel.Height);
    }

    void SetValues(DockAppearance values)
    {
        loading = true;
        var selected = values.Edge switch {
            DockEdge.Top => EdgeTop, DockEdge.Bottom => EdgeBottom, DockEdge.Left => EdgeLeft, _ => EdgeRight
        };
        selected.IsChecked = true;
        IconSize.Value = values.IconSize;
        Spacing.Value = values.Spacing;
        Scale.Value = Math.Round(values.HoverScale * 100);
        Transparency.Value = values.Transparency;
        (values.ManualSize ? ManualSize : AutoSize).IsChecked = true;
        Current = values;
        loading = false;
        if (values.ManualSize) SetDimensions(RequestedSize(values));
        UpdatePreview();
    }

    void UpdatePreview()
    {
        var current = Current with {
            IconSize = (int)IconSize.Value, Spacing = (int)Spacing.Value,
            HoverScale = Scale.Value / 100, Transparency = (int)Transparency.Value,
            Edge = EdgeTop.IsChecked == true ? DockEdge.Top : EdgeBottom.IsChecked == true ? DockEdge.Bottom :
                EdgeLeft.IsChecked == true ? DockEdge.Left : DockEdge.Right,
            ManualSize = ManualSize.IsChecked == true
        };
        displayedSize = Size.Empty;
        if (current.ManualSize && !Current.ManualSize && current.PanelLength > 0 && current.PanelDepth > 0)
            SetDimensions(RequestedSize(current));
        else if (current.Horizontal != Current.Horizontal)
            SetDimensions(PanelHeight.Text, PanelWidth.Text);
        Save.IsEnabled = true;
        if (current.ManualSize) {
            static bool Positive(string text, out int value) =>
                int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out value) && value > 0;
            if (Positive(PanelWidth.Text, out int w) && Positive(PanelHeight.Text, out int h)) {
                current = current with { PanelLength = current.Horizontal ? w : h, PanelDepth = current.Horizontal ? h : w };
            } else {
                Save.IsEnabled = false;
                PanelHint.Text = Tr("InvalidSize");
            }
        }
        Current = current;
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
        if (!Save.IsEnabled) return;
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
            MessageBox.Show(this, ex.Message, Tr("SaveError"), MessageBoxButton.OK, MessageBoxImage.Warning);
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
