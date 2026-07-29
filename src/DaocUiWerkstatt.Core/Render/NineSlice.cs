using System.Xml.Linq;
using DaocUiWerkstatt.Core.Model;
using SkiaSharp;
using static DaocUiWerkstatt.Core.Render.RenderMath;

namespace DaocUiWerkstatt.Core.Render;

/// <summary>
/// Die dehnbaren Bildvorlagen von DAoC. Portiert aus
/// <c>drawHResize</c>, <c>drawVResize</c>, <c>drawFullResize</c> und
/// <c>drawArea</c> der HTML-Fassung.
///
/// Kernregel (SKILL §4 „Texturen"): Die dehnbaren Bereiche werden
/// GEKACHELT, nicht gestreckt. Ein gestreckter Rahmen sieht sofort
/// falsch aus, weil die Ziernähte verlaufen.
///
/// Alle Methoden zeichnen in lokalen Koordinaten ab (0,0) und melden
/// zurück, ob überhaupt etwas gezeichnet wurde. Das entspricht der
/// Abfrage <c>childElementCount</c> im Original, an der dort entschieden
/// wird, ob ein Platzhalter nötig ist.
/// </summary>
public static class NineSlice
{
    /// <summary>Dreiteiliges, waagerecht dehnbares Bild (links/wiederholt/rechts).</summary>
    public static bool DrawHResize(SKCanvas canvas, TextureCache tex, XElement? tpl, double W, double H)
    {
        var t = Xml.Sub(tpl, "Texture");
        if (t is null) return false;

        string texName = Xml.Tx(t, "TextureName");
        double h = Num(Xml.Tx(tpl, "Height"), H);
        if (h == 0) h = H;

        double lw = Num(Xml.Tx(tpl, "LeftWidth"));
        double rw = Num(Xml.Tx(tpl, "RightWidth"));
        double rp = Num(Xml.Tx(tpl, "RepeatWidth"), 1);
        if (rp == 0) rp = 1;

        var left = Pt(t, "Left");
        var repeat = Pt(t, "Repeat");
        var right = Pt(t, "Right");

        double total = Math.Max(0, W);
        double mid = Math.Max(0, total - lw - rw);
        bool drew = false;

        if (lw > 0 && left is { } l)
            drew |= tex.Draw(canvas, texName, l.X, l.Y, (float)lw, (float)h,
                new SKRect(0, 0, (float)lw, (float)h));

        if (mid > 0 && repeat is { } r)
        {
            // gekachelt zeichnen (wie die Engine wiederholt)
            double x = lw, remaining = mid;
            while (remaining > 0)
            {
                double w = Math.Min(rp, remaining);
                drew |= tex.Draw(canvas, texName, r.X, r.Y, (float)w, (float)h,
                    new SKRect((float)x, 0, (float)(x + w), (float)h));
                x += w;
                remaining -= w;
            }
        }

        if (rw > 0 && right is { } rt)
            drew |= tex.Draw(canvas, texName, rt.X, rt.Y, (float)rw, (float)h,
                new SKRect((float)(lw + mid), 0, (float)(lw + mid + rw), (float)h));

        return drew;
    }

    /// <summary>Dreiteiliges, senkrecht dehnbares Bild (oben/wiederholt/unten).</summary>
    public static bool DrawVResize(SKCanvas canvas, TextureCache tex, XElement? tpl, double W, double H)
    {
        var t = Xml.Sub(tpl, "Texture");
        if (t is null) return false;

        string texName = Xml.Tx(t, "TextureName");
        double w = Num(Xml.Tx(tpl, "Width"), W);
        if (w == 0) w = W;

        double th = Num(Xml.Tx(tpl, "TopHeight"));
        double bh = Num(Xml.Tx(tpl, "BottomHeight"));
        double rp = Num(Xml.Tx(tpl, "RepeatHeight"), 1);
        if (rp == 0) rp = 1;

        var top = Pt(t, "Top");
        var repeat = Pt(t, "Repeat");
        var bottom = Pt(t, "Bottom");

        double mid = Math.Max(0, H - th - bh);
        bool drew = false;

        if (th > 0 && top is { } tp)
            drew |= tex.Draw(canvas, texName, tp.X, tp.Y, (float)w, (float)th,
                new SKRect(0, 0, (float)w, (float)th));

        if (mid > 0 && repeat is { } r)
        {
            double y = th, remaining = mid;
            while (remaining > 0)
            {
                double hh = Math.Min(rp, remaining);
                drew |= tex.Draw(canvas, texName, r.X, r.Y, (float)w, (float)hh,
                    new SKRect(0, (float)y, (float)w, (float)(y + hh)));
                y += hh;
                remaining -= hh;
            }
        }

        if (bh > 0 && bottom is { } b)
            drew |= tex.Draw(canvas, texName, b.X, b.Y, (float)w, (float)bh,
                new SKRect(0, (float)(th + mid), (float)w, (float)(th + mid + bh)));

        return drew;
    }

