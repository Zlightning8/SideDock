using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;

namespace SideDock.Controls;

internal readonly record struct Cell(int Index, Point Center, DockAppearance Style)
{
    internal Rect Bounds { get; init; }
    internal const double CaptionOffset = 8;
    internal const double CaptionHeight = 16;
    internal bool Captioned { get; init; }
    internal double Zoom { get; init; }
    internal double RowHeight { get; init; }
    internal double ScaleLimit { get; init; } = double.PositiveInfinity;
    bool HorizontalFolder => Captioned && Style.Horizontal;
    double ScaleAt(double zoom)
    {
        double hover = Math.Min(Style.HoverScale, ScaleLimit);
        if (!HorizontalFolder) return 1 + (hover - 1) * zoom;
        // Fit the icon and its caption as one unit, preserving the full resting size when possible.
        double heightLimit = (RowHeight - 4) / (Style.IconSize + CaptionHeight);
        // A full row shares both end margins between the focused folder and its neighbours.
        double width = Math.Max(Style.IconSize, Style.HorizontalCaptionWidth);
        double widthLimit = 1 + (2 * Style.Padding - 4) / (DockAppearance.LensWeight * width);
        double limit = Math.Min(heightLimit, widthLimit);
        double start = Math.Min(1, limit);
        return start + (Math.Min(hover, limit) - start) * zoom;
    }
    internal double Above => (HorizontalFolder ? Math.Max(Style.IconSize, Style.HorizontalCaptionWidth) : Style.IconSize) * ScaleAt(Zoom) / 2;
    internal double Below => Above + (Captioned && !Style.Horizontal ? CaptionHeight * ScaleAt(Zoom) : 0);
    internal Cell At(double y) => this with { Center = new(Center.X, y) };

    internal Cell Blend(Cell target, double t)
    {
        if (t >= 1) return target;
        double Mix(double a, double b) => a + (b - a) * t;
        return At(Mix(Center.Y, target.Center.Y)) with {
            Zoom = Mix(Zoom, target.Zoom),
            Bounds = new Rect(Bounds.X, Mix(Bounds.Y, target.Bounds.Y), Bounds.Width, Mix(Bounds.Height, target.Bounds.Height))
        };
    }

    internal Matrix CaptionTransform(Rect icon)
    {
        double scale = icon.Width / Style.IconSize;
        return new(scale, 0, 0, scale, icon.Left + icon.Width / 2, icon.Bottom + CaptionOffset * scale);
    }

    public Rect IconBox(double zoom)
    {
        double scale = ScaleAt(zoom);
        double size = Style.IconSize * scale;
        double offset = HorizontalFolder ? CaptionOffset * scale : 0;
        return new(Center.X - size / 2, Center.Y - size / 2 - offset, size, size);
    }
}

internal sealed class Layout
{
    internal DockAppearance Style = DockAppearance.Default;
    internal double Step => Style.Step;
    double Padding => Style.Padding;
    internal double CaptionMaxWidth => Style.Horizontal ? Style.HorizontalCaptionWidth
        : Math.Floor((Columns == 1 ? Panel.Width - 2 : Step - 4) / Style.HoverScale);
    internal const double LabelSpace = 265;
    internal int Rows, Columns, First, Pages, Count, Page;
    int firstColumn;
    internal double Width, Height;
    internal Rect Panel;
    internal readonly List<Cell> Cells = [];
    Cell[] rest = [], from = [], to = [];
    readonly List<int> starts = [];
    double contentHeight, verticalPadding, laneSize, panelDepth, panelLength;
    Rect logicalPanel;
    bool Near => Style.Edge is DockEdge.Left or DockEdge.Top;
    // Pack and animate along logical Y. Only transpose geometry, never icons or lettering.
    Rect Orient(Rect r) => Style.Horizontal ? new(r.Y, r.X, r.Height, r.Width) : r;
    Cell Orient(Cell c) => Style.Horizontal ? c with { Center = new(c.Center.Y, c.Center.X), Bounds = Orient(c.Bounds) } : c;
    Func<int, bool>? hasCaption;
    double Gap => Math.Min(3, Style.Spacing / 3d);
    double CaptionExtra => Style.Horizontal ? 0 : Cell.CaptionHeight;
    double SlotHeight(int index) => Step + (hasCaption?.Invoke(index) == true ? CaptionExtra : 0);

    // Reserve space once at the column ends, even at maximum zoom and zero spacing.
    double EndPadding(bool withCaptions)
    {
        double growth = (Style.IconSize + (withCaptions ? CaptionExtra : 0)) * (Style.HoverScale - 1);
        double extra = growth - Style.Spacing;
        for (int distance = 1; DockAppearance.HoverWeight(distance) > 0; distance++)
            extra += 2 * Math.Max(0, growth * DockAppearance.HoverWeight(distance) - Style.Spacing + Gap);
        return Math.Max(Padding, Math.Ceiling(extra / 2) + 2);
    }

