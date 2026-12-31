using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using static SideDock.Controls.DockPaint;

namespace SideDock.Controls;

public sealed partial class QuickDock
{
    // Standalone hosts may override the same resources without depending on the desktop app.
    string Label(string key, string fallback) => TryFindResource("Ui." + key) as string ?? fallback;

    FormattedText Text(string text, double size, Brush color, double width = 238) =>
        new(text, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight, Font, size, color,
            VisualTreeHelper.GetDpi(this).PixelsPerDip) {
            MaxTextWidth = Math.Max(1, width), MaxLineCount = 1, Trimming = TextTrimming.CharacterEllipsis
        };

    void Glass(DrawingContext dc, Rect panel)
    {
        dc.DrawRectangle(Bridge, null, layout.Surface);
        // Keep the skin's outer edge against the monitor. Content stays upright.
        if (Skin != null && Appearance.Edge != DockEdge.Right) {
            Matrix transform = Appearance.Edge switch {
                DockEdge.Top => new(0, -1, 1, 0, panel.Left, panel.Bottom),
                DockEdge.Bottom => new(0, 1, -1, 0, panel.Right, panel.Top),
                _ => new(-1, 0, 0, 1, panel.Right, panel.Top)
            };
            dc.PushTransform(new MatrixTransform(transform));
            DockGlass.Draw(dc, Appearance.Horizontal ? new(0, 0, panel.Height, panel.Width) :
                new(0, 0, panel.Width, panel.Height), Appearance, Skin);
            dc.Pop();
        } else DockGlass.Draw(dc, panel, Appearance, Skin);
        if (layout.Count == 0) dc.DrawRoundedRectangle(Paint(0xd9f4faff), null, panel, 10, 10);
        if (incoming) dc.DrawRoundedRectangle(null, new Pen(Blue, 2), panel, 10, 10);
    }

    // One drawing per visible item, plus the removal and page hints. Only the position animates.
    readonly Dictionary<int, (string Text, double Dpi, double Width, DrawingGroup Drawing)> hints = [];

    void Hint(DrawingContext dc, string text, Point center, bool remove = false, bool pager = false)
    {
        var panel = layout.Panel;
        double space = Appearance.Edge switch {
            DockEdge.Right => panel.Left, DockEdge.Left => layout.Width - panel.Right, _ => layout.Width
        };
        int key = remove ? -2 : pager ? -1 : hover;
        double dpi = VisualTreeHelper.GetDpi(this).PixelsPerDip;
        if (!hints.TryGetValue(key, out var hint) || hint.Text != text || hint.Dpi != dpi) {
            var label = Text(text, 15, Brushes.White, Math.Min(238, space - 40));
            var drawing = new DrawingGroup();
            using (var ink = drawing.Open()) {
                ink.DrawRoundedRectangle(remove ? Coral : TagBrush, new Pen(Mist, 1),
                    new Rect(0, 0, label.Width + 24, 34), 9, 9);
                ink.DrawText(label, new Point(12, (34 - label.Height) / 2));
            }
            drawing.Freeze();
            hints[key] = hint = (text, dpi, label.Width + 24, drawing);
        }
        double width = hint.Width;
        double gap = pager ? 54 : 12;
        double x = Math.Clamp(center.X - width / 2, 1, Math.Max(1, layout.Width - width - 1));
        double y = Math.Clamp(center.Y - 17, 1, Math.Max(1, layout.Height - 35));
        var box = Appearance.Edge switch {
            DockEdge.Top => new Rect(x, panel.Bottom + gap, width, 34),
            DockEdge.Bottom => new Rect(x, panel.Top - gap - 34, width, 34),
            DockEdge.Left => new Rect(panel.Right + 12, y, width, 34),
            _ => new Rect(panel.Left - width - 12, y, width, 34)
        };
        dc.PushTransform(new TranslateTransform(box.Left, box.Top));
        dc.DrawDrawing(hint.Drawing);
        dc.Pop();
    }
    void Empty(DrawingContext dc, Rect p)
    {
        bool compact = p.Width < 248 || p.Height < 90;
        double size = Math.Min(48, Math.Min(p.Width, p.Height) - 8);
        var box = new Rect(p.X + (compact ? (p.Width - size) / 2 : (p.Width - 248) / 2 + 17),
            p.Y + (p.Height - size) / 2, size, size);
        dc.DrawRoundedRectangle(incoming ? Blue : Paint(0x1a007aff), null, box, 14, 14);
        var pen = new Pen(incoming ? Brushes.White : Blue, 2.6) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
        double x = box.X + size / 2, y = box.Y + size / 2, arm = size * 10 / 48;
        dc.DrawLine(pen, new(x - arm, y), new(x + arm, y));
        dc.DrawLine(pen, new(x, y - arm), new(x, y + arm));
        if (compact) return;
        var title = incoming ? Label("AddDrop", "松开即可添加") : Label("AddShortcut", "添加快捷方式");
        var hint = incoming ? Label("KeepFiles", "原文件会保留在原处") : Label("AddHint", "拖入应用，或点此选择");
        dc.DrawText(Text(title, 17, Ink, 162), new(box.Right + 14, y - 25));
        dc.DrawText(Text(hint, 13, Paint(0xff465a71), 162), new(box.Right + 14, y + 4));
    }

