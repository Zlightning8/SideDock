using System;
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using static SideDock.Controls.DockPaint;

namespace SideDock.Controls;

public sealed partial class QuickDock
{
    FormattedText Text(string text, double size, Brush color, double width = 238) =>
        new(text, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight, Font, size, color,
            VisualTreeHelper.GetDpi(this).PixelsPerDip) {
            MaxTextWidth = Math.Max(1, width), MaxLineCount = 1, Trimming = TextTrimming.CharacterEllipsis
        };

    void Glass(DrawingContext dc, Rect panel)
    {
        var pad = panel;
        pad.Width += 3;
        dc.DrawRectangle(Bridge, null, pad);
        DockGlass.Draw(dc, panel, Appearance, Skin);
        if (layout.Count == 0) dc.DrawRoundedRectangle(Paint(0xd9f4faff), null, panel, 10, 10);
        if (incoming) dc.DrawRoundedRectangle(null, new Pen(Blue, 2), panel, 10, 10);
    }

    void Hint(DrawingContext dc, string text, double y, bool remove = false)
    {
        var label = Text(text, 15, Brushes.White, Math.Min(238, layout.Panel.Left - 40));
        var box = new Rect(layout.Panel.Left - label.Width - 36, Math.Clamp(y - 17, 1, Math.Max(1, layout.Height - 35)),
            label.Width + 24, 34);
        dc.DrawRoundedRectangle(remove ? Coral : TagBrush, new Pen(Mist, 1), box, 9, 9);
        dc.DrawText(label, new Point(box.Left + 12, box.Top + (box.Height - label.Height) / 2));
    }
    void Empty(DrawingContext dc, Rect p)
    {
        var box = new Rect(p.X + 17, p.Y + 21, 48, 48);
        dc.DrawRoundedRectangle(incoming ? Blue : Paint(0x1a007aff), null, box, 14, 14);
        var pen = new Pen(incoming ? Brushes.White : Blue, 2.6) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
        dc.DrawLine(pen, new(box.X + 14, box.Y + 24), new(box.X + 34, box.Y + 24));
        dc.DrawLine(pen, new(box.X + 24, box.Y + 14), new(box.X + 24, box.Y + 34));
        dc.DrawText(Text(incoming ? "松开即可添加" : "添加快捷方式", 17, Ink), new(p.X + 79, p.Y + 20));
        dc.DrawText(Text(incoming ? "原文件会保留在原处" : "拖入应用，或点此选择", 13, Paint(0xff465a71)), new(p.X + 79, p.Y + 49));
    }

    protected override void OnRender(DrawingContext dc)
    {
        if (dirty || layout.Panel.IsEmpty || layout.Panel.Width <= 0) return;
        var panel = layout.Panel;
        Glass(dc, panel);
        if (layout.Count == 0) { Empty(dc, panel); return; }
        // With narrow spacing the magnified icon can extend over its neighbours.
        // Always paint it last without shifting the grid or moving hit targets.
        bool simulate = preview && hover < 0;
        int focus = simulate ? layout.First + Math.Min(layout.Rows - 1, 1) : hover;
        for (int n = 0; n <= layout.Count; n++) {
            int local = n == layout.Count ? focus - layout.First : n;
            if (local < 0 || local >= layout.Count || (n < layout.Count && layout.First + local == focus)) continue;
            var cell = layout.Cells[local];
            int i = cell.Index;
            if (i >= Items.Count) continue;
            double zoom = simulate ? layout.Lens(local, focus) : zooms[local];
            var box = cell.IconBox(zoom);
            if (zoom > 0 && !dragging) {
                dc.PushOpacity(zoom);
                double radius = box.Width / 2 + 3;
                dc.DrawEllipse(Glow, null, cell.Center, radius, radius);
                dc.Pop();
            }
            if (i == pressed && !dragging) box.Inflate(-3,-3);
            if (bouncing == i) {
                double t = Math.Clamp((clock.ElapsedMilliseconds - bounceStart) / 440d, 0, 1);
                box.X -= 13 * Math.Abs(Math.Sin(t * Math.PI * 2)) * (1 - t);
            }
            if (dragging && i == pressed) dc.PushOpacity(.26);
            DrawIcon(dc, Items[i], box, IconProvider?.Invoke(Items[i]), VisualTreeHelper.GetDpi(this).PixelsPerDip);
            if (dragging && i == pressed) dc.Pop();
            if (incoming && (i == insertion || (i == Items.Count - 1 && insertion == Items.Count))) {
                double y = cell.Center.Y + (i == insertion ? -.5 : .5) * layout.Step;
                double line = Appearance.IconSize;
                dc.DrawRoundedRectangle(Blue, null, new Rect(cell.Center.X - line / 2, y - 1.5, line, 3), 1.5, 1.5);
            }
        }

        if (dragging && pressed >= 0 && pressed < Items.Count) {
            bool remove = !layout.Inside(pointer, 10);
            int target = layout.Hit(pointer);
            if (target >= 0) dc.DrawRoundedRectangle(Mist, new Pen(Blue, 2), layout.Cells[target-layout.First].IconBox(0), 10, 10);
            double drag = Appearance.IconSize + 6;
            if (!remove) DrawIcon(dc, Items[pressed], new Rect(pointer.X - drag / 2, pointer.Y - drag / 2, drag, drag), IconProvider?.Invoke(Items[pressed]), VisualTreeHelper.GetDpi(this).PixelsPerDip);
            else Hint(dc, "松开移除快捷方式", layout.Cells[pressed - layout.First].Center.Y, true);
        } else if (!SuppressHint && !incoming && hover >= layout.First && hover < layout.First + layout.Count && hover < Items.Count)
            Hint(dc, Items[hover].Name, layout.Cells[hover - layout.First].Center.Y);
        if (layout.Pages > 1)
            Hint(dc, $"滚轮翻页   {page + 1} / {layout.Pages}", panel.Bottom + 29);
    }
}
