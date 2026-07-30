using System.Globalization;
using System.Xml.Linq;
using DaocUiWerkstatt.Core.Editing;
using DaocUiWerkstatt.Core.Model;
using DaocUiWerkstatt.Core.Render;
using Xunit;

namespace DaocUiWerkstatt.Tests;

/// <summary>
/// The writing side of the XML access (<c>ensure</c>/<c>setSub</c> in the
/// original) plus the question of which tag a value belongs in.
/// </summary>
public class XmlEditTests
{
    private static XElement Def(string inner = "") =>
        XElement.Parse($"<LabelDef>{inner}</LabelDef>");

    // -----------------------------------------------------------------
    // Ensure / SetSub
    // -----------------------------------------------------------------

    [Fact]
    public void Ensure_returns_the_existing_child_rather_than_a_second_one()
    {
        var def = Def("<Width>40</Width>");

        var got = XmlEdit.Ensure(def, "Width");

        Assert.Equal("40", got.Value);
        Assert.Single(def.Elements("Width"));
    }

    [Fact]
    public void Ensure_finds_case_insensitively_and_keeps_the_files_own_spelling()
    {
        // Real packages contain <Adaptername> beside <AdapterName>. Writing
        // must land in the element that is there, not create a twin.
        var def = Def("<Adaptername>group_health1</Adaptername>");

        XmlEdit.SetSub(def, "group_health2", "AdapterName");

        Assert.Single(def.Elements());
        Assert.Equal("Adaptername", def.Elements().First().Name.LocalName);
        Assert.Equal("group_health2", Xml.Tx(def, "AdapterName"));
    }

    [Fact]
    public void Ensure_appends_what_is_missing()
    {
        var def = Def();

        XmlEdit.Ensure(def, "Height");

        Assert.NotNull(Xml.Sub(def, "Height"));
    }

    [Fact]
    public void SetSub_creates_the_whole_path()
    {
        var def = Def();

        XmlEdit.SetSub(def, 12d, "Position", "X");
        XmlEdit.SetSub(def, 34d, "Position", "Y");

        var pos = Xml.Sub(def, "Position");
        Assert.NotNull(pos);
        Assert.Equal("12", Xml.Tx(pos, "X"));
        Assert.Equal("34", Xml.Tx(pos, "Y"));
        Assert.Single(def.Elements("Position"));
    }

