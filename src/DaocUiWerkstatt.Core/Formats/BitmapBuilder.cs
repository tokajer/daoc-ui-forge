using SkiaSharp;

namespace DaocUiWerkstatt.Core.Formats;

/// <summary>
/// Baut aus einem RGBA-Byte-Puffer ein <see cref="SKBitmap"/>.
/// Entspricht dem <c>putImageData</c> der HTML-Fassung, inklusive
/// des senkrechten Spiegelns bei TGA mit Ursprung unten-links.
/// </summary>
internal static class BitmapBuilder
{
    /// <param name="rgba">Pixel als R,G,B,A je 4 Byte, zeilenweise oben→unten.</param>
    /// <param name="flipVertical">Zeilenreihenfolge umkehren (unten-links-Ursprung).</param>
    public static SKBitmap FromRgba(byte[] rgba, int w, int h, bool flipVertical)
    {
        // Unpremultiplied, weil die Quelldaten straight-alpha sind.
        var info = new SKImageInfo(w, h, SKColorType.Rgba8888, SKAlphaType.Unpremul);
        var bmp = new SKBitmap(info);

        int stride = w * 4;
        unsafe
        {
            byte* dst = (byte*)bmp.GetPixels().ToPointer();
            for (int y = 0; y < h; y++)
            {
                int srcY = flipVertical ? (h - 1 - y) : y;
                int srcOff = srcY * stride;
                int dstOff = y * stride;
                for (int x = 0; x < stride; x++)
                    dst[dstOff + x] = rgba[srcOff + x];
            }
        }
        return bmp;
    }
}
