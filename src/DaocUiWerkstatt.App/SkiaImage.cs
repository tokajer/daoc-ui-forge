using Avalonia;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using SkiaSharp;

namespace DaocUiWerkstatt.App;

/// <summary>
/// The one step between the drawing layer and the screen: an
/// <see cref="SKBitmap"/> becomes something Avalonia can draw.
/// </summary>
public static class SkiaImage
{
    /// <summary>
    /// Copy a renderer's RGBA image into a BGRA surface for Avalonia.
    ///
    /// <para><see cref="SKImage.ReadPixels(SKImageInfo, IntPtr, int)"/> swaps
    /// the channels on the way — swapping bytes by hand would only add one more
    /// place for a colour mix-up to hide.</para>
    ///
    /// <para>The pixels are copied, so the source may be disposed afterwards —
    /// and, just as important, need not be: the texture cache hands out bitmaps
    /// it owns and reuses.</para>
    /// </summary>
    public static WriteableBitmap ToAvalonia(SKBitmap src)
    {
        var size = new PixelSize(src.Width, src.Height);
        var bmp = new WriteableBitmap(size, new Vector(96, 96),
            PixelFormat.Bgra8888, AlphaFormat.Premul);

        using var fb = bmp.Lock();
        using var img = SKImage.FromBitmap(src);
        img.ReadPixels(
            new SKImageInfo(size.Width, size.Height, SKColorType.Bgra8888, SKAlphaType.Premul),
            fb.Address, fb.RowBytes);

        return bmp;
    }
}
