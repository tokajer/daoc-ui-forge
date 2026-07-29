using System.Text;
using DaocUiWerkstatt.Core.Ingest;
using Xunit;

namespace DaocUiWerkstatt.Tests;

public class PackageLoaderTests
{
    private static Dictionary<string, byte[]> Files(params (string path, string xml)[] entries)
    {
        var d = new Dictionary<string, byte[]>(StringComparer.Ordinal);
        foreach (var (path, xml) in entries)
            d[path] = Encoding.UTF8.GetBytes(xml);
        return d;
    }

    [Fact]
    public void RootXml_IsLoaded_SubfolderVariants_AreSkipped()
    {
        // Wurzeltiefe = 1. Die NF-Variante (Tiefe 2) muss ignoriert werden.
        var pkg = PackageLoader.Load(Files(
            ("windows.xml",
             "<Interface><WindowTemplate><Name>root_win</Name></WindowTemplate></Interface>"),
            ("nf/windows.xml",
             "<Interface><WindowTemplate><Name>nf_win</Name></WindowTemplate></Interface>")
        ));

        Assert.Contains(pkg.Windows, w => w.Id == "root_win");
        Assert.DoesNotContain(pkg.Windows, w => w.Id == "nf_win");
    }

    [Fact]
    public void WindowId_IsNotUsedAsIdentity_NameWins()
    {
        var pkg = PackageLoader.Load(Files(
            ("ctx.xml",
             "<Interface>" +
             "<WindowTemplate><Name>alpha</Name><WindowId>7</WindowId></WindowTemplate>" +
             "<WindowTemplate><Name>beta</Name><WindowId>7</WindowId></WindowTemplate>" +
             "</Interface>")
        ));

        // Vier gleiche WindowId, verschiedene Namen → hier zwei Fenster erhalten.
        Assert.Contains(pkg.Windows, w => w.Id == "alpha");
        Assert.Contains(pkg.Windows, w => w.Id == "beta");
    }

    [Fact]
    public void ShortNameTag_n_IsReadAsName()
    {
        // Manche Pakete nutzen <n> als Kurzform von <Name>.
        var pkg = PackageLoader.Load(Files(
            ("w.xml", "<Interface><WindowTemplate><n>kurz</n></WindowTemplate></Interface>")
        ));
        Assert.Contains(pkg.Windows, w => w.Id == "kurz");
    }

    [Fact]
    public void DuplicateTemplateName_LastLoadedWins()
    {
        // Beide in derselben Datei; die zweite Definition muss gewinnen.
        var pkg = PackageLoader.Load(Files(
            ("t.xml",
             "<Interface>" +
             "<ButtonTemplate><Name>dup</Name><Height>10</Height></ButtonTemplate>" +
             "<ButtonTemplate><Name>dup</Name><Height>20</Height></ButtonTemplate>" +
             "</Interface>")
        ));

        var tpl = PackageLoader.FindTemplate(pkg, "dup");
        Assert.NotNull(tpl);
        Assert.Equal("20", DaocUiWerkstatt.Core.Model.Xml.Tx(tpl!, "Height"));
    }

    [Fact]
    public void Templates_AreCollectedGenerically_ByTemplateSuffix()
    {
        var pkg = PackageLoader.Load(Files(
            ("t.xml",
             "<Interface>" +
             "<ExoticWidgetTemplate><Name>weird</Name></ExoticWidgetTemplate>" +
             "</Interface>")
        ));
        Assert.NotNull(PackageLoader.FindTemplate(pkg, "weird"));
    }

    [Fact]
    public void Textures_AreCaseInsensitive()
    {
        var pkg = PackageLoader.Load(Files(
            ("t.xml",
             "<Interface><Texture><Name>MyTex</Name><File>art/mytex.tga</File></Texture></Interface>")
        ));
        Assert.True(pkg.Textures.ContainsKey("mytex"));
        Assert.Equal("art/mytex.tga", pkg.Textures["MYTEX"]);
    }
}
