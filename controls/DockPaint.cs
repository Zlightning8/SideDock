using System.Buffers;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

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
        Border = Paint(0xbcffffff), TagBrush = Paint(0xf3202b40),
        Coral = Paint(0xffcf433c), Bridge = Paint(0x01000000);
    static readonly SolidColorBrush Shade = Paint(0x26062242);
    internal static readonly Typeface Font = new(new FontFamily("Microsoft YaHei UI, Segoe UI"), FontStyles.Normal,
        FontWeights.SemiBold, FontStretches.Normal);
    internal static readonly Brush Glow = CreateGlow();
    // A frozen mask can be reused by every frame without keeping retired images alive.
    static readonly ConditionalWeakTable<ImageSource, ImageBrush> masks = new();
    static readonly ConditionalWeakTable<BitmapSource, BitmapSource> shadows = new();

    // PushOpacityMask can allocate a different GPU surface at every animated size.
    // Tint the native alpha channel once, keeping the same DIP offset and image scaling.
    internal static BitmapSource? ShadowBitmap(ImageSource icon)
    {
        if (icon is not BitmapSource { IsFrozen: true } source ||
            source.Format != PixelFormats.Pbgra32 || source.PixelWidth > 256 || source.PixelHeight > 256)
            return null;
        return shadows.GetValue(source, static bitmap => {
            int w = bitmap.PixelWidth, h = bitmap.PixelHeight;
            int length = checked(w * h * 4);
            var pixels = ArrayPool<byte>.Shared.Rent(length);
            try {
                bitmap.CopyPixels(pixels, w * 4, 0);
                var color = Shade.Color;
                for (int i = 0; i < length; i += 4) {
                    int a = (pixels[i + 3] * color.A + 127) / 255;
                    pixels[i] = (byte)((color.B * a + 127) / 255);
                    pixels[i + 1] = (byte)((color.G * a + 127) / 255);
                    pixels[i + 2] = (byte)((color.R * a + 127) / 255);
                    pixels[i + 3] = (byte)a;
                }
                var result = BitmapSource.Create(w, h, 96, 96, PixelFormats.Pbgra32, null, pixels, w * 4);
                result.Freeze();
                return result;
            } finally { ArrayPool<byte>.Shared.Return(pixels); }
        });
    }

    internal static ImageBrush ShadowMask(ImageSource icon)
    {
        if (!icon.IsFrozen) return new ImageBrush(icon);
        return masks.GetValue(icon, static source => {
            var mask = new ImageBrush(source);
            mask.Freeze();
            return mask;
        });
    }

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
            if (ShadowBitmap(icon) is { } bitmap) dc.DrawImage(bitmap, shadow);
            else {
                dc.PushOpacityMask(ShadowMask(icon));
                dc.DrawRectangle(Shade, null, shadow);
                dc.Pop();
            }
            dc.DrawImage(icon, box);
        } else {
            box.Inflate(-1, -1);
            dc.DrawRoundedRectangle(Paint(0xff4579ae), new Pen(Border, 1), box, 10, 10);
            var glyph = new FormattedText(StringInfo.GetNextTextElement(entry.Name), CultureInfo.CurrentUICulture, FlowDirection.LeftToRight, Font, box.Width * .48, Brushes.White, pixelsPerDip);
            dc.DrawText(glyph, new(box.X + (box.Width - glyph.Width) / 2, box.Y + (box.Height - glyph.Height) / 2));
        }
    }
}
