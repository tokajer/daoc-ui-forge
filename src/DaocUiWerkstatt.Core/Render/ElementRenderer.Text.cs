using DaocUiWerkstatt.Core.Model;
using SkiaSharp;
using static DaocUiWerkstatt.Core.Render.RenderMath;

namespace DaocUiWerkstatt.Core.Render;

/// <summary>
/// Textelemente: Beschriftungen, Listen, Bäume und Textbereiche.
/// Portiert aus <c>renderEl</c>, Zweige <c>LabelDef</c> …
/// <c>ChatControlDef</c>.
/// </summary>
public static partial class ElementRenderer
{
    /// <summary>
    /// Farben der Statuseffekte, nachgemessen in
    /// <c>status_effect_icon.tga</c>: Mez, Diz, Gift, Nearsight.
    /// Ist ein Zustand simuliert, färbt sich der Name passend mit — so wie
    /// im Spiel, wo <c>group_colorN</c> die Wirkung widerspiegelt.
    /// </summary>
    private static readonly SKColor[] StateColors =
    {
        default,                        // 0 = kein Zustand
        new(0x00, 0xFF, 0xFF),          // 1 Mez
        new(0xFD, 0x8F, 0x4D),          // 2 Diz
        new(0x9B, 0xFF, 0x85),          // 3 Gift
        new(0xD1, 0x9D, 0xFB),          // 4 Nearsight
    };

    /// <summary>
    /// Freistehendes Textfeld (Original 1585).
    ///
    /// Zwei Eigenheiten (SKILL §4): &lt;Height&gt; ist hier ein
    /// BESCHNEIDUNGSRAHMEN, keine Layoutgröße — Überlappungen mit
    /// Nachbarelementen sind normal und kein Fehler. Und DAoC setzt den
    /// Text OBEN in den Kasten, nicht mittig.
    /// </summary>
    private static void Label(SKCanvas c, ElState s)
    {
        var col = ColorOf(s.Def, "Color", LabelStandalone);

        /* <ColorAdapter> färbt den Text zur Laufzeit ein — im Spiel z. B.
           rot, wenn ein Gruppenmitglied tot ist oder einen Status hat.
           Die feste <Color> ist nur der Ausgangswert. */
        string cad = First(s.Def, "ColorAdapter", "Coloradapter");
        if (s.Opt.ShowSampleData && cad.Length > 0)
        {
            string? hex = RefColor(s.Ctx.Reference.Colors, cad);
            if (hex is not null && TryHex(hex, out var fromAdapter)) col = fromAdapter;

            int st = s.Opt.SimulatedState;
            if (st > 0 && st < StateColors.Length && IsGroupColor(cad))
                col = StateColors[st];
        }

        float px = s.Fonts.SizePx(s.FontName);
        if (s.H == 0) s.H = px + 3;

        // Ausrichtung: <TextCentered> und <EndAligned> stehen direkt im Def,
        // CenterHorizontally/Right im <Alignment>-Block.
        var hAlign = HAlign.Start;
        if (Flag(s.Def, "TextCentered")) hAlign = HAlign.Center;
        else if (Flag(s.Def, "EndAligned")) hAlign = HAlign.End;
        else if (s.Align is not null && Flag(s.Align, "CenterHorizontally")) hAlign = HAlign.Center;
        else if (s.Align is not null && (Flag(s.Align, "Right") || Flag(s.Align, "EndAligned")))
            hAlign = HAlign.End;

        // Ohne <Width> ist der Kasten inhaltsbreit (CSS shrink-to-fit), und
        // dann bleibt jede waagerechte Ausrichtung wirkungslos.
        if (s.W == 0) hAlign = HAlign.Start;

        string shown = s.Text;
        bool fromSample = false;
        if (shown.Length == 0)
        {
            string ad = SampleData.AdapterOf(s.Def);
            if (s.Opt.ShowSampleData && ad.Length > 0)
            {
                shown = SampleData.For(ad, (int)Num(Xml.Tx(s.Def, "MaxCharacters")),
                    s.Ctx.Reference) ?? "";
                fromSample = shown.Length > 0;
            }
            else if (s.Tag == "ScalarLabelDef") shown = "0";
        }
        if (shown.Length == 0) return;

        // Beispielwerte etwas blasser (im Original opacity:.92).
        if (fromSample) col = col.WithAlpha((byte)(col.Alpha * 235 / 255));

        float boxW = s.W != 0 ? (float)s.W : RecordArea.Right;
        float widest = TextDrawer.Draw(c, s.Fonts, s.FontName, shown,
            new SKRect(0, 0, boxW, (float)s.H), col,
            hAlign, VAlign.Top, shadowAlpha: 204);   // rgba(0,0,0,.8)

        if (s.W == 0) s.ContentW = widest;
        s.Drew = true;
    }

