using System;
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace SideDock.Controls;

public sealed partial class QuickDock
{
    static SolidColorBrush Paint(uint argb)
    {
        var b = new SolidColorBrush(Color.FromArgb((byte)(argb >> 24), (byte)(argb >> 16), (byte)(argb >> 8), (byte)argb));
        b.Freeze();
        return b;
    }
    static readonly Brush Ink = Paint(0xff162940), Blue = Paint(0xff0878e3), Mist = Paint(0x28ffffff),
        Border = Paint(0xbcffffff), Shade = Paint(0x26062242), TagBrush = Paint(0xf3202b40),
        Coral = Paint(0xffcf433c), Bridge = Paint(0x01000000);
    static readonly Typeface Font = new(new FontFamily("Microsoft YaHei UI, Segoe UI"), FontStyles.Normal,
        FontWeights.SemiBold, FontStretches.Normal);
    static readonly Brush Glow = CreateGlow();

    static Brush CreateGlow()
    {
        var glow = new RadialGradientBrush(Color.FromArgb(155, 255, 255, 255), Colors.Transparent);
        glow.Freeze();
        return glow;
    }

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
        dc.PushOpacity(1 - Appearance.Transparency / 100d);
        // Slice the rotated CrystalXP background so that the corners retain their original radius.
        if (Skin is BitmapSource bitmap && bitmap.PixelWidth > 46 && bitmap.PixelHeight > 46) {
            // Skin pixels may themselves be translucent, including along slice seams.
            dc.DrawRoundedRectangle(Paint(0xfff2f8ff), null, panel, 10, 10);
            double[] sx = [0, 20, bitmap.PixelWidth - 18, bitmap.PixelWidth];
            double[] sy = [0, 20, bitmap.PixelHeight - 20, bitmap.PixelHeight];
            double[] dx = [panel.Left - 10, panel.Left + 10, panel.Right - 5, panel.Right + 13];
            double[] dy = [panel.Top - 12, panel.Top + 8, panel.Bottom - 8, panel.Bottom + 12];
            for (int x = 0; x < 3; x++) for (int y = 0; y < 3; y++) {
                var brush = new ImageBrush(bitmap) {
                    ViewboxUnits = BrushMappingMode.RelativeToBoundingBox,
                    Viewbox = new Rect(sx[x] / bitmap.PixelWidth, sy[y] / bitmap.PixelHeight,
                        (sx[x+1]-sx[x]) / bitmap.PixelWidth, (sy[y+1]-sy[y]) / bitmap.PixelHeight)
                };
                dc.DrawRectangle(brush, null, new Rect(dx[x],dy[y],dx[x+1]-dx[x],dy[y+1]-dy[y]));
            }
        } else {
            var shadow = panel;
            shadow.Offset(-2, 3);
            dc.DrawRoundedRectangle(Shade, null, shadow, 12, 12);
            dc.DrawRoundedRectangle(Paint(0xfff2fbff), null, panel, 12, 12);
        }
        dc.DrawRoundedRectangle(Mist, new Pen(Border, 1), panel, 10, 10);
        dc.Pop();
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

    void DrawIcon(DrawingContext dc, Entry entry, Rect box)
    {
        var icon = IconProvider?.Invoke(entry);
        if (icon != null) {
            var shadow = box;
            shadow.Offset(-1, 3);
            dc.PushOpacityMask(new ImageBrush(icon));
            dc.DrawRectangle(Shade, null, shadow);
            dc.Pop();
            dc.DrawImage(icon, box);
        } else {
            box.Inflate(-1, -1);
            dc.DrawRoundedRectangle(Paint(0xff4579ae), new Pen(Border, 1), box, 10, 10);
            var glyph = Text(StringInfo.GetNextTextElement(entry.Name), box.Width * .48, Brushes.White);
            dc.DrawText(glyph, new(box.X + (box.Width - glyph.Width) / 2, box.Y + (box.Height - glyph.Height) / 2));
        }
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
            DrawIcon(dc, Items[i], box);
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
            if (!remove) DrawIcon(dc, Items[pressed], new Rect(pointer.X - drag / 2, pointer.Y - drag / 2, drag, drag));
            else Hint(dc, "松开移除快捷方式", layout.Cells[pressed - layout.First].Center.Y, true);
        } else if (!SuppressHint && !incoming && hover >= layout.First && hover < layout.First + layout.Count && hover < Items.Count)
            Hint(dc, Items[hover].Name, layout.Cells[hover - layout.First].Center.Y);
        if (layout.Pages > 1)
            Hint(dc, $"滚轮翻页   {page + 1} / {layout.Pages}", panel.Bottom + 29);
    }
}
