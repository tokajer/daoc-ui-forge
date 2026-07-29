using System.Xml.Linq;
using DaocUiWerkstatt.Core.Model;
using SkiaSharp;
using static DaocUiWerkstatt.Core.Render.RenderMath;

namespace DaocUiWerkstatt.Core.Render;

/// <summary>
/// Zeichnet ein einzelnes Element eines Fensters. Portiert aus
/// <c>renderEl</c> der HTML-Fassung (Zeile 1272–1986).
///
/// <para><b>Warum aufgezeichnet und nicht direkt gezeichnet.</b>
/// Das Original baut einen losgelösten <c>&lt;div&gt;</c>, zeichnet darin
/// in lokalen Koordinaten und setzt <c>left</c>/<c>top</c> ERST DANACH
/// (Zeile 1956). Das ist kein Zufall: Die randbezogene Ausrichtung
/// (<c>OffsetRight</c>, <c>OffsetBottom</c>, Zentrieren) braucht die
/// endgültige Breite und Höhe, und die stammt bei den meisten Elementtypen
/// erst aus der Vorlage. Ein <c>SKCanvas</c> will die Verschiebung aber vor
/// dem Zeichnen wissen. Deshalb wird der Inhalt in eine
/// <see cref="SKPicture"/> aufgezeichnet und anschließend verschoben und
/// beschnitten abgespielt — das genaue Gegenstück zum losgelösten
/// DOM-Knoten. So bleibt die Reihenfolge des Originals erhalten, statt die
/// Größenermittlung vom Zeichnen zu trennen und dabei auseinanderzulaufen.</para>
///
/// <para><b>Synchron.</b> Im Original war das <c>async</c> und brauchte
/// einen <c>renderSeq</c>-Abbruchzähler. Hier lädt der
/// <see cref="TextureCache"/> beim ersten Zugriff und behält das Ergebnis,
/// darum entfällt die Nebenläufigkeit (SKILL §5).</para>
/// </summary>
public static partial class ElementRenderer
{
    /// <summary>
    /// Aufzeichnungsfläche. Großzügig, weil die endgültige Größe des
    /// Elements zu diesem Zeitpunkt noch nicht feststeht; beim Abspielen
    /// wird ohnehin auf die Elementfläche beschnitten.
    /// </summary>
    private static readonly SKRect RecordArea = new(-4096, -4096, 8192, 8192);

    /// <summary>Standardfarbe für Beschriftungen auf Knöpfen (<c>#f0e6d0</c>).</summary>
    private static readonly SKColor LabelOnButton = new(0xF0, 0xE6, 0xD0);

    /// <summary>Standardfarbe für freistehende Textfelder (<c>#e8dcc0</c>).</summary>
    private static readonly SKColor LabelStandalone = new(0xE8, 0xDC, 0xC0);

    /// <summary>Gedämpfte Textfarbe für Listen und Textbereiche (<c>#c8bfa8</c>).</summary>
    private static readonly SKColor TextMuted = new(0xC8, 0xBF, 0xA8);