    /// <summary>Entspricht <c>/^group_color\d+$/i</c>.</summary>
    private static bool IsGroupColor(string name)
    {
        const string prefix = "group_color";
        if (!name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) return false;
        string rest = name[prefix.Length..];
        return rest.Length > 0 && rest.All(char.IsAsciiDigit);
    }

    /// <summary>Sechsstelliger Hexwert ohne <c>#</c>, wie in colors.json.</summary>
    private static bool TryHex(string hex, out SKColor color)
    {
        color = default;
        if (hex.Length != 6) return false;
        if (!int.TryParse(hex, System.Globalization.NumberStyles.HexNumber,
                System.Globalization.CultureInfo.InvariantCulture, out int v)) return false;
        color = new SKColor((byte)(v >> 16), (byte)(v >> 8), (byte)v);
        return true;
    }

    /// <summary>
    /// Listenfeld und Baumansicht (Original 1627). Aufbau laut
    /// DAoCEd-Modell: Hintergrund-Vorlage, Zeilen aus IconTemplate +
    /// TextFont, optional eine Bildlaufleiste rechts.
    /// </summary>
    private static void ListBox(SKCanvas c, ElState s)
    {
        var tpl = s.Tpl("ListBoxTemplate", "TreeControlTemplate");
        string bgN = Xml.Tx(tpl, "BackgroundTemplate");
        var bgT = bgN.Length > 0 && bgN != "none" ? s.Find(bgN) : null;

        bool drewBg = bgT is not null && NineSlice.DrawArea(c, s.Tex, bgT, s.W, s.H);
        if (!drewBg)
        {
            Placeholders.Fill(c, s.Box, Placeholders.PanelDark);
            Placeholders.Border(c, s.Box, Placeholders.Brass(56));
            s.ShowedSubstitute = true;
        }
        s.Drew |= drewBg;

        if (!s.Opt.ShowSampleData || s.W <= 20 || s.H <= 12) return;

        var icoT = s.Find(Xml.Tx(tpl, "IconTemplate"), "IconTemplate", "ImageAreaTemplate");
        var isz = Pt(icoT, "Size");
        double iw = isz?.X ?? 0, ih = isz?.Y ?? 0;
        double lp = Num(Xml.Tx(tpl, "LinePadding"), 1);
        double cp = Num(Xml.Tx(tpl, "CellPadding"));
        var tf = Xml.Sub(tpl, "TextFont");
        string fn = s.FontName.Length > 0 ? s.FontName : Xml.NameOf(tf, "TokaFontRegular10");
        var col = tf is not null ? ColorOf(tf, "ColorNormal", LabelStandalone) : TextMuted;
        double tlo = Num(Xml.Tx(tpl, "TextLeftOffset"));
        double tto = Num(Xml.Tx(tpl, "TextTopOffset"));
        double rowH = Math.Max(ih, s.Fonts.SizePx(fn) + 2) + lp;
        if (rowH <= 0) return;

        // Bildlaufleiste rechts freihalten
        double sb = Flag(tpl, "DrawScroll") ? 8 : 0;
        int rows = (int)Math.Max(0, Math.Floor((s.H - tto) / rowH));

        /* Spalten (nur TreeControlDef): <Column1Offset>/<Column1Width> und
           <Column2Offset>/<Column2Width> legen fest, wo die beiden
           Textspalten beginnen und wie breit sie sind. Fehlen die Angaben,
           wird eine einzige Spalte gezeichnet, die den Rest der Zeile
           füllt. */
        double c1o = Num(Xml.Tx(s.Def, "Column1Offset"), double.NaN);
        double c1w = Num(Xml.Tx(s.Def, "Column1Width"), double.NaN);
        double c2o = Num(Xml.Tx(s.Def, "Column2Offset"), double.NaN);
        double c2w = Num(Xml.Tx(s.Def, "Column2Width"), double.NaN);
        bool hasCols = s.Tag == "TreeControlDef" && !double.IsNaN(c1o) && !double.IsNaN(c1w);

        for (int r = 0; r < Math.Min(rows, 6); r++)
        {
            double y = tto + r * rowH;

            if (iw > 0 && ih > 0)
            {
                var cell = new SKRect((float)cp, (float)y, (float)(cp + iw), (float)(y + ih));
                c.Save();
                c.ClipRect(cell);
                c.Translate(cell.Left, cell.Top);
                bool drewIcon = NineSlice.DrawArea(c, s.Tex, icoT, iw, ih);
                c.Restore();
                if (!drewIcon) Placeholders.ContentAtRuntimeCell(c, cell, 71);
            }

            void Cell(double left, double width, string text)
            {
                if (width <= 0) return;
                var box = new SKRect((float)left, (float)y,
                    (float)(left + width), (float)(y + rowH - lp));
                c.Save();
                c.ClipRect(box);
                TextDrawer.Draw(c, s.Fonts, fn, text, box, col,
                    HAlign.Start, VAlign.Center, shadowAlpha: 0);
                c.Restore();
            }

            if (hasCols)
            {
                // Spalte 2 endet spätestens am Listenrand (abzüglich Bildlaufleiste)
                Cell(c1o, Math.Min(c1w, Math.Max(0, s.W - c1o - sb)), "Eintrag " + (r + 1));
                if (!double.IsNaN(c2o) && !double.IsNaN(c2w) && c2o < s.W - sb)
                    Cell(c2o, Math.Min(c2w, Math.Max(0, s.W - c2o - sb)), "Wert " + (r + 1));
            }
            else
            {
                double indent = cp + (iw > 0 ? iw + 2 : 0) + tlo;
                Cell(indent, Math.Max(0, s.W - indent - sb), "Eintrag " + (r + 1));
            }
        }

        if (sb > 0)
        {
            var bar = new SKRect((float)(s.W - sb), 0, (float)s.W, (float)s.H);
            Placeholders.Fill(c, bar, Placeholders.Brass(26));
            using var p = new SKPaint
            {
                Color = Placeholders.Brass(56), IsStroke = true, StrokeWidth = 1,
            };
            c.DrawLine(bar.Left + 0.5f, 0, bar.Left + 0.5f, (float)s.H, p);
        }
    }

