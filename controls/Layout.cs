using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;

namespace SideDock.Controls;

internal readonly record struct Cell(int Index, Rect Box)
{
    public Point Center => new(Box.X + Box.Width / 2, Box.Y + Box.Height / 2);
}

internal sealed class Layout
{
    internal const double Step = 60, Padding = 6, Icon = 50, Zoom = 30;
    internal const double LabelSpace = 265;
    internal int Rows, Columns, Capacity, First, Pages, Count;
    internal double Width, Height;
    internal Rect Panel;
    internal readonly List<Cell> Cells = [];
    internal int Page => First / Capacity;

    internal void Measure(int total, double screenWidth, double screenHeight, int page)
    {
        int limit = Math.Max(1, (int)Math.Floor((screenHeight - 156) / Step));
        int maxColumns = Math.Max(1, (int)((screenWidth - LabelSpace - 80) / Step));
        Capacity = maxColumns * limit;
        Pages = Math.Max(1, (total + Capacity - 1) / Capacity);
        First = Math.Clamp(page, 0, Pages - 1) * Capacity;
        Count = total - First;
        Count = Math.Min(Count, Capacity);
        Rows = Math.Clamp(Count, 1, limit);
        Columns = Math.Max(1, (Count + Rows - 1) / Rows);
        Width = Math.Min(screenWidth, LabelSpace + Math.Max(260, Step * (Pages > 1 ? maxColumns : Columns) + 80));
        Height = Math.Min(screenHeight, Step * (Pages > 1 ? limit : Rows) + 156);
    }

    internal void Arrange(double[] zooms)
    {
        Cells.Clear();
        if (Count == 0) {
            Panel = new(Width - 251, Height / 2 - 45, 248, 90);
            return;
        }
        double[] extra = new double[Columns], tall = new double[Columns];
        for (int i = 0; i < Count; i++) {
            int col = i / Rows;
            extra[col] = Math.Max(extra[col], Zoom * zooms[i]);
            tall[col] += Zoom * zooms[i];
        }
        double w = Columns * Step + extra.Sum() + 2 * Padding;
        double h = Rows * Step + 2 * Padding + tall.Max();
        Panel = new(Width - w - 3, (Height - h) / 2, w, h);
        double x = Panel.Right - Padding;
        for (int col = 0; col < Columns; col++) {
            double cx = x - (Step + extra[col]) / 2;
            double y = (Height - Rows * Step - tall[col]) / 2;
            for (int i = col * Rows; i < Math.Min(Count, (col + 1) * Rows); i++) {
                double size = Icon + Zoom * zooms[i];
                Cells.Add(new(First + i, new Rect(cx - size / 2, y + (Step - Icon) / 2, size, size)));
                y += size + Step - Icon;
            }
            x -= Step + extra[col];
        }
    }

    internal bool Inside(Point p, double buffer = 0) =>
        p.X >= Panel.Left - buffer && p.X <= Width + buffer &&
        p.Y >= Panel.Top - buffer && p.Y <= Panel.Bottom + buffer;

    internal int Hit(Point p)
    {
        if (!Inside(p)) return -1;
        foreach (var cell in Cells) {
            var box = cell.Box;
            box.Inflate(6, 5);
            if (box.Contains(p)) return cell.Index;
        }
        return -1;
    }

    internal double Lens(int localIndex, int hover)
    {
        if (hover < First || hover >= First + Count || (hover - First) / Rows != localIndex / Rows) return 0;
        return Math.Abs(hover - First - localIndex) switch { 0 => 1, 1 => .54, 2 => .14, _ => 0 };
    }
}
