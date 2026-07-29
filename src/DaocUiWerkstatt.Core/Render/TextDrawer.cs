using SkiaSharp;

namespace DaocUiWerkstatt.Core.Render;

internal enum HAlign { Start, Center, End }

internal enum VAlign { Top, Center }

/// <summary>
/// Zeichnet Beschriftungen so, wie die HTML-Fassung sie über CSS gesetzt
/// hat. Die Vorlage dort ist eine Flex-Box der Elementgröße mit
/// <c>line-height</c> = Zeilenhöhe der Schrift.
///
/// Entscheidend ist der halbe Durchschuss: Ein CSS-Zeilenkasten setzt den
/// Text mittig in die Zeilenhöhe. Ohne diese Rechnung sitzt der Text um
/// mehrere Pixel versetzt — bei 10-px-Schrift sichtbar falsch.
/// </summary>
internal static class TextDrawer
{
    /// <summary>Schattenstärke der Labels: 1px-Versatz, Schwarz mit ~85 % Deckung.</summary>
    public const byte DefaultShadowAlpha = 217;

    /// <returns>
    /// Breite der breitesten Zeile. Braucht der Aufrufer bei Elementen ohne
    /// &lt;Width&gt;: im Original bestimmte dort der Textinhalt die Breite
    /// des Kastens (CSS shrink-to-fit).
    /// </returns>
    public static float Draw(SKCanvas canvas, FontProvider fonts, string? fontName,
        string text, SKRect box, SKColor color,
        HAlign hAlign = HAlign.Start, VAlign vAlign = VAlign.Center,
        float padLeft = 0, float padRight = 0, byte shadowAlpha = DefaultShadowAlpha,
        float lineHeight = 0)
    {
        if (string.IsNullOrEmpty(text)) return 0;

        using var paint = new SKPaint
        {
            Typeface = fonts.Typeface(fontName),
            TextSize = fonts.SizePx(fontName),
            Color = color,
            IsAntialias = true,
            SubpixelText = true,
        };

        // Abweichende Zeilenhöhe: der Chat setzt line-height:1.25 statt der
        // Zeilenhöhe der Schrift.
        float line = lineHeight > 0 ? lineHeight : fonts.LinePx(fontName);
        var metrics = paint.FontMetrics;
        float ascent = -metrics.Ascent, descent = metrics.Descent;

        // white-space:pre — Zeilenumbrüche gelten, umgebrochen wird nicht.
        var lines = text.Split('\n');
        float blockTop = vAlign == VAlign.Center
            ? box.Top + (box.Height - lines.Length * line) / 2f
            : box.Top;

        float widest = 0;
        for (int i = 0; i < lines.Length; i++)
        {
            string s = lines[i];
            if (s.Length == 0) continue;

            float width = paint.MeasureText(s);
            if (width > widest) widest = width;
            float x = hAlign switch
            {
                HAlign.Center => box.Left + (box.Width - width) / 2f,
                HAlign.End => box.Right - width - padRight,
                _ => box.Left + padLeft,
            };
            // Halber Durchschuss: Der Zeilenkasten ist höher als die Schrift.
            float baseline = blockTop + i * line + (line - (ascent + descent)) / 2f + ascent;

            if (shadowAlpha > 0)
            {
                var keep = paint.Color;
                paint.Color = new SKColor(0, 0, 0, shadowAlpha);
                canvas.DrawText(s, x + 1, baseline + 1, paint);
                paint.Color = keep;
            }
            canvas.DrawText(s, x, baseline, paint);
        }
        return widest;
    }

    /// <summary>Ein Textstück mit eigener Farbe innerhalb einer Zeile.</summary>
    /// <param name="Text">Der Inhalt.</param>
    /// <param name="Color">Farbe dieses Stücks.</param>
    /// <param name="Underline">Unterstrichen (Hotspots im Original).</param>
    public readonly record struct Run(string Text, SKColor Color, bool Underline = false);

    /// <summary>
    /// Mehrere Textstücke fortlaufend in eine Zeile setzen. Braucht der
    /// Textbereich für &lt;HasHotspots&gt;: dort wechselt die Farbe
    /// mitten in der Zeile, ohne dass sich der Textfluss ändert.
    /// </summary>
    public static void DrawRuns(SKCanvas canvas, FontProvider fonts, string? fontName,
        IReadOnlyList<Run> runs, SKRect box, VAlign vAlign = VAlign.Top,
        byte shadowAlpha = 0)
    {
        if (runs.Count == 0) return;

        using var paint = new SKPaint
        {
            Typeface = fonts.Typeface(fontName),
            TextSize = fonts.SizePx(fontName),
            IsAntialias = true,
            SubpixelText = true,
        };

        float line = fonts.LinePx(fontName);
        var metrics = paint.FontMetrics;
        float ascent = -metrics.Ascent, descent = metrics.Descent;
        float baseline = box.Top + (line - (ascent + descent)) / 2f + ascent;
        if (vAlign == VAlign.Center) baseline += (box.Height - line) / 2f;

        float x = box.Left;
        foreach (var run in runs)
        {
            if (run.Text.Length == 0) continue;
            float w = paint.MeasureText(run.Text);

            if (shadowAlpha > 0)
            {
                paint.Color = new SKColor(0, 0, 0, shadowAlpha);
                canvas.DrawText(run.Text, x + 1, baseline + 1, paint);
            }
            paint.Color = run.Color;
            canvas.DrawText(run.Text, x, baseline, paint);

            if (run.Underline)
            {
                using var u = new SKPaint
                {
                    Color = run.Color, IsStroke = true, StrokeWidth = 1, IsAntialias = false,
                };
                float uy = MathF.Round(baseline + 1.5f) + 0.5f;
                canvas.DrawLine(x, uy, x + w, uy, u);
            }
            x += w;
            if (x > box.Right) break;
        }
    }
}
