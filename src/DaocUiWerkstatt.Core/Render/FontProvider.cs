using DaocUiWerkstatt.Core.Ingest;
using DaocUiWerkstatt.Core.Model;
using SkiaSharp;

namespace DaocUiWerkstatt.Core.Render;

/// <summary>
/// Supplies the package's fonts for drawing. Ported from <c>fontInfo</c>,
/// <c>fontPx</c>, <c>fontLine</c> and <c>loadFonts</c>.
///
/// THE rule of this class (SKILL §4 "fonts"):
/// &lt;TTFFont&gt;&lt;Height&gt; is the LINE HEIGHT in pixels, not the font
/// size. The font size only follows from the metrics of the TTF file —
/// without that conversion text is drawn about a quarter too large.
/// </summary>
public sealed class FontProvider : IDisposable
{
    /// <summary>Line height in em when the TTF supplies no metrics.</summary>
    public const double DefaultLineHeightEm = 1.3;

    private readonly Package _pkg;
    private readonly Dictionary<string, SKTypeface?> _byFile = new(StringComparer.Ordinal);
    private readonly List<SKTypeface> _owned = new();

    public FontProvider(Package pkg) => _pkg = pkg;

    /// <summary>
    /// Font data for a name. When the package does not know the name it is
    /// guessed from the name itself, as in the original (e.g. "arial9").
    /// </summary>
    public FontRef Info(string? name)
    {
        string key = (name ?? "").Trim();
        if (key.Length > 0 && _pkg.Fonts.TryGetValue(key, out var f)) return f;

        // Fallback: read trailing digits as the height.
        int end = key.Length;
        int start = end;
        while (start > 0 && char.IsAsciiDigit(key[start - 1])) start--;
        double height = start < end && int.TryParse(key.AsSpan(start, end - start), out var n) ? n : 11;

        return new FontRef
        {
            File = "",
            Height = height,
            Bold = key.Contains("bold", StringComparison.OrdinalIgnoreCase),
        };
    }

    /// <summary>Line height in pixels — the value from &lt;Height&gt;.</summary>
    public float LinePx(string? name)
    {
        var f = Info(name);
        return (float)(f.Height >= 6 ? f.Height : 11);
    }

    /// <summary>
    /// Font size in pixels: line height divided by the TTF's line height in
    /// em. Rounded to one decimal, as in the original.
    /// </summary>
    public float SizePx(string? name)
    {
        var f = Info(name);
        double h = f.Height >= 6 ? f.Height : 11;
        double lh = f.LineHeight > 0 ? f.LineHeight : DefaultLineHeightEm;
        return (float)Math.Max(6, RenderMath.JsRound(h / lh * 10) / 10);
    }

    /// <summary>
    /// Typeface for a name: the TTF from the package if there is one,
    /// otherwise a system font of matching weight.
    /// </summary>
    public SKTypeface Typeface(string? name)
    {
        var f = Info(name);
        if (!string.IsNullOrEmpty(f.File))
        {
            string cacheKey = FileResolver.NormPath(f.File);
            if (!_byFile.TryGetValue(cacheKey, out var tf))
            {
                tf = LoadTypeface(f.File);
                _byFile[cacheKey] = tf;
                if (tf is not null) _owned.Add(tf);
            }
            if (tf is not null) return tf;
        }

        return SKTypeface.FromFamilyName(null,
            f.Bold ? SKFontStyleWeight.Bold : SKFontStyleWeight.Normal,
            SKFontStyleWidth.Normal, SKFontStyleSlant.Upright) ?? SKTypeface.Default;
    }

    private SKTypeface? LoadTypeface(string file)
    {
        string? key = FileResolver.Find(_pkg.Files, file);
        if (key is null) return null;
        try
        {
            using var data = SKData.CreateCopy(_pkg.Files[key]);
            return SKTypeface.FromData(data);
        }
        catch
        {
            return null; // not loadable — the substitute font takes over
        }
    }

    public void Dispose()
    {
        foreach (var tf in _owned) tf.Dispose();
        _owned.Clear();
        _byFile.Clear();
    }
}