    internal void Measure(int total, double screenWidth, double screenHeight, int page,
        Func<int, bool>? captioned = null)
    {
        hasCaption = captioned;
        if (Style.Horizontal) (screenWidth, screenHeight) = (screenHeight, screenWidth);
        verticalPadding = EndPadding(captioned != null);
        double verticalMargin = 2 * verticalPadding + 34;
        double horizontalMargin = Math.Max(80, 2 * Padding + 12);
        double hintSpace = Style.Horizontal ? 96 : LabelSpace;
        double capacity = screenHeight - verticalMargin;
        double across = screenWidth - hintSpace - horizontalMargin;
        if (Style.ManualSize) {
            // The outer window also contains the skin margins and the floating hints.
            // Clamp only the rendered panel, keeping the saved request for larger displays.
            double minLength = Math.Max(Style.IconSize + Cell.CaptionHeight, Style.HorizontalCaptionWidth) + 4;
            panelLength = Math.Clamp(Style.PanelLength, minLength, Math.Max(minLength, screenHeight - 34));
            panelDepth = Math.Clamp(Style.PanelDepth, Style.IconSize + 4, Math.Max(Style.IconSize + 4, screenWidth - hintSpace - 3));
            capacity = panelLength - 2 * verticalPadding;
            across = panelDepth - 2 * Padding;
        }
        starts.Clear();
        starts.Add(0);
        double used = 0;
        contentHeight = 0;
        for (int i = 0; i < total; i++) {
            double height = SlotHeight(i);
            if (used > 0 && used + height > capacity) {
                starts.Add(i);
                used = 0;
            }
            used += height;
            contentHeight = Math.Max(contentHeight, used);
        }
        int columns = starts.Count;
        starts.Add(total);
        laneSize = Style.Horizontal && columns > 1 ? Math.Max(Step, Math.Ceiling(Style.IconSize * Style.HoverScale)) : Step;
        int maxColumns = Math.Max(1, (int)(across / laneSize));
        Pages = (columns + maxColumns - 1) / maxColumns;
        Page = Math.Clamp(page, 0, Pages - 1);
        firstColumn = Page * maxColumns;
        Columns = Math.Min(maxColumns, columns - firstColumn);
        First = starts[firstColumn];
        Count = starts[firstColumn + Columns] - First;
        Rows = starts[firstColumn + 1] - First;
        if (Style.ManualSize) {
            double length = Math.Min(screenHeight, Math.Max(Style.Horizontal ? 280 : 128, panelLength + 34));
            double thickness = Math.Min(screenWidth, panelDepth + 3 + hintSpace);
            (Width, Height) = Style.Horizontal ? (length, thickness) : (thickness, length);
            return;
        }
        double depth = laneSize * Math.Min(columns, maxColumns) + horizontalMargin;
        if (Style.Horizontal) {
            Width = Math.Min(screenHeight, Math.Max(280, contentHeight + verticalMargin));
            Height = Math.Min(screenWidth, hintSpace + (Count == 0 ? 110 : depth));
        } else {
            Width = Math.Min(screenWidth, hintSpace + Math.Max(260, depth));
            Height = Math.Min(screenHeight, Count == 0 ? 128 : contentHeight + verticalMargin);
        }
    }

    // Keep the panel, column breaks and resting positions fixed throughout the animation.
    internal void Arrange()
    {
        Cells.Clear();
        rest = from = to = [];
        if (Count == 0 && !Style.ManualSize) {
            Panel = Style.Edge switch {
                DockEdge.Top => new((Width - 248) / 2, 3, 248, 90),
                DockEdge.Bottom => new((Width - 248) / 2, Height - 93, 248, 90),
                DockEdge.Left => new(3, Height / 2 - 45, 248, 90),
                _ => new(Width - 251, Height / 2 - 45, 248, 90)
            };
            return;
        }
        double w = Style.ManualSize ? panelDepth : Columns * laneSize + 2 * Padding;
        double h = Style.ManualSize ? panelLength : contentHeight + 2 * verticalPadding;
        double depth = Style.Horizontal ? Height : Width;
        double length = Style.Horizontal ? Width : Height;
        logicalPanel = new(Near ? 3 : depth - w - 3, (length - h) / 2, w, h);
        Panel = Orient(logicalPanel);
        double inset = (w - Columns * laneSize) / 2;
        for (int col = 0; col < Columns; col++) {
            double left = logicalPanel.Left + inset + (Near ? col : Columns - 1 - col) * laneSize;
            int start = starts[firstColumn + col], end = starts[firstColumn + col + 1];
            bool single = Style.ManualSize && end == start + 1;
            double used = single && contentHeight > h ? SlotHeight(start) : contentHeight;
            double y = logicalPanel.Top + (h - used) / 2;
            for (int i = start; i < end; i++) {
                var bounds = new Rect(left, y, laneSize, SlotHeight(i));
                bool caption = hasCaption?.Invoke(i) == true;
                if (Columns == 1 && (caption || Style.Horizontal)) bounds.Inflate(inset, 0);
                // A small manual panel can fit a single icon but not its full magnification.
                double limit = (w - 4) / Style.IconSize;
                if (single) {
                    double span = caption && Style.Horizontal ? Math.Max(Style.IconSize, Style.HorizontalCaptionWidth)
                        : Style.IconSize + (caption ? CaptionExtra : 0);
                    limit = Math.Min(limit, (h - 4) / span);
                }
                Cells.Add(new(i, new Point(left + laneSize / 2, y + Step / 2), Style) {
                    Bounds = bounds, Captioned = caption, RowHeight = bounds.Width,
                    ScaleLimit = Style.ManualSize ? limit : double.PositiveInfinity
                });
                y = bounds.Bottom;
            }
        }
        rest = Cells.ToArray();
        if (Style.Horizontal)
            for (int i = 0; i < Count; i++) Cells[i] = Orient(rest[i]);
        from = new Cell[Count];
        to = new Cell[Count];
    }

