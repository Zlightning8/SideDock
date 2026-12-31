using System;
using System.Buffers;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace SideDock;

internal static class IconSizing
{
    // Locate the artwork, not the low-alpha frame that Shell draws around legacy icons.
    // Copy at native resolution; WPF performs the only resize when painting the dock.
    internal static BitmapSource? Fit(BitmapSource input)
    {
        int w = input.PixelWidth, h = input.PixelHeight;
        var image = input.Format == PixelFormats.Pbgra32 ? input :
            new FormatConvertedBitmap(input, PixelFormats.Pbgra32, null, 0);
        int length = checked(w * h * 4);
        var pixels = ArrayPool<byte>.Shared.Rent(length);
        try {
            image.CopyPixels(pixels, w * 4, 0);
            return Crop(pixels, w, h);
        } finally { ArrayPool<byte>.Shared.Return(pixels); }
    }

    // Input is tightly packed Pbgra32. A rented array can be larger than the image.
    internal static BitmapSource? Crop(byte[] pixels, int w, int h)
    {
        int length = checked(w * h * 4);
        int peak = 0;
        for (int i = 3; i < length && peak < 255; i += 4)
            peak = Math.Max(peak, pixels[i]);
        if (peak == 0) return null;

        // A relative cutoff also works for intentionally translucent artwork.
        int threshold = Math.Max(1, peak * 2 / 5);
        int left = w, top = h, right = -1, bottom = -1;
        for (int y = 0; y < h; y++) {
            for (int x = 0; x < w; x++) {
                if (pixels[4 * (y * w + x) + 3] < threshold) continue;
                left = Math.Min(left, x);
                right = Math.Max(right, x);
                top = Math.Min(top, y);
                bottom = Math.Max(bottom, y);
            }
        }

        int size = Math.Max(right - left, bottom - top) + 1;
        // Keep a narrow strip of antialiasing and shadow. Never stretch a narrow
        // icon or truncate one that reaches an edge of the original bitmap.
        int margin = Math.Min((Math.Max(w,h) - size) / 2, (int)Math.Round(size * .018));
        int side = size + margin * 2;
        int x0 = (int)Math.Floor((left + right + 1 - side) / 2d);
        int y0 = (int)Math.Floor((top + bottom + 1 - side) / 2d);
        int start = Math.Max(0, x0), end = Math.Min(w, x0 + side);
        if (side == w && side == h && x0 == 0 && y0 == 0) return Freeze(pixels, side);
        int bytes = checked(side * side * 4);
        byte[] square = ArrayPool<byte>.Shared.Rent(bytes);
        try {
            // Padding can contain the previous icon when a buffer is reused.
            square.AsSpan(0, bytes).Clear();
            for (int y = Math.Max(0, y0); y < Math.Min(h, y0 + side); y++) {
                Buffer.BlockCopy(pixels, (y * w + start) * 4, square,
                    ((y - y0) * side + start - x0) * 4, (end - start) * 4);
            }
            return Freeze(square, side);
        } finally { ArrayPool<byte>.Shared.Return(square); }
    }

    static BitmapSource Freeze(byte[] square, int side)
    {
        // BitmapSource.Create copies the pixel data synchronously.
        var result = BitmapSource.Create(side, side, 96, 96, PixelFormats.Pbgra32, null, square, side * 4);
        result.Freeze();
        return result;
    }
}
