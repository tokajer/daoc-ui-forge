using System.Text;
using DaocUiWerkstatt.Core.Ingest;
using DaocUiWerkstatt.Core.Model;
using DaocUiWerkstatt.Core.Render;
using SkiaSharp;
using Xunit;

namespace DaocUiWerkstatt.Tests;

/// <summary>
/// Regressionsnetz für <see cref="WindowRenderer"/>. Schwerpunkt sind die
/// Regeln, die erst auf Fensterebene entstehen: Reiter, Inhaltsausdehnung
/// (<c>GrowWidth</c>/<c>GrowHeight</c>), Titelzone und der Überstand über
/// den Fensterrand hinaus (SKILL §4).
/// </summary>
public class WindowRendererTests
{
    /// <summary>Paket aus einem XML-Schnipsel, ohne Texturanteil.</summary>
    private static Package Pkg(string interfaceXml, params (string path, byte[] data)[] extra)
    {
        var files = new Dictionary<string, byte[]>(StringComparer.Ordinal)
        {
            ["windows.xml"] = Encoding.UTF8.GetBytes(interfaceXml),
        };
        foreach (var (path, data) in extra) files[path] = data;
        return PackageLoader.Load(files);
    }

    /// <summary>Ein Fenster zeichnen. Der Aufrufer gibt das Bild frei.</summary>
    private static RenderedWindow Render(Package pkg, string winId, RenderOptions? opt = null)
    {
        using var ctx = new RenderContext(pkg, opt ?? new RenderOptions());
        var win = pkg.Windows.Single(w => w.Id == winId);
        return WindowRenderer.Render(ctx, win);
    }

    /// <summary>Namen der gezeichneten Elemente — zum Prüfen, wer übrig blieb.</summary>
    private static string[] NamesOf(RenderedWindow w) =>
        w.Elements.Select(e => Xml.NameOf(e.Def, e.Tag)).ToArray();

    /// <summary>Einfarbiges PNG als Textur (der TextureCache lässt PNG über Skia laufen).</summary>
    private static byte[] SolidPng(int w, int h, SKColor color)
    {
        using var bmp = new SKBitmap(new SKImageInfo(w, h, SKColorType.Rgba8888, SKAlphaType.Premul));
        using (var c = new SKCanvas(bmp)) c.Clear(color);
        using var img = SKImage.FromBitmap(bmp);
        using var data = img.Encode(SKEncodedImageFormat.Png, 100);
        return data.ToArray();
    }

    /// <summary>Vorlagen für die Pixeltests: eine 10×10-Fläche und ein dehnbarer Hintergrund.</summary>
    private const string TextureXml = """
          <Texture><Name>tex</Name><File>tex.png</File></Texture>
          <ImageAreaTemplate><Name>rot</Name>
            <Texture><TextureName>tex</TextureName>
              <TopLeft><X>0</X><Y>0</Y></TopLeft></Texture>
            <Size><X>10</X><Y>10</Y></Size>
          </ImageAreaTemplate>
          <FullResizeImageTemplate><Name>flaeche</Name>
            <Texture><TextureName>tex</TextureName>
              <MiddleMiddle><X>0</X><Y>0</Y></MiddleMiddle></Texture>
            <MiddleWidth>4</MiddleWidth><MiddleHeight>4</MiddleHeight>
          </FullResizeImageTemplate>
        """;

    private static Package PkgWithTexture(string interfaceXml) =>
        Pkg(interfaceXml, ("tex.png", SolidPng(32, 32, new SKColor(255, 0, 0))));

    // ---------------------------------------------------------------
    // Titelbereich (SKILL §4)
    // ---------------------------------------------------------------

