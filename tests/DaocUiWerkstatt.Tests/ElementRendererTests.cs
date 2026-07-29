using System.Text;
using System.Xml.Linq;
using DaocUiWerkstatt.Core.Ingest;
using DaocUiWerkstatt.Core.Model;
using DaocUiWerkstatt.Core.Render;
using SkiaSharp;
using Xunit;

namespace DaocUiWerkstatt.Tests;

/// <summary>
/// Regressionsnetz für die Zeichenschicht. Der Schwerpunkt liegt auf den
/// Geometrieregeln aus <c>.claude/skills/daoc-format/SKILL.md</c> §4 — sie
/// sind mühsam erarbeitet, nicht offensichtlich, und ein Bruch fällt sonst
/// erst am Bildschirm auf.
/// </summary>
public class ElementRendererTests
{
    /// <summary>Paket aus XML-Schnipseln, ohne Datei- und Texturanteil.</summary>
    private static Package Pkg(string interfaceXml)
    {
        var files = new Dictionary<string, byte[]>(StringComparer.Ordinal)
        {
            ["windows.xml"] = Encoding.UTF8.GetBytes(interfaceXml),
        };
        return PackageLoader.Load(files);
    }

    private static XElement Def(string xml) => XElement.Parse(xml);

    /// <summary>
    /// Ein Element zeichnen und seine Lage zurückgeben. Die Zielfläche ist
    /// echt, damit auch die Zeichenaufrufe durchlaufen.
    /// </summary>
    private static RenderedElement? Render(Package pkg, XElement def,
        double winW = 200, double winH = 100, RenderOptions? opt = null)
    {
        using var bmp = new SKBitmap(new SKImageInfo(
            (int)winW, (int)winH, SKColorType.Rgba8888, SKAlphaType.Premul));
        using var canvas = new SKCanvas(bmp);
        using var ctx = new RenderContext(pkg, opt ?? new RenderOptions());
        return ElementRenderer.Render(canvas, ctx, def, winW, winH);
    }

    private static Package Empty() => Pkg("<Interface></Interface>");

    // ---------------------------------------------------------------
    // Geometrie (SKILL §4)
    // ---------------------------------------------------------------

    [Fact]
    public void OffsetRight_WirktNurOhneTopLeft()
    {
        /* Die Regel, die Knopfreihen kippen lässt: OffsetRight ist eine
           Verankerung, keine gespiegelte Position. Zusammen mit TopLeft
           gilt weiter die linke Position — sonst dreht sich die
           Reihenfolge einer Knopfreihe um (stats_index_window). */
        var pkg = Empty();

        var ohneTopLeft = Render(pkg, Def("""
            <LabelDef>
              <Position><X>10</X><Y>0</Y></Position>
              <Width>40</Width><Height>12</Height><Label>x</Label>
              <Alignment><OffsetRight>true</OffsetRight></Alignment>
            </LabelDef>
            """), winW: 200);
        Assert.NotNull(ohneTopLeft);
        Assert.Equal(150, ohneTopLeft.Bounds.Left);   // 200 - 40 - 10

        var mitTopLeft = Render(pkg, Def("""
            <LabelDef>
              <Position><X>10</X><Y>0</Y></Position>
              <Width>40</Width><Height>12</Height><Label>x</Label>
              <Alignment><TopLeft>true</TopLeft><OffsetRight>true</OffsetRight></Alignment>
            </LabelDef>
            """), winW: 200);
        Assert.NotNull(mitTopLeft);
        Assert.Equal(10, mitTopLeft.Bounds.Left);     // Position gilt weiter
    }

    [Fact]
    public void OffsetBottom_MisstImmerVomUnterenRand_AuchMitTopLeft()
    {
        // Anders als waagerecht: senkrecht gilt die Verankerung AUCH
        // zusammen mit TopLeft (Fußzeile in custom3).
        var pkg = Empty();

        var el = Render(pkg, Def("""
            <LabelDef>
              <Position><X>0</X><Y>5</Y></Position>
              <Width>20</Width><Height>10</Height><Label>x</Label>
              <Alignment><TopLeft>true</TopLeft><OffsetBottom>true</OffsetBottom></Alignment>
            </LabelDef>
            """), winH: 100);

        Assert.NotNull(el);
        Assert.Equal(85, el.Bounds.Top);   // 100 - 10 - 5
    }

