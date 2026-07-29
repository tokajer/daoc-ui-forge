using DaocUiWerkstatt.Core.Model;
using SkiaSharp;
using static DaocUiWerkstatt.Core.Render.RenderMath;

namespace DaocUiWerkstatt.Core.Render;

/// <summary>
/// Bedienelemente: Knöpfe, Kästchen, Balken, Regler, Reiter, Raster.
/// Portiert aus <c>renderEl</c>, Zweige <c>ButtonDef</c> …
/// <c>ClickableEditBoxDef</c>.
/// </summary>
public static partial class ElementRenderer
{
    /// <summary>Knopf, unsichtbarer Knopf und Ankreuzkästchen (Original 1402).</summary>
    private static void Button(SKCanvas c, ElState s)
    {
        var tpl = s.Tpl("ButtonTemplate", "CheckBoxTemplate");
        var size = Pt(tpl, "Size");
        if (s.W == 0 && size is not null) s.W = size.Value.X;
        if (s.H == 0 && size is not null) s.H = size.Value.Y;

        if (s.Tag != "InvisibleButtonDef")
        {
            s.Drew |= NineSlice.DrawArea(c, s.Tex, tpl, s.W, s.H, "Normal");
        }
        else
        {
            // Reine Klickfläche — im Spiel unsichtbar, in der Vorschau
            // angedeutet, damit sie überhaupt auffindbar ist.
            Placeholders.Fill(c, s.Box, new SKColor(120, 180, 255, 18));
            Placeholders.Dotted(c, s.Box, new SKColor(140, 190, 255, 89));
            s.ShowedSubstitute = true;
        }

        if (s.Text.Length == 0) return;

        var fdef = Xml.Sub(tpl, "Font");
        string fn = s.FontName.Length > 0 ? s.FontName : Xml.NameOf(fdef);
        var col = fdef is not null
            ? ColorOf(fdef, "ColorNormal", LabelOnButton)
            : LabelOnButton;

        if (s.Tag == "CheckBoxDef")
        {
            /* Laut Doku steht der Textversatz im TEMPLATE (<TextOffset>),
               nicht im Element. <LabelWidth> ist eine ZEICHENANZAHL, keine
               Pixelbreite — daher die Abschätzung unten. */
            var to = Pt(tpl, "TextOffset")
                ?? new SKPoint((float)((s.W != 0 ? s.W : 14) + 4), 0);
            var ta = Xml.Sub(tpl, "TextAlignment");
            var hAlign = HAlign.Start;
            var vAlign = VAlign.Center;
            if (ta is not null)
            {
                if (Flag(ta, "CenterHorizontally")) hAlign = HAlign.Center;
                if (Flag(ta, "EndAligned") || Flag(ta, "OffsetRight")) hAlign = HAlign.End;
                if (Flag(ta, "CenterVertically")) vAlign = VAlign.Center;
                if (Flag(ta, "TopLeft")) vAlign = VAlign.Top;
            }

            double lw = Num(Xml.Tx(s.Def, "LabelWidth"));
            // Breite grob aus der Zeichenanzahl abschätzen
            double approx = lw > 0 ? JsRound(lw * s.Fonts.SizePx(fn) * 0.55) : 120;
            double bh = s.H != 0 ? s.H : 14;

            // Die Beschriftung steht NEBEN dem Kästchen und darf über die
            // Elementfläche hinausreichen (im Original overflow:visible).
            s.ClipContent = false;
            TextDrawer.Draw(c, s.Fonts, fn, s.Text,
                new SKRect(to.X, to.Y, (float)(to.X + approx), (float)(to.Y + bh)),
                col, hAlign, vAlign);
        }
        else
        {
            TextDrawer.Draw(c, s.Fonts, fn, s.Text, s.Box, col,
                HAlign.Center, VAlign.Center);
        }
    }