    static readonly Brush CaptionShadow = Paint(0x50000000);
    DrawingGroup CreateCaption(string name)
    {
        var text = new FormattedText(name, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight,
            new Typeface("Microsoft YaHei UI, Segoe UI"), 12, CaptionShadow, null,
            TextFormattingMode.Display, VisualTreeHelper.GetDpi(this).PixelsPerDip) {
            MaxLineCount = 1,
            Trimming = TextTrimming.CharacterEllipsis
        };
        if (text.Width > layout.CaptionMaxWidth) text.SetFontSize(11);
        text.MaxTextWidth = layout.CaptionMaxWidth;
        // Record the shadow once so hovering only redraws the cached caption.
        var caption = new DrawingGroup();
        using (var dc = caption.Open()) {
            double x = -text.Width / 2, y = -text.Height / 2;
            for (int dx = -1; dx <= 1; dx++)
                for (int dy = -1; dy <= 1; dy++)
                    dc.DrawText(text, new(x + dx, y + dy + .5));
            text.SetForegroundBrush(Brushes.White);
            dc.DrawText(text, new(x, y));
        }
        caption.Freeze();
        return caption;
    }

    protected override void OnRender(DrawingContext dc)
    {
        if (dirty || layout.Panel.IsEmpty || layout.Panel.Width <= 0) return;
        var panel = layout.Panel;
        Glass(dc, panel);
        if (layout.Count == 0) { Empty(dc, panel); return; }
        int focus = FocusIndex;
        for (int n = 0; n <= layout.Count; n++) {
            int local = n == layout.Count ? focus - layout.First : n;
            if (local < 0 || local >= layout.Count || (n < layout.Count && layout.First + local == focus)) continue;
            var cell = layout.Cells[local];
            int i = cell.Index;
            if (i >= Items.Count) continue;
            double zoom = cell.Zoom;
            var box = cell.IconBox(zoom);
            if (zoom > 0 && !dragging) {
                dc.PushOpacity(zoom);
                double radius = box.Width / 2 + 3;
                dc.DrawEllipse(Glow, null, new Point(cell.Center.X, box.Top + box.Height / 2), radius, radius);
                dc.Pop();
            }
            if (i == pressed && !dragging) box.Inflate(-3,-3);
            if (bouncing == i) {
                double t = Math.Clamp((clock.ElapsedMilliseconds - bounceStart) / 440d, 0, 1);
                double amount = 13 * Math.Abs(Math.Sin(t * Math.PI * 2)) * (1 - t);
                if (Appearance.Horizontal) {
                    if (cell.Captioned) amount = Math.Min(amount, (cell.RowHeight - box.Height * (1 + Cell.CaptionHeight / Appearance.IconSize)) / 2);
                    box.Y += Appearance.Edge == DockEdge.Top ? amount : -amount;
                }
                else box.X += Appearance.Edge == DockEdge.Left ? amount : -amount;
            }
            if (dragging && i == pressed) dc.PushOpacity(.26);
            if (captions.TryGetValue(i, out var caption)) {
                dc.PushTransform(new MatrixTransform(cell.CaptionTransform(box)));
                dc.DrawDrawing(caption);
                dc.Pop();
            }
            DrawIcon(dc, Items[i], box, IconProvider?.Invoke(Items[i]), VisualTreeHelper.GetDpi(this).PixelsPerDip);
            if (dragging && i == pressed) dc.Pop();
            if (incoming && (i == insertion || (i == Items.Count - 1 && insertion == Items.Count))) {
                var p = i == insertion ? cell.Bounds.TopLeft : cell.Bounds.BottomRight;
                double line = Appearance.IconSize;
                var marker = Appearance.Horizontal ? new Rect(p.X - 1.5, cell.Center.Y - line / 2, 3, line)
                    : new Rect(cell.Center.X - line / 2, p.Y - 1.5, line, 3);
                dc.DrawRoundedRectangle(Blue, null, marker, 1.5, 1.5);
            }
        }

        if (dragging && pressed >= 0 && pressed < Items.Count) {
            bool remove = !layout.Inside(pointer, 10);
            int target = layout.Hit(pointer);
            if (target >= 0) dc.DrawRoundedRectangle(Mist, new Pen(Blue, 2), layout.Cells[target-layout.First].IconBox(0), 10, 10);
            double drag = Appearance.IconSize + 6;
            if (!remove) DrawIcon(dc, Items[pressed], new Rect(pointer.X - drag / 2, pointer.Y - drag / 2, drag, drag), IconProvider?.Invoke(Items[pressed]), VisualTreeHelper.GetDpi(this).PixelsPerDip);
            else Hint(dc, Label("RemoveHint", "松开移除快捷方式"), layout.Cells[pressed - layout.First].Center, true);
        } else if (!SuppressHint && !incoming && hover >= layout.First && hover < layout.First + layout.Count && hover < Items.Count)
            Hint(dc, Items[hover].Name, layout.Cells[hover - layout.First].Center);
        if (layout.Pages > 1)
            Hint(dc, $"{Label("ScrollHint", "滚轮翻页")}   {page + 1} / {layout.Pages}", new(layout.Width / 2, panel.Bottom + 29), pager: true);
    }
}
