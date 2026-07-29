using DaocUiWerkstatt.Core.Formats;
using DaocUiWerkstatt.Core.Ingest;
using DaocUiWerkstatt.Core.Model;
using SkiaSharp;

namespace DaocUiWerkstatt.Core.Render;

/// <summary>
/// Dekodiert Texturen des Pakets und hält sie vor. Portiert aus
/// <c>loadTex</c> und <c>slice</c> der HTML-Fassung.
///
/// Zwei Eigenheiten aus dem Original bleiben erhalten:
/// - Auch ein Fehlschlag wird gemerkt (null im Cache), damit nicht bei
///   jedem Zeichnen erneut dekodiert wird.
/// - Eine deklarierte, aber nicht auffindbare Textur ist KEIN Paketfehler:
///   typischerweise verweist sie in den Spielordner (atlantis/…). Sie
///   wandert nach <see cref="Package.MissingTextures"/> und wird im
///   Prüfbericht getrennt ausgewiesen (SKILL §4).
/// </summary>
public sealed class TextureCache : IDisposable
{
    private readonly Package _pkg;
    private readonly Dictionary<string, SKBitmap?> _cache = new(StringComparer.Ordinal);

    /// <summary>Nächster Nachbar statt Glättung — Sprites sind pixelgenau.</summary>
    private static readonly SKPaint NearestNeighbour = new()
    {
        FilterQuality = SKFilterQuality.None,
        IsAntialias = false,
    };

    public TextureCache(Package pkg) => _pkg = pkg;

    /// <summary>Dekodierte Textur zu einem Dateipfad (mit Cache).</summary>
    public SKBitmap? Load(string? path)
    {
        if (string.IsNullOrEmpty(path)) return null;
        string key = FileResolver.NormPath(path);
        if (_cache.TryGetValue(key, out var hit)) return hit;

        SKBitmap? res = null;
        string? fileKey = FileResolver.Find(_pkg.Files, path);
        if (fileKey is not null)
        {
            byte[] data = _pkg.Files[fileKey];
            try
            {
                if (fileKey.EndsWith(".tga", StringComparison.OrdinalIgnoreCase))
                    res = TgaDecoder.Decode(data);
                else if (fileKey.EndsWith(".dds", StringComparison.OrdinalIgnoreCase))
                    res = DdsDecoder.Decode(data);
                else
                    res = SKBitmap.Decode(data); // PNG/JPG/BMP über Skia
            }
            catch
            {
                res = null; // beschädigte Datei wie im Original still übergehen
            }
        }
        _cache[key] = res;
        return res;
    }

    /// <summary>
    /// Textur über ihren im Paket deklarierten &lt;Name&gt; auflösen.
    /// Ist der Name nicht deklariert, gilt er selbst als Pfad.
    /// </summary>
    public SKBitmap? Resolve(string? texName)
    {
        if (string.IsNullOrEmpty(texName)) return null;
        string path = _pkg.Textures.TryGetValue(texName, out var p) ? p : texName;
        var tex = Load(path);
        if (tex is null) _pkg.MissingTextures.Add(texName);
        return tex;
    }

    /// <summary>Ist der Texturname im Paket über &lt;Texture&gt; deklariert?</summary>
    public bool IsDeclared(string? texName) =>
        !string.IsNullOrEmpty(texName) && _pkg.Textures.ContainsKey(texName);

    /// <summary>Texturname für den Prüfbericht vormerken.</summary>
    public void MarkMissing(string? texName)
    {
        if (!string.IsNullOrEmpty(texName)) _pkg.MissingTextures.Add(texName);
    }

    /// <summary>
    /// Ausschnitt einer Textur auf die Zielfläche zeichnen. Entspricht
    /// <c>slice</c> samt anschließendem Platzieren.
    /// </summary>
    /// <returns>true, wenn tatsächlich etwas gezeichnet wurde.</returns>
    public bool Draw(SKCanvas canvas, string? texName,
        float sx, float sy, float sw, float sh, SKRect dst)
    {
        if (sw <= 0 || sh <= 0 || dst.Width <= 0 || dst.Height <= 0) return false;
        var tex = Resolve(texName);
        if (tex is null) return false;

        canvas.DrawBitmap(tex, new SKRect(sx, sy, sx + sw, sy + sh), dst, NearestNeighbour);
        return true;
    }

    /// <summary>
    /// Ausschnitt als eigenes Bitmap. Wird beim Zeichnen nicht gebraucht
    /// (dort geht es direkt auf die Fläche), ist aber für Tests und für
    /// eine spätere Texturvorschau nützlich.
    /// </summary>
    public SKBitmap? Slice(string? texName, float sx, float sy, float sw, float sh,
        float dw = 0, float dh = 0)
    {
        if (sw <= 0 || sh <= 0) { Resolve(texName); return null; }
        int w = Math.Max(1, (int)Math.Round(dw > 0 ? dw : sw));
        int h = Math.Max(1, (int)Math.Round(dh > 0 ? dh : sh));

        var bmp = new SKBitmap(new SKImageInfo(w, h, SKColorType.Rgba8888, SKAlphaType.Premul));
        using var canvas = new SKCanvas(bmp);
        canvas.Clear(SKColors.Transparent);
        if (!Draw(canvas, texName, sx, sy, sw, sh, new SKRect(0, 0, w, h)))
        {
            bmp.Dispose();
            return null;
        }
        return bmp;
    }

    public void Dispose()
    {
        foreach (var b in _cache.Values) b?.Dispose();
        _cache.Clear();
    }
}