    [Fact]
    public void TitleHeight_WirdNichtGemalt()
    {
        /* Die Regel, die flache Fenster gerettet hat: <TitleHeight> ist die
           Ziehzone der Maus, kein Balken. Ein 15 px hohes Fenster (Clock)
           wäre sonst vollständig zugedeckt. */
        var pkg = Pkg("""
            <Interface><WindowTemplate><Name>w</Name>
              <Width>60</Width><Height>40</Height>
              <TitleWidth>60</TitleWidth><TitleHeight>20</TitleHeight>
            </WindowTemplate></Interface>
            """);

        using var res = Render(pkg, "w");

        Assert.Equal(20, res.Chrome.TitleHeight);   // gelesen …
        for (int y = 0; y < 20; y++)
        for (int x = 0; x < 60; x++)
            Assert.Equal(0, res.Bitmap.GetPixel(x, y).Alpha);   // … aber nicht gemalt
    }

    [Fact]
    public void TitleHeight_WirdNurAlsZoneGezeigt_WennVerlangt()
    {
        // Im Original ist der Umriss ohne #canvasHost.showzones durchsichtig.
        var pkg = Pkg("""
            <Interface><WindowTemplate><Name>w</Name>
              <Width>60</Width><Height>40</Height>
              <TitleWidth>60</TitleWidth><TitleHeight>20</TitleHeight>
            </WindowTemplate></Interface>
            """);

        using var res = Render(pkg, "w", new RenderOptions { ShowZones = true });

        Assert.True(res.Bitmap.GetPixel(30, 10).Alpha > 0, "Zone sollte angedeutet sein");
        Assert.Equal(0, res.Bitmap.GetPixel(30, 30).Alpha);   // unterhalb der Zone nicht
    }

    // ---------------------------------------------------------------
    // Reiter
    // ---------------------------------------------------------------

    /// <summary>
    /// Fenster mit zwei Reitern; je ein Textfeld hängt über
    /// &lt;ControlId&gt; an einem davon, ein drittes an keinem.
    /// </summary>
    private const string TabWindow = """
        <Interface><WindowTemplate><Name>w</Name>
          <Width>200</Width><Height>60</Height>
          <TabsDef><Name>leiste</Name><Width>200</Width><Height>18</Height>
            <Tab><Id>1</Id><Name>Erster</Name></Tab>
            <Tab><Id>2</Id><Name>Zweiter</Name></Tab>
            <TabControl><TabId>1</TabId><ControlId>10</ControlId></TabControl>
            <TabControl><TabId>2</TabId><ControlId>20</ControlId></TabControl>
          </TabsDef>
          <LabelDef><Name>nur_eins</Name><ControlId>10</ControlId>
            <Position><X>0</X><Y>20</Y></Position>
            <Width>40</Width><Height>12</Height><Label>a</Label></LabelDef>
          <LabelDef><Name>nur_zwei</Name><ControlId>20</ControlId>
            <Position><X>0</X><Y>40</Y></Position>
            <Width>40</Width><Height>12</Height><Label>b</Label></LabelDef>
          <LabelDef><Name>immer</Name>
            <Position><X>100</X><Y>20</Y></Position>
            <Width>40</Width><Height>12</Height><Label>c</Label></LabelDef>
        </WindowTemplate></Interface>
        """;

    [Fact]
    public void OhneVorgabe_IstDerErsteReiterAktiv()
    {
        var pkg = Pkg(TabWindow);
        using var res = Render(pkg, "w");

        Assert.Equal(new[] { "1", "2" }, res.Tabs.Select(t => t.Id));
        Assert.Equal("Erster", res.Tabs[0].Name);
        Assert.Equal("1", res.ActiveTab);
    }

    [Fact]
    public void ElementeFremderReiter_WerdenNichtGezeichnet()
    {
        var pkg = Pkg(TabWindow);

        using var ersterReiter = Render(pkg, "w");
        Assert.Contains("nur_eins", NamesOf(ersterReiter));
        Assert.DoesNotContain("nur_zwei", NamesOf(ersterReiter));
        Assert.Contains("immer", NamesOf(ersterReiter));   // ohne ControlId immer sichtbar

        using var zweiterReiter = Render(pkg, "w", new RenderOptions { ActiveTab = "2" });
        Assert.Contains("nur_zwei", NamesOf(zweiterReiter));
        Assert.DoesNotContain("nur_eins", NamesOf(zweiterReiter));
    }

