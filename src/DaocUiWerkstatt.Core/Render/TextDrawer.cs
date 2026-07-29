using SkiaSharp;

namespace DaocUiWerkstatt.Core.Render;

internal enum HAlign { Start, Center, End }

internal enum VAlign { Top, Center }

/// <summary>
/// Draws labels the way the HTML version laid them out with CSS. The model
/// there is a flex box the size of the element with <c>line-height</c> = the
/// font's line height.
///
/// The half-leading is what matters: a CSS line box centres the text within
/// the line height. Without that calculation the text sits several pixels
/// off — visibly wrong at a 10 px font.
/// </summary>
internal static class TextDrawer
{
    /// <summary>Label shadow: 1 px offset, black at about 85 % opacity.</summary>
    public const byte DefaultShadowAlpha = 217;

    /// <returns>
    /// Width of the widest line. Callers need it for elements without
    /// &lt;Width&gt;: in the original the text content determined the width of
    /// the box there (CSS shrink-to-fit).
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

        // A different line height: the chat sets line-height:1.25 instead of
        // the font's own line height.
        float line = lineHeight > 0 ? lineHeight : fonts.LinePx(fontName);
        var metrics = paint.FontMetrics;
        float ascent = -metrics.Ascent, descent = metrics.Descent;

        // white-space:pre — line breaks count, but nothing is wrapped.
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
            // Half-leading: the line box is taller than the font.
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

    /// <summary>A run of text with its own colour inside one line.</summary>
    /// <param name="Text">The content.</param>
    /// <param name="Color">Colour of this run.</param>
    /// <param name="Underline">Underlined (hotspots in the original).</param>
    public readonly record struct Run(string Text, SKColor Color, bool Underline = false);

    /// <summary>
    /// Lay several runs out one after another on a single line. The text area
    /// needs this for &lt;HasHotspots&gt;: the colour changes mid-line there
    /// without the text flow changing.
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
