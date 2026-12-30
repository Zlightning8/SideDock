using System;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace SideDock;

// Stable identifiers travel with exported lists, without installing any image files.
internal sealed class FolderIcons(string id, string name, string top, string bottom)
{
    internal string Key => "sidedock:folder/" + id;
    internal string Name => Tr(name);
    readonly Lazy<BitmapSource> image = new(() => Draw(
        (Color)ColorConverter.ConvertFromString(top), (Color)ColorConverter.ConvertFromString(bottom)));
    internal BitmapSource Image => image.Value;

    internal static readonly FolderIcons[] Palette = [
        new("blue", "Blue", "#74D7FF", "#2675EA"),
        new("teal", "Teal", "#69E5D4", "#08968E"),
        new("green", "Green", "#B2EA83", "#40A33E"),
        new("amber", "Amber", "#FFE48C", "#F39B1F"),
        new("coral", "Coral", "#FFAD90", "#E84948"),
        new("rose", "Rose", "#FFACD7", "#DB428D"),
        new("purple", "Purple", "#C4ADFF", "#784AE0")
    ];
    internal static FolderIcons? Find(string? key) => Palette.FirstOrDefault(p => p.Key == key);

    static BitmapSource Draw(Color top, Color bottom)
    {
        var visual = new DrawingVisual();
        using (var dc = visual.RenderOpen()) {
            var dark = Color.Multiply(bottom, .72f);
            dark.A = 255;
            dc.DrawGeometry(new LinearGradientBrush(bottom, dark, 90), null, Geometry.Parse(
                "M8,57 Q8,34 31,34 H88 C107,34 111,60 131,60 H225 Q248,60 248,83 V194 Q248,218 224,218 H32 Q8,218 8,194 Z"));
            dc.DrawRoundedRectangle(Brushes.WhiteSmoke, null, new Rect(24, 78, 208, 89), 10, 10);
            dc.DrawRoundedRectangle(new SolidColorBrush(dark), null, new Rect(5, 102, 246, 122), 23, 23);
            dc.DrawRoundedRectangle(new LinearGradientBrush(top, bottom, 90),
                new Pen(new SolidColorBrush(Color.FromArgb(85, 255, 255, 255)), 2),
                new Rect(5, 98, 246, 123), 23, 23);
        }
        var bitmap = new RenderTargetBitmap(256, 256, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(visual);
        bitmap.Freeze();
        return bitmap;
    }
}