    [Fact]
    public void UnbekannterReiter_FaelltAufDenErstenZurueck()
    {
        // Im Original ein globales activeTab, das nach dem Fensterwechsel
        // noch die Kennung des vorigen Fensters trug.
        var pkg = Pkg(TabWindow);
        using var res = Render(pkg, "w", new RenderOptions { ActiveTab = "99" });

        Assert.Equal("1", res.ActiveTab);
        Assert.Contains("nur_eins", NamesOf(res));
    }

    [Fact]
    public void DefCount_ZaehltAuchUebersprungeneElemente()
    {
        // Das Original zeigt „N Elemente" — gemeint sind die Knoten im
        // Fenster, nicht die tatsächlich gezeichneten.
        var pkg = Pkg(TabWindow);
        using var res = Render(pkg, "w");

        Assert.Equal(4, res.DefCount);       // TabsDef + drei Textfelder
        Assert.Equal(3, res.Elements.Count); // eines gehört dem anderen Reiter
    }

    // ---------------------------------------------------------------
    // Inhaltsausdehnung (SKILL §4)
    // ---------------------------------------------------------------

    [Fact]
    public void VersteckteReiter_DehnenDasFensterNicht()
    {
        /* Der Fall, der das Community-Fenster 690 statt 605 breit machte:
           Zählen die Elemente ALLER Reiter mit, wächst das Fenster auf die
           Summe aller Reiterinhalte. */
        var pkg = Pkg("""
            <Interface><WindowTemplate><Name>w</Name>
              <Width>200</Width><Height>60</Height>
              <TabsDef><Name>leiste</Name><Width>200</Width><Height>18</Height>
                <Tab><Id>1</Id><Name>Eins</Name></Tab>
                <Tab><Id>2</Id><Name>Zwei</Name></Tab>
                <TabControl><TabId>2</TabId><ControlId>20</ControlId></TabControl>
              </TabsDef>
              <LabelDef><Name>breit_im_zweiten</Name><ControlId>20</ControlId>
                <Position><X>200</X><Y>20</Y></Position>
                <Width>85</Width><Height>12</Height><Label>x</Label></LabelDef>
            </WindowTemplate></Interface>
            """);

        using var ersterReiter = Render(pkg, "w");
        Assert.Equal(200, ersterReiter.ContentWidth);   // nicht 285

        using var zweiterReiter = Render(pkg, "w", new RenderOptions { ActiveTab = "2" });
        Assert.Equal(285, zweiterReiter.ContentWidth);  // dort zählt es mit
    }

    [Fact]
    public void DehnbaresElement_ZaehltNurMitSeinemStartpunkt()
    {
        /* Sonst schaukelt sich die Fenstergröße hoch: das dehnbare Element
           wächst auf die Inhaltsbreite, die dadurch wieder größer wird … */
        var pkg = Pkg("""
            <Interface><WindowTemplate><Name>w</Name>
              <Width>100</Width><Height>50</Height>
              <FullResizeImageDef><Name>hg</Name>
                <Position><X>120</X><Y>0</Y></Position>
                <Width>90</Width><Height>20</Height>
                <Alignment><GrowWidth>true</GrowWidth></Alignment>
              </FullResizeImageDef>
            </WindowTemplate></Interface>
            """);

        using var res = Render(pkg, "w");

        Assert.Equal(120, res.ContentWidth);   // Startpunkt, nicht 120 + 90
    }