    /// <summary>
    /// Vollflächig dehnbares Bild aus neun Feldern. Ecken bleiben fest,
    /// Kanten und Mitte werden gekachelt.
    /// </summary>
    public static bool DrawFullResize(SKCanvas canvas, TextureCache tex, XElement? tpl, double W, double H)
    {
        var t = Xml.Sub(tpl, "Texture");
        if (t is null) return false;

        string texName = Xml.Tx(t, "TextureName");
        double lw = Num(Xml.Tx(tpl, "LeftWidth"));
        double rw = Num(Xml.Tx(tpl, "RightWidth"));
        double th = Num(Xml.Tx(tpl, "TopHeight"));
        double bh = Num(Xml.Tx(tpl, "BottomHeight"));

        // Kachelmaß der Mitte: <MiddleWidth>, sonst <CenterWidth>, sonst 1.
        double cw = Num(Xml.Tx(tpl, "MiddleWidth"));
        if (cw == 0) cw = Num(Xml.Tx(tpl, "CenterWidth"), 1);
        if (cw == 0) cw = 1;
        double ch = Num(Xml.Tx(tpl, "MiddleHeight"));
        if (ch == 0) ch = Num(Xml.Tx(tpl, "CenterHeight"), 1);
        if (ch == 0) ch = 1;

        double midW = Math.Max(0, W - lw - rw);
        double midH = Math.Max(0, H - th - bh);

        // Feld, Zielposition, Zielgröße, Kachelmaß in der Quelle
        (string Key, double X, double Y, double W, double H, double Sw, double Sh)[] parts =
        {
            ("TopLeft",      0,       0,       lw,   th,   lw, th),
            ("TopMiddle",    lw,      0,       midW, th,   cw, th),
            ("TopRight",     lw+midW, 0,       rw,   th,   rw, th),
            ("MiddleLeft",   0,       th,      lw,   midH, lw, ch),
            ("MiddleMiddle", lw,      th,      midW, midH, cw, ch),
            ("MiddleRight",  lw+midW, th,      rw,   midH, rw, ch),
            ("BottomLeft",   0,       th+midH, lw,   bh,   lw, bh),
            ("BottomMiddle", lw,      th+midH, midW, bh,   cw, bh),
            ("BottomRight",  lw+midW, th+midH, rw,   bh,   rw, bh),
        };

        bool drew = false;
        foreach (var part in parts)
        {
            if (part.W <= 0 || part.H <= 0) continue;
            if (part.Sw <= 0 || part.Sh <= 0) continue;
            var p = Pt(t, part.Key);
            if (p is not { } src) continue;

            // Kacheln: Die letzte Kachel wird beschnitten, nicht gestaucht.
            for (double yy = 0; yy < part.H; yy += part.Sh)
            for (double xx = 0; xx < part.W; xx += part.Sw)
            {
                double dw = Math.Min(part.Sw, part.W - xx);
                double dh = Math.Min(part.Sh, part.H - yy);
                float dx = (float)(part.X + xx), dy = (float)(part.Y + yy);
                drew |= tex.Draw(canvas, texName, src.X, src.Y, (float)dw, (float)dh,
                    new SKRect(dx, dy, dx + (float)dw, dy + (float)dh));
            }
        }
        return drew;
    }

    /// <summary>
    /// Einfacher Texturausschnitt (ImageArea / Button / Icon).
    /// <paramref name="stateKey"/> wählt den Zustand (z. B. "Normal",
    /// "Pressed"); fehlt er, gilt die Reihenfolge des Originals.
    /// </summary>
    public static bool DrawArea(SKCanvas canvas, TextureCache tex, XElement? tpl,
        double W, double H, string? stateKey = null)
    {
        if (tpl is null) return false;

        // Manche Vorlagen haben einen <Texture>-Block, andere die Felder direkt.
        var t = Xml.Sub(tpl, "Texture") ?? tpl;
        string texName = Xml.Tx(t, "TextureName");
        if (texName.Length == 0) texName = Xml.Tx(tpl, "TextureName");

        // "none" heißt absichtlich unsichtbar (z. B. reine Klickflächen).
        if (texName.Length == 0 || texName == "none") return false;

        // Ist die Textur überhaupt deklariert? Sonst in den Prüfbericht.
        if (!tex.IsDeclared(texName)) tex.MarkMissing(texName);

        var size = Pt(tpl, "Size");
        double w = W != 0 ? W : (size?.X ?? 0);
        double h = H != 0 ? H : (size?.Y ?? 0);

        SKPoint? p = null;
        foreach (var key in new[] { stateKey, "Normal", "TopLeft", "Position", "Offset" })
        {
            if (string.IsNullOrEmpty(key)) continue;
            p = Pt(t, key) ?? Pt(tpl, key);
            if (p is not null) break;
        }
        p ??= new SKPoint((float)Num(Xml.Tx(t, "X")), (float)Num(Xml.Tx(t, "Y")));

        double sw = size?.X ?? w;
        double sh = size?.Y ?? h;
        if (sw == 0) sw = w;
        if (sh == 0) sh = h;

        return tex.Draw(canvas, texName, p.Value.X, p.Value.Y, (float)sw, (float)sh,
            new SKRect(0, 0, (float)w, (float)h));
    }
}
