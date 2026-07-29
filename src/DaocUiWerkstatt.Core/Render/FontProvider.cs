using DaocUiWerkstatt.Core.Ingest;
using DaocUiWerkstatt.Core.Model;
using SkiaSharp;

namespace DaocUiWerkstatt.Core.Render;

/// <summary>
/// Stellt die Schriften des Pakets zum Zeichnen bereit. Portiert aus
/// <c>fontInfo</c>, <c>fontPx</c>, <c>fontLine</c> und <c>loadFonts</c>.
///
/// DIE Regel dieser Klasse (SKILL §4 „Schrift"):
/// &lt;TTFFont&gt;&lt;Height&gt; ist die ZEILENHÖHE in Pixeln, nicht die
/// Schriftgröße. Die Schriftgröße ergibt sich erst über die Metriken der
/// TTF-Datei — ohne diese Umrechnung wird der Text rund ein Viertel zu
/// groß gezeichnet.
/// </summary>
public sealed class FontProvider : IDisposable
{
    /// <summary>Zeilenhöhe in em, wenn die TTF keine Metriken liefert.</summary>
    public const double DefaultLineHeightEm = 1.3;

    private readonly Package _pkg;
    private readonly Dictionary<string, SKTypeface?> _byFile = new(StringComparer.Ordinal);
    private readonly List<SKTypeface> _owned = new();

    public FontProvider(Package pkg) => _pkg = pkg;

    /// <summary>
    /// Schriftangaben zu einem Namen. Ist der Name im Paket unbekannt,
    /// wird — wie im Original — aus dem Namen geschätzt (z. B. "arial9").
    /// </summary>
    public FontRef Info(string? name)
    {
        string key = (name ?? "").Trim();
        if (key.Length > 0 && _pkg.Fonts.TryGetValue(key, out var f)) return f;

        // Rückfall: abschließende Ziffern als Höhe deuten.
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

    /// <summary>Zeilenhöhe in Pixeln — der Wert aus &lt;Height&gt;.</summary>
    public float LinePx(string? name)
    {
        var f = Info(name);
        return (float)(f.Height >= 6 ? f.Height : 11);
    }

    /// <summary>
    /// Schriftgröße in Pixeln: Zeilenhöhe geteilt durch die Zeilenhöhe
    /// der TTF in em. Auf eine Nachkommastelle gerundet wie im Original.
    /// </summary>
    public float SizePx(string? name)
    {
        var f = Info(name);
        double h = f.Height >= 6 ? f.Height : 11;
        double lh = f.LineHeight > 0 ? f.LineHeight : DefaultLineHeightEm;
        return (float)Math.Max(6, RenderMath.JsRound(h / lh * 10) / 10);
    }

    /// <summary>
    /// Schriftschnitt für einen Namen: bevorzugt die TTF aus dem Paket,
    /// sonst eine Systemschrift passender Stärke.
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
            return null; // nicht ladbar — Ersatzschrift greift
        }
    }

    public void Dispose()
    {
        foreach (var tf in _owned) tf.Dispose();
        _owned.Clear();
        _byFile.Clear();
    }
}