    [Fact]
    public void ZentrierteUndRandbezogeneElemente_ZaehlenNichtMit()
    {
        // Ihre Position entsteht erst aus der Fenstergröße, die hier gerade
        // ermittelt wird — sie dürfen sie darum nicht beeinflussen.
        var pkg = Pkg("""
            <Interface><WindowTemplate><Name>w</Name>
              <Width>100</Width><Height>50</Height>
              <LabelDef><Name>zentriert</Name>
                <Position><X>0</X><Y>200</Y></Position>
                <Width>300</Width><Height>12</Height><Label>a</Label>
                <Alignment><CenterHorizontally>true</CenterHorizontally></Alignment></LabelDef>
              <LabelDef><Name>rechts</Name>
                <Position><X>400</X><Y>0</Y></Position>
                <Width>50</Width><Height>12</Height><Label>b</Label>
                <Alignment><OffsetRight>true</OffsetRight></Alignment></LabelDef>
            </WindowTemplate></Interface>
            """);

        using var res = Render(pkg, "w");

        Assert.Equal(100, res.ContentWidth);
        Assert.Equal(50, res.ContentHeight);
        Assert.False(res.Grows);
    }

    [Fact]
    public void UnsichtbaresElement_WirdUebersprungen()
    {
        var pkg = Pkg("""
            <Interface><WindowTemplate><Name>w</Name>
              <Width>100</Width><Height>50</Height>
              <LabelDef><Name>weg</Name><Visible>false</Visible>
                <Position><X>0</X><Y>0</Y></Position>
                <Width>200</Width><Height>12</Height><Label>a</Label></LabelDef>
            </WindowTemplate></Interface>
            """);

        using var res = Render(pkg, "w");

        Assert.Empty(res.Elements);
        Assert.Equal(100, res.ContentWidth);   // dehnt das Fenster auch nicht
    }

    [Fact]
    public void GrowWidth_FuelltBisZurGemessenenInhaltsbreite()
    {
        /* Die Übergabe zwischen den beiden Ebenen: der WindowRenderer misst
           den Inhalt, der ElementRenderer liest ihn aus dem RenderContext.
           Bleibt die Messung aus, endet der Hintergrund an der deklarierten
           Breite und das mitgewachsene Fenster hat einen kahlen Streifen. */
        var pkg = PkgWithTexture($"""
            <Interface>
            {TextureXml}
              <WindowTemplate><Name>w</Name>
                <Width>100</Width><Height>40</Height>
                <FullResizeImageDef><Name>hg</Name>
                  <TemplateName>flaeche</TemplateName>
                  <Position><X>0</X><Y>0</Y></Position>
                  <Width>100</Width><Height>20</Height>
                  <Alignment><GrowWidth>true</GrowWidth></Alignment></FullResizeImageDef>
                <LabelDef><Name>weit_rechts</Name>
                  <Position><X>150</X><Y>25</Y></Position>
                  <Width>10</Width><Height>10</Height><Label>x</Label></LabelDef>
              </WindowTemplate>
            </Interface>
            """);

        using var res = Render(pkg, "w");

        Assert.Equal(160, res.ContentWidth);          // 150 + 10
        Assert.Equal(255, res.Bitmap.GetPixel(155, 10).Red);   // Hintergrund reicht bis dahin
    }

    // ---------------------------------------------------------------
    // Überstand über den Fensterrand
    // ---------------------------------------------------------------

