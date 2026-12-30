using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using static SideDock.Controls.DockPaint;

namespace SideDock.Controls;

/// <summary>Shared glass for the dock and folder panels, with an optional host-supplied skin.</summary>
public sealed class DockGlass : FrameworkElement
{
    static readonly Brush[] shadowLayers = [
        Paint(0x0b000916), Paint(0x0a000916), Paint(0x08000916), Paint(0x07000916),
        Paint(0x05000916), Paint(0x04000916), Paint(0x03000916), Paint(0x02000916)
    ];
    static readonly Brush frame = Paint(0xffb0bcc7), glass = Paint(0xfff2f8ff);
    static readonly Pen highlight = new(Border, 1);
    DockAppearance style = DockAppearance.Default;
    ImageSource? image;

    public void Configure(DockAppearance appearance, ImageSource? skin)
    {
        style = appearance.Normalize();
        image = skin;
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext dc)
    {
        if (ActualWidth < 24 || ActualHeight < 24) return;
        var panel = new Rect(RenderSize);
        dc.DrawRectangle(Bridge, null, panel);
        Draw(dc, panel, style, image);
    }

    internal static void Draw(DrawingContext dc, Rect panel, DockAppearance appearance, ImageSource? skin)
    {
        dc.PushOpacity(1 - appearance.Transparency / 100d);
        // Slice a custom bitmap so that the corners retain their original radius.
        if (skin is BitmapSource bitmap && bitmap.PixelWidth > 46 && bitmap.PixelHeight > 46) {
            // Skin pixels may themselves be translucent, including along slice seams.
            dc.DrawRoundedRectangle(glass, null, panel, 10, 10);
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
            // Keep the soft edge inside the same opacity group as the glass.
            // Concentric contours avoid a bitmap blur on long, high-DPI docks.
            for (int i = shadowLayers.Length; i > 0; i--)
                dc.DrawRoundedRectangle(shadowLayers[i - 1], null, Rect.Inflate(panel, i, i), 10 + i, 10 + i);
            dc.DrawRoundedRectangle(frame, null, panel, 10, 10);
            dc.DrawRoundedRectangle(glass, null, Rect.Inflate(panel, -2, -2), 8, 8);
        }
        dc.DrawRoundedRectangle(Mist, highlight, panel, 10, 10);
        dc.Pop();
    }
}
