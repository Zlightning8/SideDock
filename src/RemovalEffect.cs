using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace SideDock;

// A small click-through window keeps the ghost under the cursor beyond the bounds
// of the dock. Neither mouse capture nor focus is ever transferred to this window.
internal sealed class RemovalEffect : Window
{
    readonly Grid layers = new();
    readonly Smoke smoke = new();
    readonly Stopwatch elapsed = new();
    readonly ScaleTransform shrink = new();
    readonly TranslateTransform lift = new();
    DockGlyph? ghost;
    Point lastPosition;
    List<Display> screens = [];
    internal bool Playing { get; private set; }
    internal bool Following => IsVisible && !Playing;
    internal const int Duration = 420;
    const double Extent = 224;

    internal RemovalEffect(Window owner)
    {
        Title = Tr("DragEffect");
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        IsHitTestVisible = ShowInTaskbar = ShowActivated = false;
        Topmost = true;
        Width = Height = Extent;
        Owner = owner;
        Content = layers;
        layers.Children.Add(smoke);
        Desktop.Prepare(this, clickThrough: true);
    }

    internal void Follow(Point screen, Entry item, ImageSource? icon, DockAppearance appearance)
    {
        if (!Following) {
            Stop();
            screens = Desktop.Screens();
            int size = appearance.IconSize + 6;
            shrink.ScaleX = shrink.ScaleY = 1;
            lift.Y = 0;
            var transform = new TransformGroup();
            transform.Children.Add(shrink);
            transform.Children.Add(lift);
            ghost = new DockGlyph(item, new DockAppearance(Math.Min(size, 96), 0, 1)) {
                Source = icon, RenderTransformOrigin = new Point(.5,.5), RenderTransform = transform,
                HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
                Opacity = .88
            };
            layers.Children.Insert(0, ghost);
            smoke.Size = size;
            smoke.Progress = -1;
        } else {
            if (ghost!.Source == null) ghost.Source = icon;
            if (screen == lastPosition) return;
        }
        lastPosition = screen;
        double dpi = screens.Find(s => s.Bounds.Contains(screen))?.Dpi ?? 1;
        double side = Math.Ceiling(Extent * dpi);
        // Moving between monitors lets Windows apply its own suggested DPI rectangle.
        // Recenter once after the scale change, including on the very first Show.
        if (!IsVisible || Math.Abs(VisualTreeHelper.GetDpi(this).DpiScaleX - dpi) > .001) {
            Desktop.Position(this, screen.X - side / 2, screen.Y - side / 2, side, side);
            if (!IsVisible) Show();
        }
        Desktop.Position(this, screen.X - side / 2, screen.Y - side / 2, side, side);
    }

    internal void Cancel()
    {
        if (Following) Stop();
    }

    internal void Commit()
    {
        if (!Following) return;
        Playing = true;
        elapsed.Restart();
        Paint(0);
        CompositionTarget.Rendering += RenderFrame;
    }

    void RenderFrame(object? sender, EventArgs e)
    {
        double t = elapsed.Elapsed.TotalMilliseconds / Duration;
        if (t >= 1) Stop();
        else Paint(t);
    }

    void Paint(double t)
    {
        double k = Math.Min(1, t / .29);
        shrink.ScaleX = shrink.ScaleY = 1 - .94 * k * k;
        lift.Y = -5 * k;
        ghost!.Opacity = .88 * (1 - k * k);
        smoke.Progress = t;
    }

    void Stop()
    {
        CompositionTarget.Rendering -= RenderFrame;
        Playing = false;
        elapsed.Reset();
        if (IsVisible) Hide();
        if (ghost != null) layers.Children.Remove(ghost);
        ghost = null;
    }

    protected override void OnClosed(EventArgs e)
    {
        CompositionTarget.Rendering -= RenderFrame;
        base.OnClosed(e);
    }
}

internal sealed class Smoke : FrameworkElement
{
    static readonly Brush badge = new SolidColorBrush(Color.FromRgb(225, 63, 55));
    static readonly Pen rim = new(Brushes.White, 1.5);
    static readonly Pen minus = new(Brushes.White, 2.3) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
    static readonly Brush rimShade = new SolidColorBrush(Color.FromRgb(198, 202, 209));
    static readonly Brush vapor = CreateVapor();
    static readonly Geometry glint = Geometry.Parse("M0,-1 L.2,-.22 1,0 .2,.22 0,1 -.2,.22 -1,0 -.2,-.22 Z");
    internal double Size = 44;
    double progress = -1;
    internal double Progress { get => progress; set { progress = value; InvalidateVisual(); } }

    static Brush CreateVapor()
    {
        var brush = new RadialGradientBrush { Center = new(.58, .36), RadiusX = .68, RadiusY = .68 };
        brush.GradientStops.Add(new(Colors.White, .67));
        brush.GradientStops.Add(new(Color.FromRgb(219, 222, 227), 1));
        brush.Freeze();
        return brush;
    }

    protected override void OnRender(DrawingContext dc)
    {
        Point center = new(ActualWidth / 2, ActualHeight / 2);
        if (progress < 0) {
            Point p = center + new Vector(Size * .38, Size * .38);
            dc.DrawEllipse(badge, rim, p, 9, 9);
            dc.DrawLine(minus, p - new Vector(4, 0), p + new Vector(4, 0));
            return;
        }
        double t = Math.Clamp((progress - .09) / .91, 0, 1);
        if (t <= 0 || t >= 1) return;
        double ease = 1 - Math.Pow(1 - t, 3);
        double size = Math.Clamp(Size * 2.25, 94, 170) * (.55 + .45 * ease);
        center.Y -= 4 + 10 * t;
        dc.PushOpacity(Math.Min(1, t * 12) * Math.Min(1, (1 - t) * 3.5) * (1 - .6 * t));
        DrawCloud(dc, center, size, t);
        dc.Pop();
    }

    static void DrawCloud(DrawingContext dc, Point center, double size, double t)
    {
        // Draw the rims first so the lobes start as one cloud, then float apart.
        double burst = Math.Sin(Math.PI * Math.Max(0, t - .16) / .94);
        double spread = size * (.13 + .15 * burst * burst);
        double radius = size * (.24 - .13 * t * t);
        for (int pass = 0; pass < 2; pass++) {
            var brush = pass == 0 ? rimShade : vapor;
            double r = radius - (pass == 0 ? 0 : size * .021);
            dc.DrawEllipse(brush, null, center + new Vector(-.83, -.32 - .65 * t) * spread, r * .9, r * .83);
            dc.DrawEllipse(brush, null, center + new Vector(.92, -.46 + .50 * t) * spread, r * 1.08, r);
            dc.DrawEllipse(brush, null, center + new Vector(.08 - .64 * t, .92) * spread, r, r * .96);
        }
        if (t < .42) return;
        double phase = (t - .42) / .58;
        for (int i = 0; i < 3; i++) {
            double angle = i * (2 * Math.PI / 3) - .85;
            var direction = new Vector(Math.Cos(angle), Math.Sin(angle));
            var p = center + direction * (size * (.22 + .24 * phase));
            double r = size * .085 * Math.Sin(Math.PI * phase);
            dc.DrawEllipse(rimShade, null, p, r, r);
            dc.DrawEllipse(vapor, null, p, .76 * r, .76 * r);
            if (phase > .56) {
                double scale = size * .105 * Math.Sin(Math.PI * (phase - .56) / .44);
                dc.PushTransform(new MatrixTransform(scale, 0, 0, scale, p.X, p.Y));
                dc.DrawGeometry(Brushes.White, null, glint);
                dc.Pop();
            }
        }
    }
}