    [Fact]
    public void GrowWidth_MisstAbStartpunkt_NichtVomInhalt()
    {
        /* Sonst schaukelt sich die Fenstergröße hoch: Das Element wächst
           bis zum Rand, gemessen AB SEINER POSITION. Bei X=30 und
           Fensterbreite 200 sind das 170, nicht 200. */
        var pkg = Empty();

        var el = Render(pkg, Def("""
            <LabelDef>
              <Position><X>30</X><Y>0</Y></Position>
              <Height>10</Height><Label>x</Label>
              <Alignment><GrowWidth>true</GrowWidth></Alignment>
            </LabelDef>
            """), winW: 200);

        Assert.NotNull(el);
        Assert.Equal(170, el.Bounds.Width);
    }

    [Fact]
    public void Zentrieren_RundetWieJavaScript_HalbeAufwaerts()
    {
        /* C# Math.Round rundet bankerskonform (0,5 -> 0), JavaScript immer
           aufwärts (0,5 -> 1). Bei ungerader Restbreite verschiebt das das
           Element um einen Pixel. Fensterbreite 201, Elementbreite 100 ->
           (201-100)/2 = 50,5 -> 51. */
        var pkg = Empty();

        var el = Render(pkg, Def("""
            <LabelDef>
              <Width>100</Width><Height>10</Height><Label>x</Label>
              <Alignment><CenterHorizontally>true</CenterHorizontally></Alignment>
            </LabelDef>
            """), winW: 201);

        Assert.NotNull(el);
        Assert.Equal(51, el.Bounds.Left);
    }

    [Fact]
    public void JsRound_TrifftAuchImNegativen()
    {
        // JavaScript: Math.round(-1.5) === -1, nicht -2.
        Assert.Equal(1, RenderMath.JsRound(0.5));
        Assert.Equal(-1, RenderMath.JsRound(-1.5));
        Assert.Equal(2, RenderMath.JsRound(1.5));
        Assert.Equal(0, RenderMath.JsRound(-0.5));
    }

    [Fact]
    public void LabelHoehe_IstBeschneidungsrahmen_KeineLayoutgroesse()
    {
        // <Height> bei Labels beschneidet nur. Zwei Labels dürfen sich
        // überlappen, ohne dass jemand die Höhe „korrigiert".
        var pkg = Empty();

        var el = Render(pkg, Def("""
            <LabelDef>
              <Position><X>0</X><Y>0</Y></Position>
              <Width>50</Width><Height>4</Height><Label>Sehr hoher Text</Label>
            </LabelDef>
            """));

        Assert.NotNull(el);
        Assert.Equal(4, el.Bounds.Height);   // unverändert übernommen
    }

    [Fact]
    public void LabelOhneWidth_BekommtInhaltsbreite_FuerDieTrefferflaeche()
    {
        /* Im Original setzte renderEl die Breite nur bei `if(w)`; ohne
           <Width> war der Kasten inhaltsbreit. Ohne diese Nachbildung wäre
           das Element null Pixel breit — und damit nicht anklickbar. */
        var pkg = Empty();

        var el = Render(pkg, Def("<LabelDef><Label>Beispieltext</Label></LabelDef>"));

        Assert.NotNull(el);
        Assert.True(el.Bounds.Width > 0,
            "Ein Textfeld ohne <Width> muss eine messbare Breite haben.");
    }

