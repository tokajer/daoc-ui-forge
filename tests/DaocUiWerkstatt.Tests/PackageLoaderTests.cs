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
        // Root depth = 1. The NF variant (depth 2) has to be ignored.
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

        // Four identical WindowIds, different names → two windows kept here.
        Assert.Contains(pkg.Windows, w => w.Id == "alpha");
        Assert.Contains(pkg.Windows, w => w.Id == "beta");
    }

    [Fact]
    public void ShortNameTag_n_IsReadAsName()
    {
        // Some packages use <n> as the short form of <Name>.
        var pkg = PackageLoader.Load(Files(
            ("w.xml", "<Interface><WindowTemplate><n>kurz</n></WindowTemplate></Interface>")
        ));
        Assert.Contains(pkg.Windows, w => w.Id == "kurz");
    }

    [Fact]
    public void DuplicateTemplateName_LastLoadedWins()
    {
        // Both in the same file; the second definition has to win.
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