    /// <summary>
    /// Textbereich und Chatfenster (Original 1706).
    ///
    /// TextArea hat eine eigene Vorlage (<c>TextAreaTemplate</c>) mit
    /// BackgroundTemplate, TextOffset und Font — es ist KEIN Listenfeld mit
    /// Zeilen und Symbolen.
    /// </summary>
    private static void TextArea(SKCanvas c, ElState s)
    {
        var taT = s.Tpl("TextAreaTemplate", "ChatControlTemplate");
        string bgN = Xml.Tx(taT, "BackgroundTemplate");
        var taBg = bgN.Length > 0 && bgN != "none" ? s.Find(bgN) : null;

        bool drewBg = taBg is not null && s.W != 0 && s.H != 0
            && NineSlice.DrawArea(c, s.Tex, taBg, s.W, s.H);
        if (!drewBg)
        {
            Placeholders.Fill(c, s.Box, new SKColor(8, 10, 14, 128));
            Placeholders.Border(c, s.Box, Placeholders.Brass(56));
            s.ShowedSubstitute = true;
        }
        s.Drew |= drewBg;

        if (s.Tag == "ChatControlDef" && s.Opt.ShowSampleData)
        {
            DrawChat(c, s);
            return;
        }

        var off = Pt(taT, "TextOffset") ?? new SKPoint(3, 3);
        var taF = Xml.Sub(taT, "Font");
        string fn = s.FontName.Length > 0 ? s.FontName : Xml.NameOf(taF, "TokaFontRegular10");
        var col = taF is not null ? ColorOf(taF, "ColorNormal", TextMuted) : TextMuted;

        var box = new SKRect(off.X, off.Y, (float)s.W - 2, (float)s.H - 2);
        if (box.Width <= 0 || box.Height <= 0) return;

        if (s.Opt.ShowSampleData)
        {
            string raw = s.Text.Length > 0
                ? s.Text
                : SampleData.For(SampleData.AdapterOf(s.Def), 0, s.Ctx.Reference) ?? "";
            if (raw.Length == 0) return;

            /* <HasHotspots>/<HotspotDelineator>: Im Text markiert ein
               Trennzeichen (meist "{") anklickbare Stellen — im Spiel z. B.
               Questziele. Wir heben sie farblich hervor, damit sichtbar ist,
               dass der Bereich interaktiv ist. */
            string del = Xml.Tx(s.Def, "HotspotDelineator");
            if (Flag(s.Def, "HasHotspots") && del.Length > 0 && raw.Contains(del))
            {
                var parts = raw.Split(del);
                var runs = new List<TextDrawer.Run> { new(parts[0], col) };
                for (int i = 1; i < parts.Length; i++)
                    runs.Add(new TextDrawer.Run(parts[i], new SKColor(0x7F, 0xC4, 0xE8), true));
                c.Save();
                c.ClipRect(box);
                TextDrawer.DrawRuns(c, s.Fonts, fn, runs, box);
                c.Restore();
            }
            else
            {
                c.Save();
                c.ClipRect(box);
                TextDrawer.Draw(c, s.Fonts, fn, raw, box, col,
                    HAlign.Start, VAlign.Top, shadowAlpha: 0);
                c.Restore();
            }
        }
        else if (s.Text.Length > 0)
        {
            c.Save();
            c.ClipRect(box);
            TextDrawer.Draw(c, s.Fonts, s.FontName.Length > 0 ? s.FontName : "TokaFontRegular10",
                s.Text, box, TextMuted, HAlign.Start, VAlign.Top, shadowAlpha: 0);
            c.Restore();
        }
    }