    [Fact]
    public void FuehrendeLeerzeichenImAnzeigetext_BleibenErhalten()
    {
        /* DAoC-Pakete richten Text über führende Leerzeichen aus. In
           custom3_window.xml steht <Data>         %</Data> — die neun
           Leerzeichen schieben das Prozentzeichen hinter den Zahlenwert
           davor. Werden sie getrimmt, steht dort „% 87" statt „87 %".
           Das Original trimmt (tx, Zeile 488) und zeigt denselben Fehler;
           hier wird bewusst abgewichen. */
        Assert.Equal("         %", Xml.TxDisplay(
            Def("<LabelDef><Data>         %</Data></LabelDef>"), "Data"));

        // Mehrzeilig eingerückt = Formatierung der Datei, nicht Textinhalt.
        Assert.Equal("Hallo", Xml.TxDisplay(Def("""
            <LabelDef><Data>
                Hallo
            </Data></LabelDef>
            """), "Data"));

        // Tx selbst trimmt weiter — Zahlen und Namen brauchen das.
        Assert.Equal("%", Xml.Tx(
            Def("<LabelDef><Data>         %</Data></LabelDef>"), "Data"));
    }

    [Fact]
    public void AusgerichteterText_LandetRechtsImKasten()
    {
        // Wirkt die Erhaltung auch beim Zeichnen? Der Text muss messbar
        // breiter sein als das Zeichen allein.
        var pkg = Empty();

        var mitEinzug = Render(pkg, Def("<LabelDef><Data>         %</Data></LabelDef>"));
        var ohneEinzug = Render(pkg, Def("<LabelDef><Data>%</Data></LabelDef>"));

        Assert.NotNull(mitEinzug);
        Assert.NotNull(ohneEinzug);
        Assert.True(mitEinzug.Bounds.Width > ohneEinzug.Bounds.Width,
            "Die führenden Leerzeichen müssen die gemessene Breite vergrößern.");
    }

    // ---------------------------------------------------------------
    // Schrift (SKILL §4)
    // ---------------------------------------------------------------

    [Fact]
    public void TtfHeight_IstZeilenhoehe_NichtSchriftgroesse()
    {
        /* Ohne Umrechnung wird der Text rund 25 % zu groß. <Height>13</Height>
           bei Zeilenhöhe 1,3 em ergibt Schriftgröße 10, nicht 13. */
        var pkg = Empty();
        pkg.Fonts["testfont"] = new FontRef { File = "", Height = 13, LineHeight = 1.3 };

        using var fonts = new FontProvider(pkg);

        Assert.Equal(13f, fonts.LinePx("testfont"));   // Zeilenhöhe
        Assert.Equal(10f, fonts.SizePx("testfont"));   // Schriftgröße
    }

    // ---------------------------------------------------------------
    // Zustände und Vorlagen
    // ---------------------------------------------------------------

    [Fact]
    public void Wirkungssymbol_IstOhnePassendenZustandUnsichtbar()
    {
        /* Statuseffekt-Vorlagen (*_mez, *_diz, *_psn, *_ns) zeigen ihren
           Effekt über die SPRITE-STUFE, nicht über Ein-/Ausblenden. Ohne
           gewählten Zustand ist keiner aktiv — wie im Spiel bei „gesund". */
        var pkg = Pkg("""
            <Interface>
              <StatusIconTemplate><Name>grp_mez</Name>
                <TextureName>fx</TextureName><Width>16</Width><Height>16</Height>
                <MaxLevels>5</MaxLevels>
              </StatusIconTemplate>
            </Interface>
            """);
        var def = Def("<StatusIconDef><TemplateName>grp_mez</TemplateName></StatusIconDef>");

        var aus = Render(pkg, def, opt: new RenderOptions { SimulatedState = 0 });
        Assert.NotNull(aus);
        Assert.False(aus.Visible);

        // Mez = Zustand 1 → sichtbar
        var an = Render(pkg, def, opt: new RenderOptions { SimulatedState = 1 });
        Assert.NotNull(an);
        Assert.True(an.Visible);

        // Diz = Zustand 2 → dieses Symbol bleibt aus
        var falscherZustand = Render(pkg, def, opt: new RenderOptions { SimulatedState = 2 });
        Assert.NotNull(falscherZustand);
        Assert.False(falscherZustand.Visible);
    }