    /// <summary>
    /// Fortschritts- und Statusbalken, waagerecht und senkrecht
    /// (Original 1444).
    /// </summary>
    private static void StatusBar(SKCanvas c, ElState s)
    {
        bool vertical = s.Tag == "VerticalStatusbarDef";
        var tpl = s.Tpl("StatusBarTemplate", "VerticalStatusBarTemplate");

        // Je nach Vorlage heißen die Felder unterschiedlich:
        // waagerecht: Background/ForegroundHResizeTemplate
        // senkrecht:  Background/ForegroundImage
        string bgN = First(tpl, "BackgroundHResizeTemplate", "BackgroundImage",
            "BackgroundVResizeTemplate", "BackgroundTemplateName", "Background");
        string fgN = First(tpl, "ForegroundHResizeTemplate", "ForegroundImage",
            "ForegroundVResizeTemplate", "ForegroundTemplateName", "Foreground");
        var bg = s.Find(bgN);
        var fg = s.Find(fgN);

        static bool IsV(System.Xml.Linq.XElement? t) =>
            t is not null && (t.Name.LocalName.Contains("Vertical")
                              || t.Name.LocalName.Contains("VResize"));

        // Maße: eigene Angabe, sonst die der Vorlage, sonst die der
        // Hintergrundvorlage, sonst ein brauchbarer Erfahrungswert.
        if (s.H == 0)
            s.H = FirstNonZero(Num(Xml.Tx(tpl, "Height")), Num(Xml.Tx(bg, "Height")),
                vertical ? 40 : 8);
        if (s.W == 0)
            s.W = FirstNonZero(Num(Xml.Tx(tpl, "Width")), Num(Xml.Tx(bg, "Width")),
                vertical ? 7 : 60);

        double pct = FillFraction(s);
        var off = Pt(tpl, "ForegroundOffset") ?? new SKPoint(0, 0);

        if (bg is not null)
            s.Drew |= IsV(bg) || vertical
                ? NineSlice.DrawVResize(c, s.Tex, bg, s.W, s.H)
                : NineSlice.DrawHResize(c, s.Tex, bg, s.W, s.H);

        if (fg is not null)
        {
            if (vertical || IsV(fg))
            {
                // senkrecht: von unten nach oben füllen
                double fh = JsRound((s.H - off.Y) * pct);
                float top = (float)(off.Y + (s.H - off.Y - fh));
                c.Save();
                c.ClipRect(new SKRect(off.X, top, (float)(off.X + s.W), (float)(top + fh)));
                c.Translate(off.X, top);
                s.Drew |= NineSlice.DrawVResize(c, s.Tex, fg, s.W, fh);
                c.Restore();
            }
            else
            {
                double fw = JsRound(s.W * pct);
                double fh = NumNz(Xml.Tx(fg, "Height"), s.H);
                c.Save();
                c.ClipRect(new SKRect(off.X, off.Y, (float)(off.X + fw), (float)(off.Y + fh)));
                c.Translate(off.X, off.Y);
                s.Drew |= NineSlice.DrawHResize(c, s.Tex, fg, fw, fh);
                c.Restore();
            }
        }

        if (bg is null && fg is null && s.TplName.Length > 0 && s.TplName != "none")
        {
            // Nur wenn eine Vorlage gemeint war, sie aber nicht auffindbar
            // ist. Bei <TemplateName>none</TemplateName> bleibt der Balken
            // absichtlich unsichtbar.
            Placeholders.SplitBar(c, s.Box, pct,
                new SKColor(0x7A, 0x1C, 0x14), new SKColor(0x24, 0x18, 0x12), vertical);
            s.ShowedSubstitute = true;
        }
    }

    /// <summary>
    /// Füllstand eines Balkens. Bevorzugt aus echtem Wert und Maximum des
    /// Original-Editors, damit sich Balken im richtigen Verhältnis füllen
    /// (Original 1460–1477).
    /// </summary>
    private static double FillFraction(ElState s)
    {
        const double fallback = 0.72;
        string ad = SampleData.AdapterOf(s.Def);
        if (!s.Opt.ShowSampleData || ad.Length == 0) return fallback;

        if (RefFraction(s.Ctx, ad, out _) is { } f) return f;

        // Kein Zahlenpaar hinterlegt: aus dem Beispieltext ableiten.
        string raw = SampleData.For(ad.ToLowerInvariant(), 0, s.Ctx.Reference) ?? "";
        if (IsClockLike(raw)) return 0.55;
        double v = Num(raw, double.NaN);
        if (!double.IsNaN(v) && v >= 0 && v <= 100) return v / 100;
        return fallback;
    }

