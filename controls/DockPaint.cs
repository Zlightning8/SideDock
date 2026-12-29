using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace SideDock.Controls;

internal static class DockPaint
{
    internal static SolidColorBrush Paint(uint argb)
    {
        var b = new SolidColorBrush(Color.FromArgb((byte)(argb >> 24), (byte)(argb >> 16), (byte)(argb >> 8), (byte)argb));
        b.Freeze();
        return b;
    }
    internal static readonly Brush Ink = Paint(0xff162940), Blue = Paint(0xff0878e3), Mist = Paint(0x28ffffff),
        Border = Paint(0xbcffffff), Shade = Paint(0x26062242), TagBrush = Paint(0xf3202b40),
        Coral = Paint(0xffcf433c), Bridge = Paint(0x01000000);
    internal static readonly Typeface Font = new(new FontFamily("Microsoft YaHei UI, Segoe UI"), FontStyles.Normal,
        FontWeights.SemiBold, FontStretches.Normal);
    internal static readonly Brush Glow = CreateGlow();

    static Brush CreateGlow()
    {
        var glow = new RadialGradientBrush(Color.FromArgb(155, 255, 255, 255), Colors.Transparent);
        glow.Freeze();
        return glow;
    }

    internal static void DrawIcon(DrawingContext dc, Entry entry, Rect box, ImageSource? icon, double pixelsPerDip)
    {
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
            var glyph = new FormattedText(StringInfo.GetNextTextElement(entry.Name), CultureInfo.CurrentUICulture, FlowDirection.LeftToRight, Font, box.Width * .48, Brushes.White, pixelsPerDip);
            dc.DrawText(glyph, new(box.X + (box.Width - glyph.Width) / 2, box.Y + (box.Height - glyph.Height) / 2));
        }
    }
}