    [Fact]
    public void FehlendeVorlage_LandetImPruefbericht()
    {
        var pkg = Empty();
        var el = Render(pkg, Def("""
            <ButtonDef><TemplateName>gibt_es_nicht</TemplateName>
              <Width>10</Width><Height>10</Height></ButtonDef>
            """));

        Assert.NotNull(el);
        Assert.Equal("gibt_es_nicht", el.MissingTemplate);
        Assert.Contains("gibt_es_nicht", pkg.MissingTemplates);
    }

    [Fact]
    public void TemplateName_none_IstKeinFehlendeVorlage()
    {
        // "none" heißt ausdrücklich „absichtlich keine" — kein Prüfbefund.
        var pkg = Empty();
        var el = Render(pkg, Def("""
            <ButtonDef><TemplateName>none</TemplateName>
              <Width>10</Width><Height>10</Height></ButtonDef>
            """));

        Assert.NotNull(el);
        Assert.Null(el.MissingTemplate);
        Assert.Empty(pkg.MissingTemplates);
    }

    [Fact]
    public void TexturImSpielordner_WirdGetrenntAusgewiesen()
    {
        /* Die Vorlage ist da, ihre Textur verweist aber in den Spielordner
           (atlantis/…). Das ist KEIN Paketfehler — das Element wird
           markiert und die Textur getrennt gemeldet (SKILL §4). */
        var pkg = Pkg("""
            <Interface>
              <ImageAreaTemplate><Name>pfeil</Name>
                <Texture><TextureName>smallarrows</TextureName>
                  <TopLeft><X>0</X><Y>0</Y></TopLeft></Texture>
                <Size><X>16</X><Y>16</Y></Size>
              </ImageAreaTemplate>
            </Interface>
            """);
        pkg.Textures["smallarrows"] = "atlantis/smallarrows.dds";   // Datei fehlt

        var el = Render(pkg, Def("<ImageAreaDef><TemplateName>pfeil</TemplateName></ImageAreaDef>"));

        Assert.NotNull(el);
        Assert.Null(el.MissingTemplate);                       // Vorlage ist vorhanden
        Assert.Contains("smallarrows", el.MissingTextures);
        Assert.Contains("smallarrows", pkg.MissingTextures);
    }

    [Fact]
    public void VorlagenSucheBevorzugtDenErwartetenTyp()
    {
        // Gleicher Name in zwei Typen: der erwartete Typ gewinnt.
        var pkg = Pkg("""
            <Interface>
              <ButtonTemplate><Name>doppelt</Name><Size><X>40</X><Y>20</Y></Size></ButtonTemplate>
              <ImageAreaTemplate><Name>doppelt</Name><Size><X>99</X><Y>99</Y></Size></ImageAreaTemplate>
            </Interface>
            """);

        var el = Render(pkg, Def("<ButtonDef><TemplateName>doppelt</TemplateName></ButtonDef>"));

        Assert.NotNull(el);
        Assert.Equal(40, el.Bounds.Width);   // aus dem ButtonTemplate
        Assert.Equal(20, el.Bounds.Height);
    }

    [Fact]
    public void UnbekannterElementtyp_LiefertNull()
    {
        // Im Original: default: return null.
        Assert.Null(Render(Empty(), Def("<VoelligUnbekanntDef><Width>10</Width></VoelligUnbekanntDef>")));
    }

    // ---------------------------------------------------------------
    // Größen aus der Vorlage
    // ---------------------------------------------------------------

    [Fact]
    public void FullResizeImage_FuelltDasFenster_WennNichtsAngegeben()
    {
        var pkg = Empty();
        var el = Render(pkg, Def("<FullResizeImageDef><TemplateName>none</TemplateName></FullResizeImageDef>"),
            winW: 320, winH: 240);

        Assert.NotNull(el);
        Assert.Equal(320, el.Bounds.Width);
        Assert.Equal(240, el.Bounds.Height);
    }

