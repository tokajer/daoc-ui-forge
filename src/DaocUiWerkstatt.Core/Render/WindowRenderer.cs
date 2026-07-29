using System.Text.RegularExpressions;
using System.Xml.Linq;
using DaocUiWerkstatt.Core.Model;
using SkiaSharp;
using static DaocUiWerkstatt.Core.Render.RenderMath;

namespace DaocUiWerkstatt.Core.Render;

/// <summary>
/// Zeichnet ein ganzes Fenster in ein Bild. Portiert aus
/// <c>renderWindow</c> der HTML-Fassung (Zeile 1991–2186).
///
/// <para><b>Ablauf</b> (Reihenfolge ist wichtig und stammt aus dem Original):
/// Reiter einsammeln → Inhaltsausdehnung messen → Elemente zeichnen →
/// Überstand ausgleichen. Die Ausdehnung muss VOR den Elementen feststehen,
/// weil <c>&lt;GrowWidth&gt;</c>/<c>&lt;GrowHeight&gt;</c> darauf zugreifen
/// (über <see cref="RenderContext.GrowW"/>).</para>
///
/// <para><b>Warum wieder aufgezeichnet.</b> Elemente dürfen — wie im Spiel —
/// außerhalb des Fensterrahmens liegen, auch auf negativen Positionen (der
/// Kompass in einem 14×14-Fenster). Das Original schiebt dafür die
/// Zeichenfläche im DOM nachträglich zurecht; ein <see cref="SKBitmap"/>
/// braucht seine Größe vorher. Also derselbe Griff wie eine Ebene tiefer im
/// <see cref="ElementRenderer"/>: erst in eine <see cref="SKPicture"/>
/// aufzeichnen, dann verschoben abspielen.</para>
///
/// <para><b>Synchron</b> statt <c>async</c>: der <see cref="TextureCache"/>
/// lädt beim ersten Zugriff, darum entfällt der <c>renderSeq</c>-Zähler des
/// Originals (SKILL §5).</para>
///
/// <para><b>Nicht enthalten:</b> die Auswahlmarkierung des Originals
/// (<c>.dw.sel</c>, gestrichelt) und der schwache Umriss um die
/// Zeichenfläche (<c>.dw .surface::before</c>). Beides ist Zubehör der
/// Vorschau, nicht Teil des Fensters — es gehört in das Vorschau-Control der
/// App, damit das Bild hier nur Fensterpixel enthält.</para>
/// </summary>
public static class WindowRenderer
{
    /// <summary>
    /// Obergrenze für die Bildkante. Ein Tippfehler in einer
    /// <c>&lt;Position&gt;</c> (fünfstellige Werte kommen in gewachsenen
    /// Paketen vor) würde sonst Hunderte Megabyte belegen. Das Original
    /// hatte diese Grenze nicht — dort war es nur ein sehr großes
    /// <c>&lt;div&gt;</c>. Wird sie erreicht, ist der Überstand
    /// abgeschnitten; <see cref="RenderedWindow.Clipped"/> sagt das.
    /// </summary>
    public const int MaxSurface = 8192;