    /// <summary>
    /// Ein Element auf die Fläche zeichnen.
    /// </summary>
    /// <param name="canvas">Zielfläche des Fensters.</param>
    /// <param name="ctx">Paket, Texturen, Schriften, Schalter.</param>
    /// <param name="def">Der XML-Knoten des Elements.</param>
    /// <param name="winW">Fensterbreite (für Ausrichtung und Wachstum).</param>
    /// <param name="winH">Fensterhöhe.</param>
    /// <returns>
    /// Das gezeichnete Element samt Lage — Grundlage für Mausauswahl,
    /// Elementbaum und Prüfbericht. <c>null</c> bei unbekanntem Typ
    /// (im Original <c>default: return null</c>).
    /// </returns>
    public static RenderedElement? Render(SKCanvas canvas, RenderContext ctx,
        XElement def, double winW, double winH)
    {
        var s = new ElState(ctx, def, winW, winH);

        // --- Vorspann (Original 1273–1306) ---------------------------
        var pos = Pt(def, "Position") ?? new SKPoint(0, 0);
        s.W = Num(Xml.Tx(def, "Width"));
        s.H = Num(Xml.Tx(def, "Height"));

        // Manche Def-Typen benennen ihre Vorlage anders.
        s.TplName = First(def, "TemplateName", "Templatename",
            "HRButtonTemplateName", "ImageAreaTemplateName", "IconTemplateName");

        // Verweist das Element auf eine Vorlage, die es im Paket nicht gibt?
        string? missingTpl = null;
        if (s.TplName.Length > 0 && s.TplName != "none" && FindAny(ctx, s.TplName) is null)
        {
            missingTpl = s.TplName;
            ctx.Package.MissingTemplates.Add(s.TplName);
        }

        s.Align = Xml.Sub(def, "Alignment");
        double left = pos.X, top = pos.Y;

        // GrowWidth/GrowHeight: Das Element füllt das Fenster und wächst mit.
        // WICHTIG (SKILL §4): Gemessen wird ab dem Startpunkt des Elements.
        // Würde stattdessen die laufende Inhaltsgröße einbezogen, schaukelt
        // sich die Fenstergröße bei jedem Durchgang weiter hoch.
        if (s.Align is not null)
        {
            if (Flag(s.Align, "GrowWidth"))
                s.W = Math.Max(s.W, (ctx.GrowW != 0 ? ctx.GrowW : winW) - pos.X);
            if (Flag(s.Align, "GrowHeight"))
                s.H = Math.Max(s.H, (ctx.GrowH != 0 ? ctx.GrowH : winH) - pos.Y);
        }

        // Anzeigetexte OHNE Trimmen lesen: führende Leerzeichen sind in
        // DAoC-Paketen Ausrichtung, kein Zufall (siehe Xml.TxDisplay).
        s.Text = FirstDisplay(def, "Data", "Label", "Text");
        s.FontName = First(def, "FontName", "Font");

        // --- Inhalt aufzeichnen (Original 1308–1934) -----------------
        var recorder = new SKPictureRecorder();
        var rec = recorder.BeginRecording(RecordArea);
        bool known = Dispatch(rec, s);
        using var picture = recorder.EndRecording();
        recorder.Dispose();

        if (!known) return null;   // Original: default: return null

        // --- Randbezogene Ausrichtung (Original 1936–1959) -----------
        // Jetzt stehen W/H fest.
        if (s.Align is not null)
        {
            /* OffsetRight/OffsetBottom legen fest, an welchem Rand ein
               Element beim Vergrößern des Fensters „klebt".

               Senkrecht: <OffsetBottom> misst IMMER vom unteren Rand —
               auch zusammen mit TopLeft. In custom3 bildet die betroffene
               Gruppe (Balken, Prozentwert, Realm-Rank/Level/Rp,
               Trennlinie) so eine zusammenhängende Fußzeile.

               Waagerecht gilt das bewusst NICHT: Knopfreihen wie in
               stats_index_window tragen TopLeft+OffsetRight und würden
               sich sonst in der Reihenfolge umkehren. (SKILL §4) */
            bool anchored = Flag(s.Align, "TopLeft");
            if (!anchored && (Flag(s.Align, "Right") || Flag(s.Align, "EndAligned")
                              || Flag(s.Align, "OffsetRight")))
                left = winW - s.W - pos.X;
            if (Flag(s.Align, "Bottom") || Flag(s.Align, "OffsetBottom"))
                top = winH - s.H - pos.Y;
            if (Flag(s.Align, "CenterHorizontally"))
            {
                if (s.W == 0) s.W = winW;
                left = JsRound((winW - s.W) / 2);
            }
            if (Flag(s.Align, "CenterVertically"))
            {
                if (s.H == 0) s.H = winH;
                top = JsRound((winH - s.H) / 2);
            }
        }

        float bx = (float)JsRound(left), by = (float)JsRound(top);

        // Ohne <Width>/<Height> war der Kasten im Original inhaltsgroß.
        // Für die Trefferfläche zählt daher die gemessene Ausdehnung — ohne
        // sie wäre ein Textfeld ohne <Width> null Pixel breit und nicht
        // anklickbar.
        float visW = s.W != 0 ? (float)JsRound(s.W) : s.ContentW;
        float visH = s.H != 0 ? (float)JsRound(s.H) : s.ContentH;
        var bounds = new SKRect(bx, by, bx + visW, by + visH);

        /* --- Prüfbericht: Textur deklariert, aber nicht im Paket ------
           Die Vorlage ist da, es wurde aber keine Texturfläche gezeichnet.
           Ohne Markierung bliebe ein leerer Rahmen stehen, der wie ein
           echtes Bedienelement aussieht (Original 1965–1984).

           ABWEICHUNG VOM ORIGINAL (bewusst): Dort hängt die Bedingung an
           `el.childElementCount`. Die Zeichenfunktionen geben aber immer
           einen Host-<div> zurück, der bedingungslos angehängt wird — bei
           einfachen Bild- und Knopfelementen ist die Zahl also nie 0, und
           die Markierung greift genau da nicht, wo ihr eigener Kommentar
           sie vorsieht. Nur die Zweige, in denen der Autor zusätzlich
           `if(...childElementCount)` geschrieben hat, markieren überhaupt.
           Hier zählt stattdessen, ob Texturpixel gezeichnet wurden und ob
           der Zweig schon selbst einen Ersatz gezeigt hat. */
        var noTex = missingTpl is null && !s.Drew && !s.ShowedSubstitute
            ? TexturesOutsidePackage(ctx, def, s.TplName)
            : Array.Empty<string>();

        var result = new RenderedElement
        {
            Def = def,
            Tag = def.Name.LocalName,
            Visible = !s.Hidden,
            MissingTemplate = missingTpl,
            MissingTextures = noTex,
        };
        result.Bounds = bounds;

        if (s.Hidden) return result;   // display:none — Lage gilt, Inhalt nicht

        // --- Abspielen ------------------------------------------------
        canvas.Save();
        // .el { overflow:hidden } — aber NUR auf den Achsen, deren Größe
        // wirklich deklariert ist. Ohne <Width> war der Kasten im Original
        // inhaltsbreit und hat nichts abgeschnitten; würde hier auf 0
        // beschnitten, verschwände der Inhalt vollständig.
        // CheckBoxDef schaltet den Beschnitt ganz ab (overflow:visible),
        // weil seine Beschriftung neben dem Kästchen steht.
        if (s.ClipContent)
            canvas.ClipRect(new SKRect(bx, by,
                s.W != 0 ? bx + (float)JsRound(s.W) : RecordArea.Right,
                s.H != 0 ? by + (float)JsRound(s.H) : RecordArea.Bottom));
        canvas.Translate(bx, by);
        canvas.DrawPicture(picture);
        canvas.Restore();

        // Marker zuletzt, damit sie über dem Inhalt liegen.
        if (ctx.Options.MarkMissing && missingTpl is not null)
            Placeholders.MissingTemplate(canvas, bounds);
        else if (noTex.Count > 0)
            Placeholders.TextureOutsidePackage(canvas, bounds);

        return result;
    }