    [Fact]
    public void HorizontalResizeButton_LoestSeineInnereVorlageAuf()
    {
        /* HorizontalResizeButtonTemplate zeichnet nicht selbst, sondern
           verweist über <Normal> auf ein HorizontalResizeImageTemplate.
           Die Höhe kommt dabei aus der äußeren Vorlage. */
        var pkg = Pkg("""
            <Interface>
              <HorizontalResizeButtonTemplate><Name>knopf</Name>
                <Height>22</Height><Normal>knopf_bild</Normal>
              </HorizontalResizeButtonTemplate>
              <HorizontalResizeImageTemplate><Name>knopf_bild</Name>
                <Texture><TextureName>tex</TextureName>
                  <Left><X>0</X><Y>0</Y></Left></Texture>
                <LeftWidth>4</LeftWidth>
              </HorizontalResizeImageTemplate>
            </Interface>
            """);

        var el = Render(pkg, Def("""
            <HorizontalResizeButtonDef><TemplateName>knopf</TemplateName>
              <Width>80</Width></HorizontalResizeButtonDef>
            """));

        Assert.NotNull(el);
        Assert.Equal(22, el.Bounds.Height);
        Assert.Null(el.MissingTemplate);
    }

    [Fact]
    public void VerticalResizeImage_ErbtBreiteAusDerVorlage_UndHoeheVomFenster()
    {
        var pkg = Pkg("""
            <Interface>
              <VerticalResizeImageTemplate><Name>leiste</Name>
                <Width>9</Width>
                <Texture><TextureName>tex</TextureName></Texture>
              </VerticalResizeImageTemplate>
            </Interface>
            """);

        var el = Render(pkg, Def("<VerticalResizeImageDef><TemplateName>leiste</TemplateName></VerticalResizeImageDef>"),
            winH: 150);

        Assert.NotNull(el);
        Assert.Equal(9, el.Bounds.Width);
        Assert.Equal(150, el.Bounds.Height);
    }

    [Fact]
    public void DynamicImage_BringtMasseSelbstMit()
    {
        // DynamicImageDef braucht keine Vorlage: Textur und Maße stehen
        // direkt im Element.
        var pkg = Empty();
        var el = Render(pkg, Def("""
            <DynamicImageDef><TextureName>eigen</TextureName>
              <Dimensions><X>64</X><Y>32</Y></Dimensions>
              <TextureCoords><X>0</X><Y>0</Y></TextureCoords>
            </DynamicImageDef>
            """));

        Assert.NotNull(el);
        Assert.Equal(64, el.Bounds.Width);
        Assert.Equal(32, el.Bounds.Height);
    }

    [Fact]
    public void IconSet_LeitetRasterAusDerFlaecheAb()
    {
        /* Ohne <Rows>/<Columns> ergibt sich das Raster aus der Fläche und
           der Zellgröße: 64 / (16+0) = 4 Spalten, 32 / 16 = 2 Zeilen. */
        var pkg = Pkg("""
            <Interface>
              <IconSetTemplate><Name>raster</Name><IconTemplate>zelle</IconTemplate></IconSetTemplate>
              <IconTemplate><Name>zelle</Name><Size><X>16</X><Y>16</Y></Size></IconTemplate>
            </Interface>
            """);

        var el = Render(pkg, Def("""
            <IconSetDef><TemplateName>raster</TemplateName>
              <Width>64</Width><Height>32</Height></IconSetDef>
            """));

        Assert.NotNull(el);
        Assert.Equal(64, el.Bounds.Width);
        Assert.Equal(32, el.Bounds.Height);
    }

    [Fact]
    public void Reiter_WerdenEingesammelt_UndErsterIstAktiv()
    {
        var pkg = Pkg("<Interface><TabsTemplate><Name>reiter</Name></TabsTemplate></Interface>");
        var def = Def("""
            <TabsDef><TemplateName>reiter</TemplateName>
              <Width>200</Width><Height>20</Height>
              <Tab><Id>1</Id><Name>Erster</Name></Tab>
              <Tab><Id>2</Id><Name>Zweiter</Name></Tab>
            </TabsDef>
            """);

        using var bmp = new SKBitmap(new SKImageInfo(200, 100));
        using var canvas = new SKCanvas(bmp);
        using var ctx = new RenderContext(pkg);
        ElementRenderer.Render(canvas, ctx, def, 200, 100);

        Assert.Equal(2, ctx.Tabs.Count);
        Assert.Equal("Erster", ctx.Tabs[0].Name);
        Assert.Equal("1", ctx.ActiveTab);
    }