    internal void StartHover(int index)
    {
        for (int i = 0; i < Cells.Count; i++) from[i] = Orient(Cells[i]);
        rest.CopyTo(to, 0);
        int focus = index - First;
        if (focus < 0 || focus >= rest.Length) return;
        int first = focus, last = focus;
        while (first > 0 && rest[first - 1].Center.X == rest[focus].Center.X) first--;
        while (last + 1 < rest.Length && rest[last + 1].Center.X == rest[focus].Center.X) last++;

        // Keep the hovered icon anchored unless an end of the column runs out of room.
        double top = logicalPanel.Top + 2, bottom = logicalPanel.Bottom - 2;
        for (int i = first; i <= last; i++) {
            to[i] = rest[i] with { Zoom = Lens(i, index) };
            double height = to[i].Above + to[i].Below;
            if (i < focus) top += height;
            if (i > focus) bottom -= height;
        }
        double free = bottom - top - to[focus].Above - to[focus].Below;
        double maxGap = Style.Horizontal && hasCaption != null ? Math.Min(Gap, Step - CaptionMaxWidth) : Gap;
        double gap = last > first ? Math.Clamp(free / (last - first), 0, maxGap) : 0;
        top += (focus - first) * gap;
        bottom -= (last - focus) * gap;
        double min = top + to[focus].Above, max = bottom - to[focus].Below;
        to[focus] = to[focus].At(Math.Clamp(to[focus].Center.Y, min, Math.Max(min, max)));
        for (int i = focus - 1; i >= first; i--) {
            double limit = to[i + 1].Center.Y - to[i + 1].Above - gap - to[i].Below;
            to[i] = to[i].At(Math.Min(to[i].Center.Y, limit));
        }
        for (int i = focus + 1; i <= last; i++) {
            double limit = to[i - 1].Center.Y + to[i - 1].Below + gap + to[i].Above;
            to[i] = to[i].At(Math.Max(to[i].Center.Y, limit));
        }

        // Share the free space between neighbours so clicks follow both icon and caption.
        double edge = Math.Min(rest[first].Bounds.Top, to[first].Center.Y - to[first].Above);
        for (int i = first; i <= last; i++) {
            double end = to[i].Center.Y + to[i].Below;
            double next = i == last ? Math.Max(rest[last].Bounds.Bottom, end)
                : (end + to[i + 1].Center.Y - to[i + 1].Above) / 2;
            var bounds = to[i].Bounds;
            to[i] = to[i] with { Bounds = new Rect(bounds.Left, edge, bounds.Width, next - edge) };
            edge = next;
        }
    }

    internal void Animate(double mix)
    {
        for (int i = 0; i < Cells.Count; i++) Cells[i] = Orient(from[i].Blend(to[i], mix));
    }

    internal Rect Surface {
        get {
            var r = Panel;
            if (Style.Edge == DockEdge.Left) r.X -= 3;
            if (Style.Edge == DockEdge.Top) r.Y -= 3;
            if (Style.Horizontal) r.Height += 3;
            else r.Width += 3;
            return r;
        }
    }

    internal bool Inside(Point p, double buffer = 0) => Rect.Inflate(Surface, buffer, buffer).Contains(p);

    internal int Hit(Point p, int active = -1)
    {
        if (!Inside(p)) return -1;
        // Keep the current selection across tiny reversals at a slot boundary.
        if (active >= First && active < First + Count) {
            var bounds = Cells[active - First].Bounds;
            double buffer = Math.Min(5, Step * .1);
            bounds.Inflate(buffer, buffer);
            if (bounds.Contains(p)) return active;
        }
        foreach (var cell in Cells) if (cell.Bounds.Contains(p)) return cell.Index;
        return -1;
    }

    internal double Lens(int localIndex, int hover)
    {
        if (hover < First || hover >= First + Count) return 0;
        if (rest[hover - First].Center.X != rest[localIndex].Center.X) return 0;
        return DockAppearance.HoverWeight(hover - First - localIndex);
    }
}