    /// <summary>
    /// Typverzweigung. Gibt false zurück, wenn der Typ unbekannt ist —
    /// im Original der Zweig <c>default: return null</c>.
    /// </summary>
    private static bool Dispatch(SKCanvas c, ElState s)
    {
        switch (s.Tag)
        {
            case "FullResizeImageDef": FullResizeImage(c, s); return true;

            case "HorizontalResizeImageDef":
            case "HorizontalResizeImageButtonDef":
            case "HorizontalResizeButtonDef": HorizontalResize(c, s); return true;

            case "VerticalResizeImageDef": VerticalResize(c, s); return true;

            case "ImageAreaDef":
            case "DynamicImageDef": ImageArea(c, s); return true;

            case "ButtonDef":
            case "InvisibleButtonDef":
            case "CheckBoxDef": Button(c, s); return true;

            case "StatusBarDef":
            case "VerticalStatusbarDef": StatusBar(c, s); return true;

            case "StatusIconDef":
            case "IconDef":
            case "DockableIconDef": Icon(c, s); return true;

            case "ScalarLabelDef":
            case "LabelDef": Label(c, s); return true;

            case "ListBoxDef":
            case "TreeControlDef": ListBox(c, s); return true;

            case "TextAreaDef":
            case "ChatControlDef": TextArea(c, s); return true;

            case "ComboBoxDef": ComboBox(c, s); return true;
            case "HorizontalSliderDef": HorizontalSlider(c, s); return true;
            case "VerticalSliderDef": VerticalSlider(c, s); return true;
            case "CompassControlDef": Compass(c, s); return true;
            case "TabsDef": Tabs(c, s); return true;
            case "IconSetDef": IconSet(c, s); return true;

            case "EditBoxDef":
            case "ClickableEditBoxDef": EditBox(c, s); return true;

            default: return false;
        }
    }

    // --- gemeinsame Helfer -------------------------------------------