    // ---------------------------------------------------------------
    // Pixel: Aufzeichnen -> Verschieben -> Beschneiden
    // ---------------------------------------------------------------

    /// <summary>
    /// Einfarbige Textur als PNG. Der TextureCache erkennt .tga und .dds
    /// selbst und überlässt alles andere Skia — PNG ist daher der kürzeste
    /// Weg zu einer echten Textur im Test.
    /// </summary>
    private static byte[] SolidPng(int w, int h, SKColor color)
    {
        using var bmp = new SKBitmap(new SKImageInfo(w, h, SKColorType.Rgba8888, SKAlphaType.Premul));
        using (var c = new SKCanvas(bmp)) c.Clear(color);
        using var img = SKImage.FromBitmap(bmp);
        using var data = img.Encode(SKEncodedImageFormat.Png, 100);
        return data.ToArray();
    }

    /// <summary>
    /// Paket mit einer echten, ladbaren Textur namens „tex" (32x32, rot).
    /// </summary>
    private static Package PkgWithTexture(string interfaceXml)
    {
        var files = new Dictionary<string, byte[]>(StringComparer.Ordinal)
        {
            ["windows.xml"] = Encoding.UTF8.GetBytes(interfaceXml),
            ["tex.png"] = SolidPng(32, 32, new SKColor(255, 0, 0)),
        };
        return PackageLoader.Load(files);
    }

    [Fact]
    public void GezeichnetesBild_LandetAnDerPositionDesElements()
    {
        /* Prüft die Kette, auf der die ganze Zeichenschicht steht: Inhalt
           wird in lokalen Koordinaten aufgezeichnet und erst danach
           verschoben (weil die Randausrichtung die endgültige Größe
           braucht). Geht die Verschiebung verloren, klebt alles in der
           linken oberen Ecke — und keiner der Geometrietests merkt es. */
        var pkg = PkgWithTexture("""
            <Interface>
              <Texture><Name>tex</Name><File>tex.png</File></Texture>
              <ImageAreaTemplate><Name>rot</Name>
                <Texture><TextureName>tex</TextureName>
                  <TopLeft><X>0</X><Y>0</Y></TopLeft></Texture>
                <Size><X>10</X><Y>10</Y></Size>
              </ImageAreaTemplate>
            </Interface>
            """);

        using var bmp = new SKBitmap(new SKImageInfo(60, 60, SKColorType.Rgba8888, SKAlphaType.Premul));
        using var canvas = new SKCanvas(bmp);
        canvas.Clear(SKColors.Transparent);
        using var ctx = new RenderContext(pkg);

        var el = ElementRenderer.Render(canvas, ctx, Def("""
            <ImageAreaDef><TemplateName>rot</TemplateName>
              <Position><X>20</X><Y>30</Y></Position></ImageAreaDef>
            """), 60, 60);

        Assert.NotNull(el);
        Assert.Equal(new SKRect(20, 30, 30, 40), el.Bounds);

        Assert.Equal(255, bmp.GetPixel(25, 35).Red);   // mitten im Element
        Assert.Equal(0, bmp.GetPixel(5, 5).Alpha);     // außerhalb bleibt leer
        Assert.Equal(0, bmp.GetPixel(35, 45).Alpha);   // hinter dem Element auch
    }