    [Fact]
    public void NegativePosition_MachtPlatzImBild_UndVerschiebtDieLage()
    {
        /* Der Kompass sitzt in einem 14×14-Fenster auf negativen
           Positionen. Die Engine schneidet das nicht ab — ein Bild müsste es
           aber, deshalb wächst es nach links und oben. Die Lage der Elemente
           muss dann mitwandern, sonst zeigt die Mausauswahl daneben. */
        var pkg = PkgWithTexture($"""
            <Interface>
            {TextureXml}
              <WindowTemplate><Name>w</Name>
                <Width>60</Width><Height>60</Height>
                <ImageAreaDef><Name>ueber_den_rand</Name>
                  <TemplateName>rot</TemplateName>
                  <Position><X>-10</X><Y>-5</Y></Position></ImageAreaDef>
              </WindowTemplate>
            </Interface>
            """);

        using var res = Render(pkg, "w");

        Assert.Equal(new SKPointI(10, 5), res.Origin);
        Assert.Equal(70, res.Bitmap.Width);
        Assert.Equal(65, res.Bitmap.Height);

        // Lage in Bildkoordinaten: (-10,-5) + Origin = (0,0)
        Assert.Equal(new SKRect(0, 0, 10, 10), res.Elements[0].Bounds);
        Assert.Equal(255, res.Bitmap.GetPixel(5, 5).Red);
    }

    [Fact]
    public void InhaltUeberDerDeklariertenGroesse_VergroessertDasBild()
    {
        var pkg = PkgWithTexture($"""
            <Interface>
            {TextureXml}
              <WindowTemplate><Name>w</Name>
                <Width>100</Width><Height>50</Height>
                <ImageAreaDef><Name>ragt_raus</Name>
                  <TemplateName>rot</TemplateName>
                  <Position><X>95</X><Y>40</Y></Position></ImageAreaDef>
              </WindowTemplate>
            </Interface>
            """);

        using var res = Render(pkg, "w");

        Assert.Equal(105, res.Bitmap.Width);
        Assert.Equal(50, res.Bitmap.Height);
        Assert.Equal(new SKPointI(0, 0), res.Origin);
        Assert.Equal(255, res.Bitmap.GetPixel(100, 45).Red);   // jenseits der Deklaration

        // Hilfslinie um die deklarierte Größe: irgendwo auf der rechten
        // Kante (Spalte 99) muss ein Strich der Strichelung liegen.
        bool linie = Enumerable.Range(0, 50)
            .Any(y => res.Bitmap.GetPixel(99, y).Alpha > 0);
        Assert.True(linie, "Hilfslinie der deklarierten Fenstergröße fehlt");
    }

    [Fact]
    public void OhneUeberstand_BleibtDasBildSoGrossWieDeklariert()
    {
        var pkg = Pkg("""
            <Interface><WindowTemplate><Name>w</Name>
              <Width>80</Width><Height>30</Height>
              <LabelDef><Name>drin</Name>
                <Position><X>5</X><Y>5</Y></Position>
                <Width>20</Width><Height>10</Height><Label>a</Label></LabelDef>
            </WindowTemplate></Interface>
            """);

        using var res = Render(pkg, "w");

        Assert.Equal(80, res.Bitmap.Width);
        Assert.Equal(30, res.Bitmap.Height);
        Assert.False(res.Grows);
        Assert.False(res.Clipped);
        // Keine Hilfslinie: die rechte Kante bleibt leer.
        Assert.All(Enumerable.Range(0, 30),
            y => Assert.Equal(0, res.Bitmap.GetPixel(79, y).Alpha));
    }

    [Fact]
    public void FehlendeGroessenangaben_ErgebenDreihundertMalZweihundert()
    {
        // Rückfall des Originals (Zeile 2007).
        var pkg = Pkg("<Interface><WindowTemplate><Name>w</Name></WindowTemplate></Interface>");
        using var res = Render(pkg, "w");

        Assert.Equal(300, res.DeclaredWidth);
        Assert.Equal(200, res.DeclaredHeight);
        Assert.Equal(300, res.Bitmap.Width);
        Assert.Equal(200, res.Bitmap.Height);
    }

    // ---------------------------------------------------------------
    // Rahmenangaben und Zustände
    // ---------------------------------------------------------------