    /// <summary>Statuseffekt-Vorlagen: <c>*_mez</c>, <c>*_diz</c>, <c>*_psn</c>, <c>*_ns</c>.</summary>
    private static readonly Regex EffectTemplate =
        new(@"(_mez|_diz|_psn|_ns)\d?$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    /// <summary>Gruppenfarben: <c>group_color1</c> … (überschreiben festes &lt;Color&gt;).</summary>
    private static readonly Regex GroupColor =
        new(@"^group_color\d+$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    /// <summary>Ein Fenster des Pakets zeichnen.</summary>
    public static RenderedWindow Render(RenderContext ctx, WindowDef win) =>
        Render(ctx, win.Node);

    /// <summary>
    /// Einen &lt;WindowTemplate&gt;-Knoten zeichnen. Eigene Überladung, weil
    /// Tests und die Vorlagen-Vorschau nur den Knoten haben, kein
    /// <see cref="WindowDef"/>.
    /// </summary>
    public static RenderedWindow Render(RenderContext ctx, XElement node)
    {
        // Fehlende Größenangaben: 300 × 200 wie im Original (Zeile 2007).
        double declW = Num(Xml.Tx(node, "Width"), 300);
        double declH = Num(Xml.Tx(node, "Height"), 200);

        // Nur Kindelemente, deren Name auf "Def" endet, sind Elemente.
        // Alles andere (TabsDef-Geschwister wie TabControl, Metadaten) nicht.
        var kids = node.Elements()
            .Where(e => e.Name.LocalName.EndsWith("Def", StringComparison.Ordinal))
            .ToList();

        var tabMap = CollectTabs(ctx, node, kids);

        /* Inhaltsausdehnung — muss vor dem Zeichnen stehen (siehe oben).
           Manche Fenster (MiniInfo) wachsen im Spiel mit ihrem Inhalt: die
           deklarierte Größe ist nur der Ausgangswert. */
        var (contentW, contentH) = MeasureContent(ctx, kids, tabMap, declW, declH);
        ctx.GrowW = contentW;
        ctx.GrowH = contentH;

        // --- Elemente aufzeichnen (Original 2124–2137) ------------------
        var elements = new List<RenderedElement>();
        var failures = new List<ElementFailure>();

        var recorder = new SKPictureRecorder();
        var rec = recorder.BeginRecording(
            new SKRect(-MaxSurface, -MaxSurface, MaxSurface, MaxSurface));

        foreach (var def in kids)
        {
            if (HiddenByTab(ctx, tabMap, def)) continue;
            // <Visible>false</Visible> blendet aus (im Spiel SetVisibleAction).
            if (Xml.Tx(def, "Visible") == "false") continue;

            try
            {
                var el = ElementRenderer.Render(rec, ctx, def, declW, declH);
                if (el is not null) elements.Add(el);
            }
            catch (Exception ex)
            {
                // Im Original `catch(e){ el=null; }`: ein kaputtes Element
                // darf das Fenster nicht mitnehmen. Anders als dort bleibt
                // der Fehlschlag aber sichtbar — sonst sucht man ihn im
                // Prüfbericht vergebens.
                failures.Add(new ElementFailure(def.Name.LocalName,
                    Xml.NameOf(def, def.Name.LocalName), ex.Message));
            }
        }

        using var picture = recorder.EndRecording();
        recorder.Dispose();

        /* --- Überstand ausgleichen (Original 2140–2158) ----------------
           Gemessen wird an den Elementkästen, wie im Original an
           `surf.querySelectorAll('.el')` — dort zählen auch die auf
           display:none gesetzten Wirkungssymbole mit, weil der Umriss
           unabhängig von der Sichtbarkeit im DOM steht. */
        float minX = 0, minY = 0, maxX = (float)declW, maxY = (float)declH;
        foreach (var el in elements)
        {
            var b = el.Bounds;
            if (b.Left < minX) minX = b.Left;
            if (b.Top < minY) minY = b.Top;
            if (b.Right > maxX) maxX = b.Right;
            if (b.Bottom > maxY) maxY = b.Bottom;
        }

        int padL = (int)Math.Max(0, Math.Ceiling(-minX));
        int padT = (int)Math.Max(0, Math.Ceiling(-minY));
        bool overflow = padL != 0 || padT != 0 || maxX > declW || maxY > declH;

        int wantW = (int)Math.Ceiling(Math.Max(declW, maxX)) + padL;
        int wantH = (int)Math.Ceiling(Math.Max(declH, maxY)) + padT;
        int bmpW = Math.Clamp(wantW, 1, MaxSurface);
        int bmpH = Math.Clamp(wantH, 1, MaxSurface);

        // --- Abspielen -------------------------------------------------
        var bmp = new SKBitmap(new SKImageInfo(bmpW, bmpH,
            SKColorType.Rgba8888, SKAlphaType.Premul));
        using (var canvas = new SKCanvas(bmp))
        {
            canvas.Clear(SKColors.Transparent);

            var frame = new SKRect(padL, padT, padL + (float)declW, padT + (float)declH);

            /* Titelbereich: laut Doku nur die Zone zum Verschieben mit der
               Maus, KEIN sichtbares Element (SKILL §4). Früher stand hier im
               Original ein grauer Balken, der bei flachen Fenstern (Clock,
               15 px) den Inhalt verdeckte. Er liegt unter den Elementen —
               im Original durch die DOM-Reihenfolge, hier durch die
               Zeichenfolge. */
            double titleW = Num(Xml.Tx(node, "TitleWidth"));
            double titleH = Num(Xml.Tx(node, "TitleHeight"));
            if (ctx.Options.ShowZones && titleW > 0 && titleH > 0)
                Placeholders.TitleZone(canvas, new SKRect(padL, padT,
                    padL + (float)titleW, padT + (float)titleH));

            canvas.Save();
            canvas.Translate(padL, padT);
            canvas.DrawPicture(picture);
            canvas.Restore();

            // Lage der Elemente auf Bildkoordinaten umrechnen — darüber
            // laufen später Mausauswahl und Elementbaum.
            if (padL != 0 || padT != 0)
                foreach (var el in elements)
                {
                    var b = el.Bounds;
                    el.Bounds = new SKRect(b.Left + padL, b.Top + padT,
                        b.Right + padL, b.Bottom + padT);
                }

            // Hilfslinie über den Elementen (im Original z-index:1).
            if (overflow) Placeholders.DeclaredFrame(canvas, frame);
        }

        return new RenderedWindow
        {
            Bitmap = bmp,
            DeclaredWidth = declW,
            DeclaredHeight = declH,
            ContentWidth = contentW,
            ContentHeight = contentH,
            Origin = new SKPointI(padL, padT),
            Clipped = wantW > bmpW || wantH > bmpH,
            Elements = elements,
            Failures = failures,
            DefCount = kids.Count,
            Tabs = ctx.Tabs.ToList(),
            ActiveTab = ctx.ActiveTab,
            Chrome = ReadChrome(node),
            HasEffects = HasEffects(kids),
        };
    }

    /// <summary>
    /// Reiter des Fensters einsammeln (Original 2062–2084).
    ///
    /// <para>&lt;TabsDef&gt; listet die Reiter (&lt;Tab&gt;&lt;Id&gt;&lt;Name&gt;),
    /// &lt;TabControl&gt; ordnet über &lt;ControlId&gt; jedem Reiter die
    /// Elemente zu, die nur dort sichtbar sind. Elemente ohne Zuordnung sind
    /// immer sichtbar.</para>
    /// </summary>
    /// <returns>ControlId → Kennungen der Reiter, in denen sie erscheint.</returns>
    private static Dictionary<string, List<string>> CollectTabs(
        RenderContext ctx, XElement node, List<XElement> kids)
    {
        ctx.Tabs.Clear();
        ctx.ActiveTab = ctx.Options.ActiveTab;

        var map = new Dictionary<string, List<string>>(StringComparer.Ordinal);

        void AddTabControl(XElement tc)
        {
            string tid = Xml.Tx(tc, "TabId"), cid = Xml.Tx(tc, "ControlId");
            if (tid.Length == 0 || cid.Length == 0) return;
            if (!map.TryGetValue(cid, out var list)) map[cid] = list = new List<string>();
            list.Add(tid);
        }

        foreach (var def in kids)
        {
            if (def.Name.LocalName != "TabsDef") continue;
            foreach (var t in def.Elements().Where(c => c.Name.LocalName == "Tab"))
            {
                string id = Xml.Tx(t, "Id");
                if (id.Length == 0) continue;
                ctx.Tabs.Add(new TabInfo(id, Xml.NameOf(t, "Reiter " + id)));
            }

            foreach (var tc in def.Elements().Where(c => c.Name.LocalName == "TabControl"))
                AddTabControl(tc);
        }

        // Auch TabControl-Blöcke, die direkt im Fenster stehen.
        foreach (var tc in node.Elements().Where(c => c.Name.LocalName == "TabControl"))
            AddTabControl(tc);

        // Gewünschter Reiter nicht (mehr) vorhanden → der erste gilt.
        if (ctx.Tabs.Count > 0 && !ctx.Tabs.Any(t => t.Id == ctx.ActiveTab))
            ctx.ActiveTab = ctx.Tabs[0].Id;

        return map;
    }

    /// <summary>
    /// Gehört das Element zu einem anderen Reiter? Ohne Zuordnung ist es
    /// immer sichtbar.
    /// </summary>
    private static bool HiddenByTab(RenderContext ctx,
        Dictionary<string, List<string>> tabMap, XElement def)
    {
        if (ctx.Tabs.Count == 0) return false;
        string cid = Xml.Tx(def, "ControlId");
        if (cid.Length == 0) return false;
        if (!tabMap.TryGetValue(cid, out var ids)) return false;
        return !ids.Contains(ctx.ActiveTab, StringComparer.Ordinal);
    }

    /// <summary>
    /// Tatsächliche Inhaltsausdehnung (Original 2093–2122). Grundlage für
    /// <c>&lt;GrowWidth&gt;</c>/<c>&lt;GrowHeight&gt;</c>.
    ///
    /// <para>Die drei Regeln aus SKILL §4, die hier alle zusammenkommen:</para>
    /// <list type="bullet">
    /// <item>Elemente versteckter Reiter zählen NICHT mit — sonst dehnt sich
    /// das Fenster auf die Ausdehnung aller Reiter zusammen (das
    /// Community-Fenster wurde so 690 statt 605 breit).</item>
    /// <item>Zentrierte und randbezogene Elemente zählen nicht mit: ihre
    /// Position wird erst aus der Fenstergröße berechnet, die hier ja gerade
    /// entsteht.</item>
    /// <item>Bei dehnbaren Elementen zählt nur der Startpunkt, nicht die
    /// Größe — sonst schaukelt sich das Fenster an ihnen selbst hoch.</item>
    /// </list>
    ///
    /// <para>Gemessen wird an den XML-Knoten, nicht an
    /// <see cref="RenderedElement.Visible"/>: die Sichtbarkeit eines
    /// Wirkungssymbols steht erst nach dem Zeichnen fest, und das Zeichnen
    /// braucht das Ergebnis von hier. Das Original löst es genauso.</para>
    /// </summary>
    private static (double W, double H) MeasureContent(RenderContext ctx,
        List<XElement> kids, Dictionary<string, List<string>> tabMap,
        double declW, double declH)
    {
        double contentW = declW, contentH = declH;

        foreach (var def in kids)
        {
            if (HiddenByTab(ctx, tabMap, def)) continue;
            if (Xml.Tx(def, "Visible") == "false") continue;

            var al = Xml.Sub(def, "Alignment");
            bool grow = false;
            if (al is not null)
            {
                if (Flag(al, "CenterHorizontally") || Flag(al, "CenterVertically")) continue;
                if (!Flag(al, "TopLeft") && (Flag(al, "OffsetRight") || Flag(al, "OffsetBottom")))
                    continue;
                grow = Flag(al, "GrowWidth") || Flag(al, "GrowHeight");
            }

            var p = Pt(def, "Position") ?? new SKPoint(0, 0);
            double dw = Num(Xml.Tx(def, "Width")), dh = Num(Xml.Tx(def, "Height"));

            if (grow)
            {
                if (p.X > contentW) contentW = p.X;
                if (p.Y > contentH) contentH = p.Y;
            }
            else
            {
                if (dw > 0 && p.X + dw > contentW) contentW = p.X + dw;
                if (dh > 0 && p.Y + dh > contentH) contentH = p.Y + dh;
            }
        }

        return (contentW, contentH);
    }

    /// <summary>
    /// Eckknöpfe und Ziehzonen des Fensterrahmens (Doku 3.5, Original
    /// 2036–2060). Sie stehen nicht als Element im Fenster, sondern erzeugt
    /// die Engine aus dem Fenster-Template.
    ///
    /// <para><b>Warum hier nichts gezeichnet wird.</b> Das Original legt für
    /// jeden Knopf ein <c>&lt;div class="wbtn …"&gt;</c> an — zu dem es
    /// keine einzige CSS-Regel gibt. Die Knöpfe sind dort also ohne Größe
    /// und ohne Farbe, sichtbar wird nichts. Statt eine Größe zu erfinden
    /// (das Format nennt keine; nur den Versatz aus
    /// <c>ResizeButtonOffsetX/Y</c>), werden die Angaben als Daten
    /// weitergegeben. Das Vorschau-Control kann daraus Griffe zeichnen,
    /// und der spätere Prüfbericht sieht die Felder.</para>
    /// </summary>
    private static WindowChrome ReadChrome(XElement node)
    {
        bool Yes(string tag) => Xml.Tx(node, tag) == "true";
        return new WindowChrome
        {
            MoveButton = Yes("MoveButton"),
            CloseButton = Yes("CloseButton"),
            TopRightResizeButton = Yes("TopRightResizeButton"),
            BottomRightResizeButton = Yes("BottomRightResizeButton"),
            BottomLeftResizeButton = Yes("BottomLeftResizeButton"),
            ResizeButtonOffset = new SKPoint(
                (float)Num(Xml.Tx(node, "ResizeButtonOffsetX")),
                (float)Num(Xml.Tx(node, "ResizeButtonOffsetY"))),
            TitleWidth = Num(Xml.Tx(node, "TitleWidth")),
            TitleHeight = Num(Xml.Tx(node, "TitleHeight")),
        };
    }

    /// <summary>
    /// Hat das Fenster Wirkungssymbole oder Gruppenfarben? Nur dann lohnt
    /// die Zustandsauswahl der Vorschau (Original 2160–2163).
    /// </summary>
    private static bool HasEffects(List<XElement> kids)
    {
        foreach (var d in kids)
        {
            if (EffectTemplate.IsMatch(Xml.Tx(d, "TemplateName"))) return true;
            // Im Original zwei Abfragen (ColorAdapter/Coloradapter) — Xml.Tx
            // vergleicht den Elementnamen schon ohne Rücksicht auf Groß- und
            // Kleinschreibung.
            if (GroupColor.IsMatch(Xml.Tx(d, "ColorAdapter"))) return true;
        }
        return false;
    }

    /// <summary>Ein Ja/Nein-Feld im DAoC-Sinn: genau der Text „true".</summary>
    private static bool Flag(XElement? node, string tag) => Xml.Tx(node, tag) == "true";
}

/// <summary>
/// Ergebnis eines Fensterdurchgangs: das Bild und alles, was die App und
/// der Prüfbericht darüber wissen müssen. Ersetzt die Zeichenfläche samt
/// Statuszeilen des Originals.
///
/// <para>Der Aufrufer übernimmt das <see cref="Bitmap"/> — darum
/// <see cref="IDisposable"/>.</para>
/// </summary>
public sealed class RenderedWindow : IDisposable
{
    /// <summary>Das gezeichnete Fenster. Durchsichtig, wo nichts gemalt wurde.</summary>
    public required SKBitmap Bitmap { get; init; }

    /// <summary>Größe laut XML (&lt;Width&gt;/&lt;Height&gt;).</summary>
    public required double DeclaredWidth { get; init; }

    public required double DeclaredHeight { get; init; }

    /// <summary>
    /// Ausdehnung des Inhalts. Größer als die deklarierte Größe, wenn das
    /// Fenster im Spiel mitwächst; dehnbare Elemente füllen bis hierher.
    /// </summary>
    public required double ContentWidth { get; init; }

    public required double ContentHeight { get; init; }

    /// <summary>
    /// Lage des Fensterpunktes (0,0) im Bild. Ungleich (0,0), wenn Elemente
    /// auf negativen Positionen liegen — das Bild bekommt dann links bzw.
    /// oben Platz, damit sie sichtbar bleiben.
    /// </summary>
    public required SKPointI Origin { get; init; }

    /// <summary>Der Überstand hat <see cref="WindowRenderer.MaxSurface"/> überschritten.</summary>
    public bool Clipped { get; init; }

    /// <summary>
    /// Die gezeichneten Elemente mit ihrer Lage im Bild — Grundlage für
    /// Mausauswahl, Elementbaum und Prüfbericht.
    /// </summary>
    public required IReadOnlyList<RenderedElement> Elements { get; init; }

    /// <summary>Elemente, die eine Ausnahme geworfen haben (im Regelfall leer).</summary>
    public required IReadOnlyList<ElementFailure> Failures { get; init; }

    /// <summary>
    /// Zahl der Elementknoten im Fenster — auch der übersprungenen
    /// (versteckte Reiter, <c>&lt;Visible&gt;false&lt;/Visible&gt;</c>).
    /// Das Original zeigt sie als „N Elemente" an.
    /// </summary>
    public required int DefCount { get; init; }

    /// <summary>Reiter des Fensters; leer, wenn es keine gibt.</summary>
    public required IReadOnlyList<TabInfo> Tabs { get; init; }

    /// <summary>Der Reiter, dessen Elemente gezeichnet wurden.</summary>
    public string? ActiveTab { get; init; }

    /// <summary>Eckknöpfe und Ziehzonen des Rahmens.</summary>
    public required WindowChrome Chrome { get; init; }

    /// <summary>
    /// Fenster mit Wirkungssymbolen oder Gruppenfarben. Nur dort lohnt die
    /// Zustandsauswahl (<see cref="RenderOptions.SimulatedState"/>).
    /// </summary>
    public bool HasEffects { get; init; }

    /// <summary>Elemente, deren Vorlage im Paket fehlt.</summary>
    public int MissingTemplateCount =>
        Elements.Count(e => e.MissingTemplate is not null);

    /// <summary>Ragt der Inhalt über die deklarierte Größe hinaus?</summary>
    public bool Grows => ContentWidth > DeclaredWidth || ContentHeight > DeclaredHeight;

    public void Dispose() => Bitmap.Dispose();
}

/// <summary>
/// Eckknöpfe und Ziehzonen eines Fensters. Die Engine erzeugt sie aus dem
/// Fenster-Template, sie stehen nicht als Element in der XML.
/// </summary>
public sealed class WindowChrome
{
    public bool MoveButton { get; init; }
    public bool CloseButton { get; init; }

    /// <summary>Nur wirksam, wenn kein <see cref="CloseButton"/> gesetzt ist.</summary>
    public bool TopRightResizeButton { get; init; }

    public bool BottomRightResizeButton { get; init; }
    public bool BottomLeftResizeButton { get; init; }

    /// <summary>Versatz der unteren Größenknöpfe (ResizeButtonOffsetX/Y).</summary>
    public SKPoint ResizeButtonOffset { get; init; }

    /// <summary>Ziehzone zum Verschieben — kein sichtbarer Balken (SKILL §4).</summary>
    public double TitleWidth { get; init; }

    public double TitleHeight { get; init; }
}

/// <summary>Ein Element, das beim Zeichnen eine Ausnahme geworfen hat.</summary>
/// <param name="Tag">Elementtyp, z. B. "ButtonDef".</param>
/// <param name="Name">Name des Elements, soweit vorhanden.</param>
/// <param name="Message">Meldung der Ausnahme.</param>
public readonly record struct ElementFailure(string Tag, string Name, string Message);