    /// <summary>
    /// The reason the numeric overload exists. With a comma as the decimal
    /// separator the default ToString() writes "5,5", which
    /// <see cref="RenderMath.Num"/> reads back as 5 — a value altered by the
    /// machine's locale alone.
    ///
    /// <para>The culture is built by hand rather than fetched as "de-DE":
    /// the solution runs with <c>InvariantGlobalization</c>, so named cultures
    /// do not exist here. That switch has to come off for the planned German
    /// interface, and then the trap is live — which is exactly why the
    /// formatting must not depend on it.</para>
    /// </summary>
    [Fact]
    public void SetSub_writes_numbers_locale_independently()
    {
        var comma = (CultureInfo)CultureInfo.InvariantCulture.Clone();
        comma.NumberFormat.NumberDecimalSeparator = ",";

        var before = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = comma;
            Assert.Equal("5,5", 5.5.ToString());     // the trap really is armed

            var def = Def();
            XmlEdit.SetSub(def, 5.5, "Position", "X");

            Assert.Equal("5.5", Xml.Tx(Xml.Sub(def, "Position"), "X"));
            Assert.Equal(5.5, RenderMath.Num(Xml.Tx(Xml.Sub(def, "Position"), "X")));
        }
        finally
        {
            CultureInfo.CurrentCulture = before;
        }
    }

    [Fact]
    public void SetSub_writes_whole_numbers_without_a_decimal_point()
    {
        var def = Def();

        XmlEdit.SetSub(def, 40d, "Width");

        Assert.Equal("40", Xml.Tx(def, "Width"));
    }

    [Fact]
    public void SetOrRemove_deletes_on_an_empty_value()
    {
        var def = Def("<TemplateName>foo</TemplateName>");

        XmlEdit.SetOrRemove(def, "", "TemplateName");

        Assert.Null(Xml.Sub(def, "TemplateName"));
    }

    [Fact]
    public void SetOrRemove_sets_a_real_value()
    {
        var def = Def();

        XmlEdit.SetOrRemove(def, "bar", "TemplateName");

        Assert.Equal("bar", Xml.Tx(def, "TemplateName"));
    }

    // -----------------------------------------------------------------
    // Which tag a value belongs in
    // -----------------------------------------------------------------

    [Theory]
    [InlineData("<Data>x</Data>", "Data")]
    [InlineData("<Label>x</Label>", "Label")]
    [InlineData("<Text>x</Text>", "Text")]
    [InlineData("", "Data")]                                    // fallback
    [InlineData("<Label>x</Label><Data>y</Data>", "Data")]       // Data wins
    public void TextKey_writes_into_the_tag_that_is_there(string inner, string expected) =>
        Assert.Equal(expected, XmlEdit.TextKey(Def(inner)));

    [Theory]
    [InlineData("<Adapter>a</Adapter>", "Adapter")]
    [InlineData("<AdapterName>a</AdapterName>", "AdapterName")]
    [InlineData("<TextAdapterName>a</TextAdapterName>", "TextAdapterName")]
    [InlineData("", "AdapterName")]                              // fallback
    public void AdapterKey_writes_into_the_tag_that_is_there(string inner, string expected) =>
        Assert.Equal(expected, XmlEdit.AdapterKey(Def(inner)));

    /// <summary>
    /// The whole point of picking the key this way: what
    /// <see cref="SampleData.AdapterOf"/> reads has to be what the editor
    /// writes, otherwise typing into the field changes nothing on screen.
    /// </summary>
    [Theory]
    [InlineData("<Adapter>old</Adapter>")]
    [InlineData("<AdapterName>old</AdapterName>")]
    [InlineData("<TextAdapterName>old</TextAdapterName>")]
    [InlineData("<LabelAdapterName>old</LabelAdapterName>")]
    [InlineData("")]
    public void The_adapter_written_is_the_adapter_read_back(string inner)
    {
        var def = Def(inner);

        XmlEdit.SetSub(def, "player_health", XmlEdit.AdapterKey(def));

        Assert.Equal("player_health", SampleData.AdapterOf(def));
    }

    [Theory]
    [InlineData("<OnClickEvent>e</OnClickEvent>", "OnClickEvent")]
    [InlineData("<Onclickevent>e</Onclickevent>", "OnClickEvent")]  // same tag, other spelling
    [InlineData("<Command>e</Command>", "Command")]
    [InlineData("<ActionCode>e</ActionCode>", "ActionCode")]
    [InlineData("", "OnClickEvent")]                                // fallback
    public void EventKey_writes_into_the_tag_that_is_there(string inner, string expected) =>
        Assert.Equal(expected, XmlEdit.EventKey(Def(inner)));

    [Fact]
    public void EventOf_reads_in_the_order_of_the_original()
    {
        Assert.Equal("a", XmlEdit.EventOf(Def("<ActionCode>a</ActionCode><Command>b</Command>")));
        Assert.Equal("b", XmlEdit.EventOf(Def("<Command>b</Command><OnClickEvent>c</OnClickEvent>")));
        Assert.Equal("c", XmlEdit.EventOf(Def("<OnClickEvent>c</OnClickEvent>")));
        Assert.Equal("", XmlEdit.EventOf(Def()));
    }

    [Fact]
    public void The_event_written_is_the_event_read_back()
    {
        var def = Def("<Command>old</Command>");

        XmlEdit.SetSub(def, "quit", XmlEdit.EventKey(def));

        Assert.Equal("quit", XmlEdit.EventOf(def));
    }

    // -----------------------------------------------------------------
    // The id of a window
    // -----------------------------------------------------------------

    [Theory]
    [InlineData("<Name>chat</Name>", "Name")]
    [InlineData("<n>chat</n>", "n")]
    [InlineData("<WindowId>17</WindowId>", "WindowId")]
    [InlineData("<Name>chat</Name><WindowId>17</WindowId>", "Name")]
    [InlineData("", "Name")]
    public void WindowIdKey_writes_into_the_tag_the_id_came_from(string inner, string expected) =>
        Assert.Equal(expected, XmlEdit.WindowIdKey(XElement.Parse($"<WindowTemplate>{inner}</WindowTemplate>")));

    /// <summary>
    /// The point of the deviation from the original. It always writes
    /// &lt;WindowId&gt;, so on a window that carries a &lt;Name&gt; the rename
    /// is lost the moment the package is loaded again — and &lt;WindowId&gt;
    /// is not unique either.
    /// </summary>
    [Fact]
    public void The_window_id_written_is_the_window_id_read_back()
    {
        var win = XElement.Parse("<WindowTemplate><Name>chat</Name><WindowId>17</WindowId></WindowTemplate>");

        XmlEdit.SetSub(win, "chat_wide", XmlEdit.WindowIdKey(win));

        Assert.Equal("chat_wide", Xml.NameOf(win));
        Assert.Equal("17", Xml.Tx(win, "WindowId"));   // untouched — it is not the id
    }
}
