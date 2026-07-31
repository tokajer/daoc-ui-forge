using System.Text;
using DaocUiWerkstatt.Core.Editing;
using DaocUiWerkstatt.Core.Ingest;
using DaocUiWerkstatt.Core.Model;
using Xunit;

namespace DaocUiWerkstatt.Tests;

/// <summary>
/// The texture pane: which textures the package declares, how often they are
/// referred to, and which piece of one a template cuts out.
/// </summary>
public class TextureCatalogTests
{
    /// <summary>
    /// Four templates, each written the way a real package writes one: the
    /// texture name on the template or inside its &lt;Texture&gt; block, the
    /// start as &lt;TextureStart&gt; or &lt;TopLeft&gt;, the size as
    /// &lt;Width&gt;/&lt;Height&gt; or as &lt;Size&gt;.
    /// </summary>
    private const string BaseXml =
        "<?xml version=\"1.0\" encoding=\"ISO-8859-1\"?>\n" +
        "<Root_Element ID=\"DAOCUi\">\n" +
        "\t<Texture>\n" +
        "\t\t<Name>ui_main</Name>\n" +
        "\t\t<File>Assets/Textures/ui_main.tga</File>\n" +
        "\t</Texture>\n" +
        "\t<Texture>\n" +
        "\t\t<Name>icons</Name>\n" +
        "\t\t<File>Assets/Textures/icons.tga</File>\n" +
        "\t</Texture>\n" +
        "\t<Texture>\n" +
        "\t\t<Name>unused_tex</Name>\n" +
        "\t\t<File>Assets/Textures/unused.tga</File>\n" +
        "\t</Texture>\n" +
        "\t<ButtonTemplate>\n" +
        "\t\t<Name>gold_button</Name>\n" +
        "\t\t<TextureName>ui_main</TextureName>\n" +
        "\t\t<TextureStart>\n" +
        "\t\t\t<X>10</X>\n" +
        "\t\t\t<Y>20</Y>\n" +
        "\t\t</TextureStart>\n" +
        "\t\t<Width>64</Width>\n" +
        "\t\t<Height>16</Height>\n" +
        "\t</ButtonTemplate>\n" +
        "\t<ImageTemplate>\n" +
        "\t\t<Name>corner</Name>\n" +
        "\t\t<Texture>\n" +
        "\t\t\t<TextureName>ui_main</TextureName>\n" +
        "\t\t</Texture>\n" +
        "\t\t<TopLeft>\n" +
        "\t\t\t<X>0</X>\n" +
        "\t\t\t<Y>96</Y>\n" +
        "\t\t</TopLeft>\n" +
        "\t\t<Size>\n" +
        "\t\t\t<X>8</X>\n" +
        "\t\t\t<Y>8</Y>\n" +
        "\t\t</Size>\n" +
        "\t</ImageTemplate>\n" +
        "\t<ImageTemplate>\n" +
        "\t\t<Name>no_size</Name>\n" +
        "\t\t<TextureName>ui_main</TextureName>\n" +
        "\t\t<TextureStart>\n" +
        "\t\t\t<X>4</X>\n" +
        "\t\t\t<Y>4</Y>\n" +
        "\t\t</TextureStart>\n" +
        "\t</ImageTemplate>\n" +
        "\t<ImageTemplate>\n" +
        "\t\t<Name>no_start</Name>\n" +
        "\t\t<TextureName>ui_main</TextureName>\n" +
        "\t\t<Width>12</Width>\n" +
        "\t\t<Height>12</Height>\n" +
        "\t</ImageTemplate>\n" +
        "\t<WindowTemplate>\n" +
        "\t\t<Name>chat</Name>\n" +
        "\t\t<ImageDef>\n" +
        "\t\t\t<Name>badge</Name>\n" +
        "\t\t\t<TextureName>icons</TextureName>\n" +
        "\t\t</ImageDef>\n" +
        "\t</WindowTemplate>\n" +
        "</Root_Element>\n";

    private static Package Sample()
    {
        var files = new Dictionary<string, byte[]>(StringComparer.Ordinal)
        {
            ["base.xml"] = Encoding.UTF8.GetBytes(BaseXml),
        };
        return PackageLoader.Load(files, null);
    }

    // -----------------------------------------------------------------
    // The list
    // -----------------------------------------------------------------

    [Fact]
    public void All_lists_the_declared_textures_by_name_with_their_file()
    {
        var all = TextureCatalog.All(Sample());

        Assert.Equal(new[] { "icons", "ui_main", "unused_tex" }, all.Select(t => t.Name));
        Assert.Equal("Assets/Textures/icons.tga", all[0].Path);
    }

    [Fact]
    public void The_use_count_says_how_often_a_texture_is_named()
    {
        var all = TextureCatalog.All(Sample()).ToDictionary(t => t.Name);

        // Four templates name ui_main — one of them inside its <Texture> block.
        Assert.Equal(4, all["ui_main"].Uses);
        Assert.Equal(0, all["unused_tex"].Uses);
    }

    /// <summary>
    /// The original counts only what sits below a template. An element naming
    /// its texture directly — 18 of the 878 references in the reference package
    /// — would show as unused.
    /// </summary>
    [Fact]
    public void A_texture_named_by_a_window_element_counts_too()
    {
        Assert.Equal(1, TextureCatalog.All(Sample()).First(t => t.Name == "icons").Uses);
    }

    [Fact]
    public void Filter_matches_the_name()
    {
        var all = TextureCatalog.All(Sample());

        Assert.Equal(new[] { "ui_main" }, TextureCatalog.Filter(all, "MAIN").Select(t => t.Name));
        Assert.Equal(all.Count, TextureCatalog.Filter(all, null).Count());
    }

    // -----------------------------------------------------------------
    // What a template cuts out
    // -----------------------------------------------------------------

    [Fact]
    public void SlicesOf_reads_the_start_and_the_size_the_way_the_drawing_does()
    {
        var marks = TextureCatalog.SlicesOf(Sample(), "ui_main");

        // no_size and no_start have nothing to frame and stay out.
        Assert.Equal(new[] { "corner", "gold_button" }, marks.Select(m => m.Template));

        var button = marks.First(m => m.Template == "gold_button");
        Assert.Equal((10, 20, 64, 16), (button.X, button.Y, button.Width, button.Height));
    }

    [Fact]
    public void SlicesOf_falls_back_from_TextureStart_to_TopLeft_and_from_Width_to_Size()
    {
        var corner = TextureCatalog.SlicesOf(Sample(), "ui_main").First(m => m.Template == "corner");

        Assert.Equal((0, 96, 8, 8), (corner.X, corner.Y, corner.Width, corner.Height));
    }

    [Fact]
    public void SlicesOf_finds_the_texture_name_inside_the_Texture_block()
    {
        // "corner" declares its texture only in <Texture><TextureName>.
        Assert.Contains(TextureCatalog.SlicesOf(Sample(), "ui_main"), m => m.Template == "corner");
    }

    [Fact]
    public void SlicesOf_matches_the_name_without_regard_to_case()
    {
        Assert.NotEmpty(TextureCatalog.SlicesOf(Sample(), "UI_Main"));
    }

    [Fact]
    public void SlicesOf_says_nothing_for_a_texture_no_template_uses()
    {
        Assert.Empty(TextureCatalog.SlicesOf(Sample(), "unused_tex"));
        Assert.Empty(TextureCatalog.SlicesOf(Sample(), ""));
    }
}