    /// <summary>
    /// Beispielzeilen des Chatfensters. Die Zeilen der Referenzdaten
    /// beginnen mit <c>~RRGGBB</c> — das ist die Farbe der Zeile, nicht Text.
    /// </summary>
    private static void DrawChat(SKCanvas c, ElState s)
    {
        // <BufferName> wählt den Textpuffer (chat, system, …)
        string bufN = Xml.Tx(s.Def, "BufferName");
        if (bufN.Length == 0) bufN = "chat";
        if (!s.Ctx.Reference.Buffers.TryGetValue(bufN, out var lines))
            s.Ctx.Reference.Buffers.TryGetValue("chat", out lines);
        if (lines is null || lines.Count == 0) return;

        string fn = s.FontName.Length > 0 ? s.FontName : "TokaFontRegular11";
        // Der Chat setzt line-height:1.25 — nicht die Zeilenhöhe der Schrift.
        float rowH = s.Fonts.SizePx(fn) * 1.25f;
        var box = new SKRect(4, 2, (float)s.W - 4, (float)s.H - 2);  // padding:2px 4px
        if (box.Width <= 0 || box.Height <= 0) return;

        c.Save();
        c.ClipRect(box);
        float y = box.Top;
        foreach (string line in lines)
        {
            if (y >= box.Bottom) break;
            var (text, col) = SplitChatColor(line);
            TextDrawer.Draw(c, s.Fonts, fn, text,
                new SKRect(box.Left, y, box.Right, y + rowH), col,
                HAlign.Start, VAlign.Center, shadowAlpha: 0, lineHeight: rowH);
            y += rowH;
        }
        c.Restore();
    }

    /// <summary>Führendes <c>~RRGGBB</c> abtrennen (Original Zeile 1731).</summary>
    private static (string Text, SKColor Color) SplitChatColor(string line)
    {
        if (line.Length >= 7 && line[0] == '~'
            && TryHex(line[1..7], out var col))
            return (line[7..], col);
        return (line, TextMuted);
    }
}