    /// <summary>Entspricht <c>/^\d+:\d+/</c> — eine Zeitangabe wie „0:24".</summary>
    private static bool IsClockLike(string s)
    {
        int i = 0;
        while (i < s.Length && char.IsAsciiDigit(s[i])) i++;
        if (i == 0 || i >= s.Length || s[i] != ':') return false;
        return i + 1 < s.Length && char.IsAsciiDigit(s[i + 1]);
    }

    /// <summary>Auswahlfeld (Original 1777).</summary>
    private static void ComboBox(SKCanvas c, ElState s)
    {
        var tpl = s.Tpl("ComboBoxTemplate");
        // ComboBox zeichnet nicht selbst, sondern verweist auf ein
        // LabelButtonTemplate (Feld) und ein DownButtonTemplate (Pfeil).
        var labT = s.Find(Xml.Tx(tpl, "LabelButtonTemplate"));
        var dwnT = s.Find(Xml.Tx(tpl, "DownButtonTemplate"));
        var lsz = Pt(labT, "Size");
        if (s.H == 0) s.H = FirstNonZero(lsz?.Y ?? 0, 18);
        if (s.W == 0) s.W = FirstNonZero(lsz?.X ?? 0, 120);

        bool drewBody = NineSlice.DrawArea(c, s.Tex, labT, s.W, s.H, "Normal");
        if (!drewBody)
        {
            Placeholders.VGradient(c, s.Box,
                new SKColor(0x3A, 0x33, 0x2A), new SKColor(0x24, 0x1F, 0x19));
            Placeholders.Border(c, s.Box, new SKColor(0x14, 0x10, 0x0C));
            s.ShowedSubstitute = true;
        }
        s.Drew |= drewBody;

        if (dwnT is null) return;
        var dsz = Pt(dwnT, "Size");
        double dw = dsz?.X ?? 12, dh = dsz is { } d && d.Y != 0 ? d.Y : s.H;
        float dx = (float)(s.W - dw), dy = (float)JsRound((s.H - dh) / 2);
        c.Save();
        c.ClipRect(new SKRect(dx, dy, (float)(dx + dw), (float)(dy + dh)));
        c.Translate(dx, dy);
        s.Drew |= NineSlice.DrawArea(c, s.Tex, dwnT, dw, dh, "Normal");
        c.Restore();
    }

    /// <summary>Waagerechter Regler (Original 1805).</summary>
    private static void HorizontalSlider(SKCanvas c, ElState s)
    {
        var tpl = s.Tpl("HorizontalSliderTemplate");
        var bg = s.Find(Xml.Tx(tpl, "BackgroundHResizeTemplate"),
            "HorizontalResizeImageTemplate");
        if (s.H == 0) s.H = NumNz(Xml.Tx(tpl, "Height"), 16);

        bool drew = false;
        if (bg is not null)
            drew |= NineSlice.DrawHResize(c, s.Tex, bg, s.W != 0 ? s.W : 100, s.H);

        var ind = s.Find(Xml.Tx(tpl, "ImageAreaTemplate"), "ImageAreaTemplate");
        if (ind is not null)
        {
            var sz = Pt(ind, "Size");
            double kw = sz?.X ?? 16, kh = sz?.Y ?? 16;
            // Der Knopf sitzt in der Vorschau in der Mitte der Bahn.
            float kx = (float)JsRound((s.W != 0 ? s.W : 100) * 0.5);
            c.Save();
            c.ClipRect(new SKRect(kx, 0, (float)(kx + kw), (float)kh));
            c.Translate(kx, 0);
            drew |= NineSlice.DrawArea(c, s.Tex, ind, kw, kh);
            c.Restore();
        }

        if (!drew)
        {
            Placeholders.Fill(c, s.Box, Placeholders.Brass(31));
            Placeholders.Border(c, s.Box, Placeholders.Brass(77));
            s.ShowedSubstitute = true;
        }
        s.Drew |= drew;
    }

