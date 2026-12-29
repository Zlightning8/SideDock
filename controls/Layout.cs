using System;
using System.Collections.Generic;
using System.Windows;

namespace SideDock.Controls;

internal readonly record struct Cell(int Index, Point Center, DockAppearance Style)
{
    public Rect IconBox(double zoom)
    {
        double size = Style.IconSize + Style.Zoom * zoom;
        return new(Center.X - size / 2, Center.Y - size / 2, size, size);
    }
}

internal sealed class Layout
{
    internal DockAppearance Style = DockAppearance.Default;
    internal double Step => Style.Step;
    double Padding => Style.Padding;
    internal const double LabelSpace = 265;
    internal int Rows, Columns, Capacity, First, Pages, Count;
    internal double Width, Height;
    internal Rect Panel;
    internal readonly List<Cell> Cells = [];
    internal int Page => First / Capacity;

    internal void Measure(int total, double screenWidth, double screenHeight, int page)
    {
        double verticalMargin = 2 * Padding + 34;
        double horizontalMargin = Math.Max(80, 2 * Padding + 12);
        int limit = Math.Max(1, (int)Math.Floor((screenHeight - verticalMargin) / Step));
        int maxColumns = Math.Max(1, (int)((screenWidth - LabelSpace - horizontalMargin) / Step));
        Capacity = maxColumns * limit;
        Pages = Math.Max(1, (total + Capacity - 1) / Capacity);
        First = Math.Clamp(page, 0, Pages - 1) * Capacity;
        Count = total - First;
        Count = Math.Min(Count, Capacity);
        Rows = Math.Clamp(Count, 1, limit);
        Columns = Math.Max(1, (Count + Rows - 1) / Rows);
        Width = Math.Min(screenWidth, LabelSpace + Math.Max(260, Step * (Pages > 1 ? maxColumns : Columns) + horizontalMargin));
        Height = Math.Min(screenHeight, Count == 0 ? 128 : Step * (Pages > 1 ? limit : Rows) + verticalMargin);
    }

    // Geometry changes only on layout, never during the hover animation.
    internal void Arrange()
    {
        Cells.Clear();
        if (Count == 0) {
            Panel = new(Width - 251, Height / 2 - 45, 248, 90);
            return;
        }
        double w = Columns * Step + 2 * Padding;
        double h = Rows * Step + 2 * Padding;
        Panel = new(Width - w - 3, (Height - h) / 2, w, h);
        for (int i = 0; i < Count; i++) {
            double cx = Panel.Right - Padding - (i / Rows + .5) * Step;
            double cy = Panel.Top + Padding + (i % Rows + .5) * Step;
            Cells.Add(new(First + i, new Point(cx, cy), Style));
        }
    }

    internal bool Inside(Point p, double buffer = 0) =>
        p.X >= Panel.Left - buffer && p.X <= Width + buffer &&
        p.Y >= Panel.Top - buffer && p.Y <= Panel.Bottom + buffer;

    internal int Hit(Point p, int active = -1)
    {
        if (!Inside(p)) return -1;
        // Keep the current selection across tiny reversals at a slot boundary.
        if (active >= First && active < First + Count) {
            var delta = p - Cells[active - First].Center;
            if (Math.Max(Math.Abs(delta.X), Math.Abs(delta.Y)) <= Step / 2 + Math.Min(5, Step * .1)) return active;
        }
        int col = (int)Math.Floor((Panel.Right - Padding - p.X) / Step);
        int row = (int)Math.Floor((p.Y - Panel.Top - Padding) / Step);
        int i = col * Rows + row;
        return col >= 0 && row >= 0 && row < Rows && i < Count ? First + i : -1;
    }

    internal double Lens(int localIndex, int hover)
    {
        if (hover < First || hover >= First + Count || (hover - First) / Rows != localIndex / Rows) return 0;
        return Math.Abs(hover - First - localIndex) switch { 0 => 1, 1 => .2, 2 => .05, _ => 0 };
    }
}