    [Fact]
    public void Eckknoepfe_WerdenGemeldet_AberNichtGemalt()
    {
        /* Bewusste Genauigkeit: im Original entstehen dafür <div>-Elemente
           ohne jede CSS-Regel — also ohne Größe und ohne Farbe. Eine Größe
           zu erfinden hieße, Pixel zu malen, die das Format nicht nennt. */
        var pkg = Pkg("""
            <Interface><WindowTemplate><Name>w</Name>
              <Width>40</Width><Height>40</Height>
              <CloseButton>true</CloseButton><MoveButton>true</MoveButton>
              <BottomRightResizeButton>true</BottomRightResizeButton>
              <ResizeButtonOffsetX>3</ResizeButtonOffsetX>
              <ResizeButtonOffsetY>4</ResizeButtonOffsetY>
            </WindowTemplate></Interface>
            """);

        using var res = Render(pkg, "w");

        Assert.True(res.Chrome.CloseButton);
        Assert.True(res.Chrome.MoveButton);
        Assert.True(res.Chrome.BottomRightResizeButton);
        Assert.False(res.Chrome.TopRightResizeButton);
        Assert.Equal(new SKPoint(3, 4), res.Chrome.ResizeButtonOffset);

        for (int y = 0; y < 40; y++)
        for (int x = 0; x < 40; x++)
            Assert.Equal(0, res.Bitmap.GetPixel(x, y).Alpha);
    }

    [Fact]
    public void Wirkungssymbole_UndGruppenfarben_WerdenErkannt()
    {
        // Nur mit ihnen lohnt die Zustandsauswahl der Vorschau.
        var ohne = Pkg("""
            <Interface><WindowTemplate><Name>w</Name><Width>20</Width><Height>20</Height>
              <IconDef><TemplateName>schlichtes_symbol</TemplateName></IconDef>
            </WindowTemplate></Interface>
            """);
        using (var res = Render(ohne, "w")) Assert.False(res.HasEffects);

        var mitEffekt = Pkg("""
            <Interface><WindowTemplate><Name>w</Name><Width>20</Width><Height>20</Height>
              <IconDef><TemplateName>healthbar_mez</TemplateName></IconDef>
            </WindowTemplate></Interface>
            """);
        using (var res = Render(mitEffekt, "w")) Assert.True(res.HasEffects);

        var mitFarbe = Pkg("""
            <Interface><WindowTemplate><Name>w</Name><Width>20</Width><Height>20</Height>
              <LabelDef><ColorAdapter>group_color3</ColorAdapter><Label>a</Label></LabelDef>
            </WindowTemplate></Interface>
            """);
        using (var res = Render(mitFarbe, "w")) Assert.True(res.HasEffects);
    }

    [Fact]
    public void UnbekannterElementtyp_LandetNichtImErgebnis()
    {
        // Im Original der Zweig `default: return null`.
        var pkg = Pkg("""
            <Interface><WindowTemplate><Name>w</Name>
              <Width>50</Width><Height>50</Height>
              <VoelligUnbekanntesDef><Name>fremd</Name>
                <Width>10</Width><Height>10</Height></VoelligUnbekanntesDef>
            </WindowTemplate></Interface>
            """);

        using var res = Render(pkg, "w");

        Assert.Empty(res.Elements);
        Assert.Equal(1, res.DefCount);   // gezählt wird es trotzdem
        Assert.Empty(res.Failures);
    }

    [Fact]
    public void FehlendeVorlage_WirdGezaehlt()
    {
        var pkg = Pkg("""
            <Interface><WindowTemplate><Name>w</Name>
              <Width>50</Width><Height>50</Height>
              <ImageAreaDef><Name>ohne</Name>
                <TemplateName>gibt_es_nicht</TemplateName>
                <Width>10</Width><Height>10</Height></ImageAreaDef>
            </WindowTemplate></Interface>
            """);

        using var res = Render(pkg, "w");

        Assert.Equal(1, res.MissingTemplateCount);
        Assert.Equal("gibt_es_nicht", res.Elements[0].MissingTemplate);
    }
}
