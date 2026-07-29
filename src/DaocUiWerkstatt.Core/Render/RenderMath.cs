using System.Globalization;
using System.Xml.Linq;
using DaocUiWerkstatt.Core.Model;
using SkiaSharp;

namespace DaocUiWerkstatt.Core.Render;

/// <summary>
/// Kleine Rechen- und Lesehelfer der Zeichenschicht. Portiert aus
/// <c>num</c>, <c>pt</c>, <c>rgba</c> und <c>hexOf</c> der HTML-Fassung.
/// </summary>
public static class RenderMath
{
    /// <summary>
    /// Zahl aus einem XML-Textwert. Bildet <c>parseFloat</c> nach: es
    /// zählt der führende numerische Teil, alles danach wird ignoriert
    /// ("16px" ergibt 16). Ohne verwertbaren Anfang gilt
    /// <paramref name="def"/>.
    /// </summary>
    public static double Num(string? s, double def = 0)
    {
        if (string.IsNullOrEmpty(s)) return def;

        int i = 0, n = s.Length;
        while (i < n && char.IsWhiteSpace(s[i])) i++;
        int start = i;
        if (i < n && (s[i] == '+' || s[i] == '-')) i++;
        int digits = 0;
        while (i < n && s[i] >= '0' && s[i] <= '9') { i++; digits++; }
        if (i < n && s[i] == '.')
        {
            i++;
            while (i < n && s[i] >= '0' && s[i] <= '9') { i++; digits++; }
        }
        if (digits == 0) return def;

        // Exponent nur übernehmen, wenn er vollständig ist (wie parseFloat).
        int afterMantissa = i;
        if (i < n && (s[i] == 'e' || s[i] == 'E'))
        {
            int j = i + 1;
            if (j < n && (s[j] == '+' || s[j] == '-')) j++;
            int expDigits = 0;
            while (j < n && s[j] >= '0' && s[j] <= '9') { j++; expDigits++; }
            if (expDigits > 0) afterMantissa = j;
        }

        return double.TryParse(s.AsSpan(start, afterMantissa - start),
            NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? v : def;
    }

    /// <summary>
    /// Runden wie JavaScript <c>Math.round</c>: die Hälfte geht IMMER
    /// aufwärts, auch im Negativen (−1,5 → −1).
    ///
    /// Nicht durch <see cref="Math.Round(double)"/> ersetzen: das rundet
    /// bankerskonform zur geraden Zahl (0,5 → 0 statt 1) und weicht bei
    /// negativen Werten zusätzlich ab. Beides verschiebt Elemente um einen
    /// Pixel gegenüber dem Original — bei zentrierten Elementen und bei
    /// Sprite-Stufen sichtbar.
    /// </summary>
    public static double JsRound(double v) => Math.Floor(v + 0.5);

    /// <summary>
    /// Punkt aus einem Unterelement mit &lt;X&gt;/&lt;Y&gt;
    /// (z. B. &lt;Position&gt;). Null, wenn das Unterelement fehlt —
    /// der Unterschied zu (0,0) ist an mehreren Stellen bedeutsam.
    /// </summary>
    public static SKPoint? Pt(XElement? node, string tag)
    {
        var s = Xml.Sub(node, tag);
        if (s is null) return null;
        return new SKPoint((float)Num(Xml.Tx(s, "X")), (float)Num(Xml.Tx(s, "Y")));
    }

    /// <summary>
    /// Farbe aus einem Unterelement mit &lt;R&gt;&lt;G&gt;&lt;B&gt;&lt;A&gt;.
    /// Fehlende Kanäle gelten als 255 (so das Original).
    /// </summary>
    public static SKColor ColorOf(XElement? node, string tag, SKColor def)
    {
        var c = Xml.Sub(node, tag);
        if (c is null) return def;
        byte Ch(string k) => (byte)Math.Clamp((int)Num(Xml.Tx(c, k), 255), 0, 255);
        return new SKColor(Ch("R"), Ch("G"), Ch("B"), Ch("A"));
    }
}