    /// <summary>Senkrechter Regler (Original 1825).</summary>
    private static void VerticalSlider(SKCanvas c, ElState s)
    {
        var tpl = s.Tpl("VerticalSliderTemplate");
        var bg = s.Find(Xml.Tx(tpl, "BackgroundVResizeTemplate"),
            "VerticalResizeImageTemplate");
        bool drew = bg is not null && NineSlice.DrawArea(c, s.Tex, bg, s.W, s.H);
        if (!drew)
        {
            Placeholders.Fill(c, s.Box, Placeholders.Brass(31));
            Placeholders.Border(c, s.Box, Placeholders.Brass(77));
            s.ShowedSubstitute = true;
        }
        s.Drew |= drew;
    }

    /// <summary>Kompass (Original 1835).</summary>
    private static void Compass(SKCanvas c, ElState s)
    {
        var tpl = s.Tpl("CompassControlTemplate");
        // Hier heißt das Feld <Texture> und ist ein Texturname, kein Block.
        string texName = Xml.Tx(tpl, "Texture");
        bool drew = false;
        if (texName.Length > 0 && s.W != 0 && s.H != 0)
            drew = s.Tex.Draw(c, texName, 0, 0, (float)s.W, (float)s.H, s.Box);

        if (!drew)
        {
            Placeholders.RadialDisc(c, s.Box,
                new SKColor(0x2A, 0x3A, 0x2A), new SKColor(0x14, 0x1A, 0x14),
                Placeholders.Brass(102));
            s.ShowedSubstitute = true;
        }
        s.Drew |= drew;
    }

    /// <summary>
    /// Reiterleiste (Original 1849). Anzahl und Namen stehen in
    /// &lt;Tab&gt;-Kindelementen; der sichtbare Reiter kommt aus den
    /// Vorschau-Schaltern.
    /// </summary>
    private static void Tabs(SKCanvas c, ElState s)
    {
        var tpl = s.Tpl("TabsTemplate");

        // Hintergrundfläche über das referenzierte FullResize-Template
        var bg = s.Find(Xml.Tx(tpl, "ControlAreaFullResizeImageTemplate"),
            "FullResizeImageTemplate");
        bool drew = false;
        if (bg is not null && s.W != 0 && s.H != 0)
            drew |= NineSlice.DrawFullResize(c, s.Tex, bg, s.W, s.H);

        var btn = s.Find(Xml.Tx(tpl, "TabButtonTemplate"),
            "ButtonTemplate", "HorizontalResizeButtonTemplate");
        var size = Pt(btn, "Size");

        var myTabs = s.Def.Elements()
            .Where(e => e.Name.LocalName == "Tab")
            .Select(t => new TabInfo(Xml.Tx(t, "Id"), Xml.NameOf(t, Xml.Tx(t, "Id"))))
            .ToList();

        if (myTabs.Count > 0)
        {
            // Reiter für die Reiterleiste der App melden.
            foreach (var t in myTabs)
                if (!s.Ctx.Tabs.Contains(t)) s.Ctx.Tabs.Add(t);
            s.Ctx.ActiveTab ??= s.Opt.ActiveTab ?? myTabs[0].Id;

            double ox = Num(Xml.Tx(tpl, "TabXOffset"));
            double oy = Num(Xml.Tx(tpl, "TabYOffset"));
            double bw = size?.X ?? 70, bh = size?.Y ?? 18;
            string fn = Xml.NameOf(Xml.Sub(btn, "Font"), "TokaFontRegular10");

            for (int i = 0; i < myTabs.Count; i++)
            {
                var t = myTabs[i];
                bool on = t.Id == s.Ctx.ActiveTab;
                float cx = (float)(ox + i * (bw + 1)), cy = (float)oy;
                var cell = new SKRect(cx, cy, (float)(cx + bw), (float)(cy + bh));

                c.Save();
                c.ClipRect(cell);
                c.Translate(cx, cy);
                var local = new SKRect(0, 0, (float)bw, (float)bh);
                bool drewCell = NineSlice.DrawArea(c, s.Tex, btn, bw, bh,
                    on ? "Pressed" : "Normal");
                if (!drewCell)
                {
                    Placeholders.VGradient(c, local,
                        on ? new SKColor(0x5C, 0x4D, 0x33) : new SKColor(0x33, 0x2C, 0x23),
                        on ? new SKColor(0x3D, 0x33, 0x25) : new SKColor(0x24, 0x1F, 0x19));
                    Placeholders.Border(c, local, new SKColor(0x17, 0x13, 0x0E));
                }
                TextDrawer.Draw(c, s.Fonts, fn, t.Name, local,
                    on ? SKColors.White : new SKColor(0xC3, 0xB7, 0x9F),
                    HAlign.Center, VAlign.Center);
                c.Restore();
                drew = true;
            }
        }

        if (!drew)
        {
            Placeholders.Fill(c, s.Box, Placeholders.Brass(20));
            s.ShowedSubstitute = true;
            using var p = new SKPaint
            {
                Color = Placeholders.Brass(89), IsStroke = true, StrokeWidth = 1,
            };
            c.DrawLine(0, (float)s.H - 0.5f, (float)s.W, (float)s.H - 0.5f, p);
        }
        s.Drew |= drew;
    }

