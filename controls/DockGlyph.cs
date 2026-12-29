using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace SideDock.Controls;

/// <summary>Draw a dock icon inside a fixed hit target, without reflowing nearby items.</summary>
public sealed class DockGlyph : FrameworkElement
{
    readonly Entry entry;
    readonly DockAppearance appearance;
    ImageSource? source;

    public DockGlyph(Entry entry, DockAppearance appearance)
    {
        this.entry = entry;
        this.appearance = appearance.Normalize();
        Width = Height = this.appearance.Step;
        IsHitTestVisible = false;
        RenderOptions.SetBitmapScalingMode(this, BitmapScalingMode.HighQuality);
    }

    public ImageSource? Source {
        get => source;
        set { source = value; InvalidateVisual(); }
    }

    static readonly DependencyProperty WeightProperty = DependencyProperty.Register(
        "Weight", typeof(double), typeof(DockGlyph), new FrameworkPropertyMetadata(0d, FrameworkPropertyMetadataOptions.AffectsRender));
    double Weight => (double)GetValue(WeightProperty);
    public double IconWidth => appearance.IconSize + appearance.Zoom * Weight;

    public void Highlight(double weight, bool animate = true)
    {
        weight = Math.Clamp(weight, 0, 1);
        if (!animate) {
            BeginAnimation(WeightProperty, null);
            SetValue(WeightProperty, weight);
            return;
        }
        BeginAnimation(WeightProperty, new DoubleAnimation(Weight, weight,
            TimeSpan.FromMilliseconds(DockAppearance.HoverMilliseconds)) {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        });
    }

    protected override void OnRender(DrawingContext dc)
    {
        var center = new Point(ActualWidth / 2, ActualHeight / 2);
        var box = new Cell(0, center, appearance).IconBox(Weight);
        if (Weight > 0) {
            dc.PushOpacity(Weight);
            double radius = box.Width / 2 + 3;
            dc.DrawEllipse(DockPaint.Glow, null, center, radius, radius);
            dc.Pop();
        }
        DockPaint.DrawIcon(dc, entry, box, source, VisualTreeHelper.GetDpi(this).PixelsPerDip);
    }
}