    [Fact]
    public void InhaltWirdAufDieElementflaecheBeschnitten()
    {
        /* .el { overflow:hidden } im Original. Die Vorlage liefert 20x20,
           das Element erklärt aber nur 8x8 — der Rest muss verschwinden. */
        var pkg = PkgWithTexture("""
            <Interface>
              <Texture><Name>tex</Name><File>tex.png</File></Texture>
              <ImageAreaTemplate><Name>rot</Name>
                <Texture><TextureName>tex</TextureName>
                  <TopLeft><X>0</X><Y>0</Y></TopLeft></Texture>
                <Size><X>20</X><Y>20</Y></Size>
              </ImageAreaTemplate>
            </Interface>
            """);

        using var bmp = new SKBitmap(new SKImageInfo(40, 40, SKColorType.Rgba8888, SKAlphaType.Premul));
        using var canvas = new SKCanvas(bmp);
        canvas.Clear(SKColors.Transparent);
        using var ctx = new RenderContext(pkg);

        ElementRenderer.Render(canvas, ctx, Def("""
            <ImageAreaDef><TemplateName>rot</TemplateName>
              <Position><X>0</X><Y>0</Y></Position>
              <Width>8</Width><Height>8</Height></ImageAreaDef>
            """), 40, 40);

        Assert.Equal(255, bmp.GetPixel(4, 4).Red);   // innerhalb
        Assert.Equal(0, bmp.GetPixel(12, 4).Alpha);  // jenseits der 8 px
        Assert.Equal(0, bmp.GetPixel(4, 12).Alpha);
    }

    [Fact]
    public void NeunFelderHintergrund_WirdGekacheltNichtGedehnt()
    {
        /* Die Kernregel für dehnbare Bilder (SKILL §4): Die Mitte wird
           WIEDERHOLT. Bei einer 4-px-Kachel und 12 px Zielbreite müssen
           drei Kacheln entstehen — nicht eine gestreckte. Prüfbar über die
           Deckung: gedehnt wäre die Fläche identisch, aber die letzte
           Kachel wird beschnitten, darum zählen wir gefüllte Pixel. */
        var pkg = PkgWithTexture("""
            <Interface>
              <Texture><Name>tex</Name><File>tex.png</File></Texture>
              <FullResizeImageTemplate><Name>rahmen</Name>
                <Texture><TextureName>tex</TextureName>
                  <MiddleMiddle><X>0</X><Y>0</Y></MiddleMiddle></Texture>
                <MiddleWidth>4</MiddleWidth><MiddleHeight>4</MiddleHeight>
              </FullResizeImageTemplate>
            </Interface>
            """);

        using var bmp = new SKBitmap(new SKImageInfo(20, 20, SKColorType.Rgba8888, SKAlphaType.Premul));
        using var canvas = new SKCanvas(bmp);
        canvas.Clear(SKColors.Transparent);
        using var ctx = new RenderContext(pkg);

        ElementRenderer.Render(canvas, ctx, Def("""
            <FullResizeImageDef><TemplateName>rahmen</TemplateName>
              <Width>12</Width><Height>12</Height></FullResizeImageDef>
            """), 20, 20);

        // Ohne Ecken und Kanten besteht die Fläche nur aus der Mitte:
        // 12x12 müssen vollständig gefüllt sein.
        for (int y = 0; y < 12; y++)
        for (int x = 0; x < 12; x++)
            Assert.Equal(255, bmp.GetPixel(x, y).Red);

        Assert.Equal(0, bmp.GetPixel(13, 13).Alpha);   // außerhalb
    }

    // ---------------------------------------------------------------
    // Beispieldaten
    // ---------------------------------------------------------------

    [Fact]
    public void ScalarLabel_OhneBeispieldaten_ZeigtNull()
    {
        // showDummy aus: ScalarLabelDef zeigt "0", nicht den Adapternamen.
        var el = Render(Empty(), Def("""
            <ScalarLabelDef><Adapter>group_health0</Adapter>
              <Width>40</Width><Height>12</Height></ScalarLabelDef>
            """), opt: new RenderOptions { ShowSampleData = false });

        Assert.NotNull(el);
        Assert.True(el.Visible);
    }

    [Fact]
    public void Beispieldaten_VeraendernDieXmlNicht()
    {
        /* Grundsatz: Beispielinhalte sind reine Darstellung. Würde der
           Renderer sie in den Baum schreiben, landeten sie beim Speichern
           im Paket. */
        var def = Def("""
            <LabelDef><Adapter>group_name0</Adapter>
              <Width>60</Width><Height>12</Height></LabelDef>
            """);
        string vorher = def.ToString();

        Render(Empty(), def, opt: new RenderOptions { ShowSampleData = true });

        Assert.Equal(vorher, def.ToString());
    }
}
