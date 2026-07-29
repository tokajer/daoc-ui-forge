using SkiaSharp;

namespace DaocUiWerkstatt.Core.Render;

/// <summary>
/// Behelfsdarstellungen der Vorschau: alles, was das Original über CSS
/// gelöst hat (<c>background</c>, <c>border</c>, <c>outline:dashed</c>,
/// <c>repeating-linear-gradient</c>).
///
/// Das ist bewusst KEINE Spieldarstellung. Diese Formen erscheinen nur
/// dort, wo im Paket etwas fehlt oder die Engine den Inhalt erst zur
/// Laufzeit liefert. Ohne sie stünde ein leerer Rahmen da, der wie ein
/// echtes Bedienelement aussieht — genau die Verwechslung, die im
/// Original mit <c>.notex</c> und <c>.miss</c> aufgelöst wurde.
///
/// Die Farbwerte sind aus dem Stilblock der HTML-Fassung übernommen
/// (dort als <c>rgba(…)</c>), damit die Vorschau vertraut aussieht.
/// </summary>
internal static class Placeholders
{
    // --- Farben aus dem Stilblock des Originals ------------------------

    /// <summary>Messing — der Grundton der Vorschau.</summary>
    public static SKColor Brass(byte alpha) => new(200, 160, 74, alpha);

    /// <summary>Blaustich für „Textur liegt im Spielordner".</summary>
    public static SKColor Steel(byte alpha) => new(120, 150, 190, alpha);

    public static readonly SKColor PanelDark = new(8, 10, 14, 115);   // rgba(8,10,14,.45)
    public static readonly SKColor MissingTpl = new(255, 160, 60, 179); // rgba(255,160,60,.7)

    // --- Grundformen ---------------------------------------------------

    public static void Fill(SKCanvas canvas, SKRect r, SKColor color)
    {
        if (r.Width <= 0 || r.Height <= 0) return;
        using var p = new SKPaint { Color = color, IsAntialias = false };
        canvas.DrawRect(r, p);
    }

    /// <summary>
    /// 1-px-Rahmen. Wie ein CSS-Rahmen liegt er INNEN, darum der halbe
    /// Pixel Einzug — sonst läge die Linie auf der Kante und würde beim
    /// Beschnitt halbiert.
    /// </summary>
    public static void Border(SKCanvas canvas, SKRect r, SKColor color,
        float[]? dash = null)
    {
        if (r.Width <= 0 || r.Height <= 0) return;
        using var p = new SKPaint
        {
            Color = color,
            IsStroke = true,
            StrokeWidth = 1,
            IsAntialias = false,
            PathEffect = dash is null ? null : SKPathEffect.CreateDash(dash, 0),
        };
        canvas.DrawRect(new SKRect(r.Left + 0.5f, r.Top + 0.5f, r.Right - 0.5f, r.Bottom - 0.5f), p);
        p.PathEffect?.Dispose();
    }

    public static void Dashed(SKCanvas canvas, SKRect r, SKColor color) =>
        Border(canvas, r, color, new[] { 3f, 2f });

    public static void Dotted(SKCanvas canvas, SKRect r, SKColor color) =>
        Border(canvas, r, color, new[] { 1f, 1f });

    /// <summary>
    /// Schräge Streifen — <c>repeating-linear-gradient(45deg, a 0 Np, b Np 2Np)</c>.
    /// Kennzeichnet Flächen, deren Inhalt erst im Spiel entsteht
    /// (Gegenstands- und Zaubersymbole).
    /// </summary>
    public static void Hatch(SKCanvas canvas, SKRect r, SKColor a, SKColor b, float stripe)
    {
        if (r.Width <= 0 || r.Height <= 0 || stripe <= 0) return;

        // Gradientenachse 45° nach rechts oben, Periode = 2 × Streifenbreite.
        float d = stripe * 2f / 1.41421356f;
        using var shader = SKShader.CreateLinearGradient(
            new SKPoint(r.Left, r.Bottom),
            new SKPoint(r.Left + d, r.Bottom - d),
            new[] { a, a, b, b },
            new[] { 0f, 0.5f, 0.5f, 1f },
            SKShaderTileMode.Repeat);
        using var p = new SKPaint { Shader = shader, IsAntialias = false };
        canvas.DrawRect(r, p);
    }

    /// <summary>Senkrechter Verlauf — <c>linear-gradient(180deg, …)</c>.</summary>
    public static void VGradient(SKCanvas canvas, SKRect r, SKColor top, SKColor bottom)
    {
        if (r.Width <= 0 || r.Height <= 0) return;
        using var shader = SKShader.CreateLinearGradient(
            new SKPoint(r.Left, r.Top), new SKPoint(r.Left, r.Bottom),
            new[] { top, bottom }, null, SKShaderTileMode.Clamp);
        using var p = new SKPaint { Shader = shader, IsAntialias = false };
        canvas.DrawRect(r, p);
    }

    /// <summary>Runde Fläche mit Verlauf — der Behelf für den Kompass.</summary>
    public static void RadialDisc(SKCanvas canvas, SKRect r, SKColor inner, SKColor outer,
        SKColor border)
    {
        if (r.Width <= 0 || r.Height <= 0) return;
        var c = new SKPoint(r.MidX, r.MidY);
        float rad = Math.Min(r.Width, r.Height) / 2f;
        using var shader = SKShader.CreateRadialGradient(
            c, rad, new[] { inner, outer }, null, SKShaderTileMode.Clamp);
        using var p = new SKPaint { Shader = shader, IsAntialias = true };
        canvas.DrawOval(r, p);
        using var b = new SKPaint
        {
            Color = border, IsStroke = true, StrokeWidth = 1, IsAntialias = true,
        };
        canvas.DrawOval(new SKRect(r.Left + 0.5f, r.Top + 0.5f, r.Right - 0.5f, r.Bottom - 0.5f), b);
    }