    /// <summary>Erster nichtleerer Textwert aus mehreren Schreibweisen.</summary>
    private static string First(XElement? node, params string[] tags)
    {
        foreach (var t in tags)
        {
            string v = Xml.Tx(node, t);
            if (v.Length > 0) return v;
        }
        return "";
    }

    /// <summary>
    /// Wie <see cref="First"/>, aber für Anzeigetexte: erhält führende
    /// Leerzeichen, die als Ausrichtung gemeint sind
    /// (siehe <see cref="Xml.TxDisplay"/>).
    /// </summary>
    private static string FirstDisplay(XElement? node, params string[] tags)
    {
        foreach (var t in tags)
        {
            string v = Xml.TxDisplay(node, t);
            if (v.Length > 0) return v;
        }
        return "";
    }

    /// <summary>Ein Ja/Nein-Feld im DAoC-Sinn: genau der Text „true".</summary>
    private static bool Flag(XElement? node, string tag) => Xml.Tx(node, tag) == "true";

    /// <summary>
    /// Zahl, bei der 0 als „nicht gesetzt" gilt. Bildet das JS-Muster
    /// <c>num(tx(x,'Height'),16)||16</c> nach: ein fehlender Wert UND eine
    /// ausdrückliche 0 führen beide zum Rückfall.
    /// </summary>
    private static double NumNz(string? s, double fallback)
    {
        double v = Num(s, fallback);
        return v != 0 ? v : fallback;
    }

    /// <summary>
    /// Erster Wert ungleich 0. Bildet die JS-Kette <c>a||b||c</c> auf
    /// Zahlenwerten nach, bei der 0 als „nicht gesetzt" gilt.
    /// </summary>
    private static double FirstNonZero(params double[] values)
    {
        foreach (double v in values)
            if (v != 0) return v;
        return 0;
    }

    /// <summary>Vorlage ohne Typvorgabe suchen (im Original <c>findTpl(name)</c>).</summary>
    private static XElement? FindAny(RenderContext ctx, string? name) =>
        Ingest.PackageLoader.FindTemplate(ctx.Package, name);

    /// <summary>
    /// Wert- und Maximumtabellen nachschlagen: erst die genaue
    /// Schreibweise, dann klein geschrieben — genau wie
    /// <c>A.s[ad]!==undefined?A.s[ad]:A.s[adl]</c> im Original. Absichtlich
    /// KEINE weitergehende Suche: der Zweig „kein Wert gefunden" ist im
    /// Original ein echter Fall mit eigener Behandlung.
    /// </summary>
    private static string? RefValue(IReadOnlyDictionary<string, string> table, string key)
    {
        if (table.TryGetValue(key, out var exact)) return exact;
        return table.TryGetValue(key.ToLowerInvariant(), out var lower) ? lower : null;
    }

    /// <summary>
    /// Farbtabelle nachschlagen. Hier sucht das Original ausdrücklich
    /// unabhängig von der Groß-/Kleinschreibung (Zeile 1593).
    /// </summary>
    private static string? RefColor(IReadOnlyDictionary<string, string> table, string key)
    {
        if (table.TryGetValue(key, out var exact)) return exact;
        foreach (var kv in table)
            if (string.Equals(kv.Key, key, StringComparison.OrdinalIgnoreCase))
                return kv.Value;
        return null;
    }

    /// <summary>
    /// Füllgrad aus den Referenzwerten: Wert/Maximum, sonst ein Wert, der
    /// als Prozentangabe taugt. <c>null</c>, wenn beides fehlschlägt.
    /// </summary>
    private static double? RefFraction(RenderContext ctx, string adapter, out double raw)
    {
        raw = double.NaN;
        string? cur = RefValue(ctx.Reference.Current, adapter);
        string? max = RefValue(ctx.Reference.Max, adapter);
        double c = Num(cur, double.NaN), mx = Num(max, double.NaN);
        raw = c;
        if (!double.IsNaN(c) && !double.IsNaN(mx) && mx > 0)
            return Math.Clamp(c / mx, 0, 1);
        if (!double.IsNaN(c) && c >= 0 && c <= 100) return c / 100;
        return null;
    }

