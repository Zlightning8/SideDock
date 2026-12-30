using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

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
    static readonly BitmapSource[] frames = LoadStrip();
    static readonly Brush badge = new SolidColorBrush(Color.FromRgb(225, 63, 55));
    static readonly Pen rim = new(Brushes.White, 1.5);
    static readonly Pen minus = new(Brushes.White, 2.3) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
    static readonly Pen outline = new(new SolidColorBrush(Color.FromArgb(145, 93, 102, 119)), 1.6);
    internal double Size = 44;
    double progress = -1;
    internal double Progress { get => progress; set { progress = value; InvalidateVisual(); } }

    static BitmapSource[] LoadStrip()
    {
        try {
            if (!File.Exists(Rocket.Poof)) return [];
            using var input = File.OpenRead(Rocket.Poof);
            var strip = BitmapFrame.Create(input, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
            int side = strip.PixelHeight;
            if (side < 16 || strip.PixelWidth != side * 6) return [];
            var result = new BitmapSource[6];
            for (int i = 0; i < result.Length; i++) {
                var image = new CroppedBitmap(strip, new Int32Rect(i * side, 0, side, side));
                image.Freeze();
                result[i] = image;
            }
            return result;
        } catch { return []; }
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
        dc.PushOpacity(Math.Min(1, t * 12) * Math.Min(1, (1 - t) * 4));
        if (frames.Length > 0) {
            int frame = Math.Min(frames.Length - 1, (int)(t * frames.Length));
            dc.DrawImage(frames[frame], new Rect(center.X - size/2, center.Y - size/2, size, size));
        } else {
            DrawFallback(dc, center, size, t);
        }
        dc.Pop();
    }

    internal static void DrawFallback(DrawingContext dc, Point center, double size, double t)
    {
        // Self-contained fallback if the local theme is moved or uninstalled.
        for (int i = 0; i < 7; i++) {
            double angle = i * (2 * Math.PI / 7) + .28;
            var direction = new Vector(Math.Cos(angle), Math.Sin(angle));
            double radius = size * (.19 + (i % 3) * .025) * (1 - t);
            var p = center + direction * (size * (.08 + .30 * Math.Sqrt(t)));
            dc.DrawEllipse(Brushes.White, outline, p, radius, radius * .92);
            if (i % 2 == 0 && t > .45) {
                var star = center + direction * (size * .49);
                double r = 7 * Math.Sin((t - .45) * Math.PI / .55);
                dc.DrawLine(minus, star - new Vector(r, 0), star + new Vector(r, 0));
                dc.DrawLine(minus, star - new Vector(0, r), star + new Vector(0, r));
            }
        }
    }
}