    /// <summary>
    /// Zweifarbiger Balken mit harter Kante — im Original ein
    /// <c>linear-gradient</c> mit zwei gleichen Haltepunkten, also kein
    /// Verlauf, sondern zwei Flächen. Der Behelf, wenn die Balkenvorlage
    /// fehlt.
    /// </summary>
    public static void SplitBar(SKCanvas canvas, SKRect r, double fraction,
        SKColor filled, SKColor rest, bool vertical)
    {
        if (r.Width <= 0 || r.Height <= 0) return;
        double f = Math.Clamp(fraction, 0, 1);
        if (vertical)
        {
            float y = r.Bottom - (float)Math.Round(r.Height * f);
            Fill(canvas, new SKRect(r.Left, r.Top, r.Right, y), rest);
            Fill(canvas, new SKRect(r.Left, y, r.Right, r.Bottom), filled);
        }
        else
        {
            float x = r.Left + (float)Math.Round(r.Width * f);
            Fill(canvas, new SKRect(r.Left, r.Top, x, r.Bottom), filled);
            Fill(canvas, new SKRect(x, r.Top, r.Right, r.Bottom), rest);
        }
    }

    // --- Zusammengesetzte Marker --------------------------------------

    /// <summary>
    /// Fläche, deren Symbol erst die Engine liefert (Gegenstände, Zauber).
    /// Entspricht dem Streifenmuster in <c>renderEl</c> Zeile 1578.
    /// </summary>
    public static void ContentAtRuntime(SKCanvas canvas, SKRect r)
    {
        Hatch(canvas, r, Brass(33), Brass(13), 4);
        Border(canvas, r, Brass(87));
    }

    /// <summary>Wie <see cref="ContentAtRuntime"/>, aber für Zellen in Listen und Rastern.</summary>
    public static void ContentAtRuntimeCell(SKCanvas canvas, SKRect r, byte borderAlpha)
    {
        Hatch(canvas, r, Brass(33), Brass(13), 4);
        Border(canvas, r, Brass(borderAlpha));
    }

    /// <summary>
    /// Vorlage vorhanden, ihre Textur aber nicht im Paket — der übliche
    /// Fall ist ein Verweis in den Spielordner (<c>atlantis/…</c>).
    /// Entspricht <c>.el.notex</c> samt „?" in der Mitte.
    /// </summary>
    public static void TextureOutsidePackage(SKCanvas canvas, SKRect r)
    {
        Hatch(canvas, r, Steel(26), Steel(5), 5);
        Dashed(canvas, r, new SKColor(130, 170, 210, 140));

        if (r.Width < 8 || r.Height < 8) return;
        using var p = new SKPaint
        {
            Color = new SKColor(150, 190, 230, 191),
            TextSize = 10,
            IsAntialias = true,
            TextAlign = SKTextAlign.Center,
            Typeface = SKTypeface.Default,
        };
        var m = p.FontMetrics;
        canvas.DrawText("?", r.MidX, r.MidY + (-m.Ascent - m.Descent) / 2f, p);
    }

    /// <summary>
    /// Element verweist auf eine Vorlage, die es im Paket nicht gibt.
    /// Entspricht <c>#canvasHost.showmiss .el.miss</c>.
    /// </summary>
    public static void MissingTemplate(SKCanvas canvas, SKRect r)
    {
        Fill(canvas, r, new SKColor(255, 160, 60, 23));
        Dashed(canvas, r, MissingTpl);
    }

    /// <summary>
    /// Ziehzone des Titelbereichs (<c>&lt;TitleWidth&gt;/&lt;TitleHeight&gt;</c>).
    /// Das ist KEIN Spielelement — die Zone verschiebt das Fenster nur mit
    /// der Maus (SKILL §4). Sie erscheint deshalb ausschließlich, wenn
    /// <see cref="RenderOptions.ShowZones"/> gesetzt ist; im Original ist der
    /// Umriss ohne <c>#canvasHost.showzones</c> vollständig durchsichtig.
    /// </summary>
    public static void TitleZone(SKCanvas canvas, SKRect r)
    {
        Fill(canvas, r, new SKColor(120, 180, 255, 13));   // rgba(120,180,255,.05)
        Dotted(canvas, r, new SKColor(120, 180, 255, 140)); // rgba(120,180,255,.55)
    }

    /// <summary>
    /// Hilfslinie um die deklarierte Fenstergröße. Sie erscheint nur, wenn
    /// Elemente darüber hinausragen — dann ist sonst nicht zu erkennen, wo
    /// das Fenster laut XML endet (<c>.declframe</c>).
    ///
    /// <para>Kleine Abweichung: Im Original ist das ein CSS-<c>outline</c>,
    /// also eine Linie AUSSERHALB des Kastens. Auf einem Bild wäre die dann
    /// bei einem Überstand nur nach rechts/unten abgeschnitten, weil links
    /// und oben kein Rand entsteht. Darum liegt sie hier innen.</para>
    /// </summary>
    public static void DeclaredFrame(SKCanvas canvas, SKRect r) =>
        Dashed(canvas, r, Brass(115));   // rgba(200,160,74,.45)
}