    /// <summary>Symbolraster, z. B. Zauber- und Gegenstandsleisten (Original 1897).</summary>
    private static void IconSet(SKCanvas c, ElState s)
    {
        var tpl = s.Tpl("IconSetTemplate");
        var ico = s.Find(Xml.Tx(tpl, "IconTemplate"), "IconTemplate", "ImageAreaTemplate");
        var size = Pt(ico, "Size");
        double cw = size?.X ?? 16, ch = size?.Y ?? 16;
        double cp = Num(Xml.Tx(tpl, "CellPadding"));
        double lp = Num(Xml.Tx(tpl, "LinePadding"));

        // Anzahl bevorzugt aus <Rows>/<Columns>, sonst aus der Fläche ableiten
        double declCols = Num(Xml.Tx(s.Def, "Columns"));
        double declRows = Num(Xml.Tx(s.Def, "Rows"));
        int cols = (int)Math.Max(1, declCols != 0 ? declCols
            : (s.W != 0 ? Math.Floor(s.W / (cw + cp)) : 1));
        int rows = (int)Math.Max(1, declRows != 0 ? declRows
            : (s.H != 0 ? Math.Floor(s.H / (ch + lp)) : 1));

        if (s.W == 0) s.W = cols * (cw + cp) - cp;
        if (s.H == 0) s.H = rows * (ch + lp) - lp;

        bool drewAny = false;
        for (int r = 0; r < rows; r++)
        for (int col = 0; col < cols; col++)
        {
            float x = (float)(col * (cw + cp)), y = (float)(r * (ch + lp));
            var cell = new SKRect(x, y, (float)(x + cw), (float)(y + ch));
            c.Save();
            c.ClipRect(cell);
            c.Translate(x, y);
            bool drewCell = NineSlice.DrawArea(c, s.Tex, ico, cw, ch);
            c.Restore();
            if (!drewCell)
            {
                Placeholders.ContentAtRuntimeCell(c, cell, 77);
                s.ShowedSubstitute = true;
            }
            drewAny |= drewCell;
        }

        if (rows <= 0 || cols <= 0)
            Placeholders.Dashed(c, s.Box, Placeholders.Brass(77));
        s.Drew |= drewAny;
    }

    /// <summary>
    /// Eingabefeld (Original 1924). Das Original zeichnet hier bewusst nur
    /// eine Fläche: den Inhalt füllt im Spiel die Engine.
    /// </summary>
    private static void EditBox(SKCanvas c, ElState s)
    {
        Placeholders.Fill(c, s.Box, new SKColor(8, 10, 14, 153));
        Placeholders.Border(c, s.Box, Placeholders.Brass(77));
        s.ShowedSubstitute = true;
    }
}