    /// <summary>
    /// Texturen, die eine vorhandene Vorlage deklariert, die aber nicht im
    /// Paket liegen. Der übliche Fall ist ein Verweis in den Spielordner
    /// (<c>atlantis/emoticons.tga</c>) — das ist KEIN Paketfehler und wird
    /// im Prüfbericht getrennt ausgewiesen (SKILL §4).
    /// </summary>
    private static IReadOnlyList<string> TexturesOutsidePackage(
        RenderContext ctx, XElement def, string tplName)
    {
        List<string>? used = null;
        foreach (var name in new[]
                 {
                     tplName,
                     Xml.Tx(def, "ImageAreaTemplateName"),
                     Xml.Tx(def, "HRButtonTemplateName"),
                 })
        {
            if (name.Length == 0 || name == "none") continue;
            var tp = FindAny(ctx, name);
            if (tp is null) continue;
            var tb = Xml.Sub(tp, "Texture") ?? tp;
            string tn = Xml.Tx(tb, "TextureName");
            if (tn.Length == 0) tn = Xml.Tx(tp, "TextureName");
            if (tn.Length == 0 || tn == "none") continue;
            if (!ctx.Package.MissingTextures.Contains(tn)) continue;
            used ??= new List<string>();
            if (!used.Contains(tn, StringComparer.OrdinalIgnoreCase)) used.Add(tn);
        }
        return used ?? (IReadOnlyList<string>)Array.Empty<string>();
    }

    /// <summary>
    /// Laufender Zustand eines Elements. Im Original waren das lokale
    /// Variablen von <c>renderEl</c>; die Fallzweige verändern sie, darum
    /// eine Klasse statt eines Wertetyps.
    /// </summary>
    private sealed class ElState
    {
        public ElState(RenderContext ctx, XElement def, double winW, double winH)
        {
            Ctx = ctx;
            Def = def;
            Tag = def.Name.LocalName;
            WinW = winW;
            WinH = winH;
        }

        public RenderContext Ctx { get; }
        public XElement Def { get; }
        public string Tag { get; }
        public double WinW { get; }
        public double WinH { get; }

        public string TplName { get; set; } = "";
        public XElement? Align { get; set; }
        public string Text { get; set; } = "";
        public string FontName { get; set; } = "";

        /// <summary>Breite/Höhe — die Fallzweige verfeinern sie aus der Vorlage.</summary>
        public double W { get; set; }

        public double H { get; set; }

        /// <summary>Wurde tatsächlich etwas gezeichnet? Steuert die Behelfsdarstellung.</summary>
        public bool Drew { get; set; }

        /// <summary>
        /// Gemessene Inhaltsbreite, wenn kein &lt;Width&gt; gesetzt ist.
        /// Im Original bestimmte dort der Inhalt die Kastenbreite
        /// (CSS shrink-to-fit, weil <c>el.style.width</c> nur bei
        /// <c>if(w)</c> gesetzt wurde). Fließt NICHT in die Ausrichtung ein —
        /// die rechnet weiter mit <see cref="W"/> = 0, sonst verschieben sich
        /// rechts verankerte Elemente. Nur für Beschnitt und Trefferfläche.
        /// </summary>
        public float ContentW { get; set; }

        public float ContentH { get; set; }

        /// <summary>
        /// Der Zweig hat bereits einen eigenen Ersatz gezeigt (Streifen­muster,
        /// Behelfsfläche, Verlauf). Dann bleibt die allgemeine
        /// „Textur fehlt"-Markierung weg — sonst lägen zwei Marker
        /// übereinander.
        /// </summary>
        public bool ShowedSubstitute { get; set; }

        /// <summary>display:none — nur bei Wirkungssymbolen ohne passenden Zustand.</summary>
        public bool Hidden { get; set; }

        /// <summary>overflow:hidden (Regelfall). CheckBoxDef schaltet es ab.</summary>
        public bool ClipContent { get; set; } = true;

        // --- Bequemlichkeit ------------------------------------------
        public TextureCache Tex => Ctx.Textures;
        public FontProvider Fonts => Ctx.Fonts;
        public RenderOptions Opt => Ctx.Options;

        /// <summary>Vorlage des Elements suchen, bevorzugt in den erwarteten Typen.</summary>
        public XElement? Tpl(params string[] preferredTags) =>
            Ingest.PackageLoader.FindTemplate(Ctx.Package, TplName, preferredTags);

        /// <summary>Beliebige Vorlage nach Namen suchen.</summary>
        public XElement? Find(string? name, params string[] preferredTags) =>
            Ingest.PackageLoader.FindTemplate(Ctx.Package, name, preferredTags);

        /// <summary>Die Elementfläche in lokalen Koordinaten.</summary>
        public SKRect Box => new(0, 0, (float)W, (float)H);
    }
}
