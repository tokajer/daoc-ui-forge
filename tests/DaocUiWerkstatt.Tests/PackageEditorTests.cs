using System.Xml.Linq;
using DaocUiWerkstatt.Core.Editing;
using DaocUiWerkstatt.Core.Model;
using Xunit;

namespace DaocUiWerkstatt.Tests;

/// <summary>Renaming and removing whole windows.</summary>
public class PackageEditorTests
{
    /// <summary>
    /// Two windows in one file plus one in another — the shape that makes the
    /// dirty marking on delete visible at all.
    /// </summary>
    private static Package TwoFiles()
    {
        var pkg = new Package();

        var docA = XDocument.Parse("""
            <Interface>
              <WindowTemplate><Name>chat</Name><WindowId>17</WindowId></WindowTemplate>
              <WindowTemplate><Name>combat</Name></WindowTemplate>
            </Interface>
            """);
        var docB = XDocument.Parse("""
            <Interface>
              <WindowTemplate><Name>compass</Name></WindowTemplate>
            </Interface>
            """);

        void Add(XDocument doc, string file, string id) =>
            pkg.Windows.Add(new WindowDef
            {
                Id = id,
                Name = id,
                File = file,
                Doc = doc,
                Node = doc.Root!.Elements("WindowTemplate")
                    .First(w => Xml.NameOf(w) == id),
            });

        Add(docA, "a.xml", "chat");
        Add(docA, "a.xml", "combat");
        Add(docB, "b.xml", "compass");
        return pkg;
    }

    private static WindowDef Pick(Package pkg, string id) => pkg.Windows.First(w => w.Id == id);

    // -----------------------------------------------------------------
    // Renaming
    // -----------------------------------------------------------------

    [Fact]
    public void Rename_writes_the_tag_and_keeps_the_model_in_step()
    {
        var pkg = TwoFiles();
        var win = Pick(pkg, "chat");

        Assert.True(PackageEditor.Rename(win, "chat_wide"));

        Assert.Equal("chat_wide", win.Id);
        Assert.Equal("chat_wide", Xml.NameOf(win.Node));
        Assert.True(win.Dirty);
    }

    /// <summary>
    /// The loader drops windows without an id (SKILL §4). Letting an empty
    /// name through would make the window vanish on the next load — silently,
    /// and only then.
    /// </summary>
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Rename_refuses_an_empty_name(string? id)
    {
        var pkg = TwoFiles();
        var win = Pick(pkg, "chat");

        Assert.False(PackageEditor.Rename(win, id));

        Assert.Equal("chat", win.Id);
        Assert.Equal("chat", Xml.NameOf(win.Node));
        Assert.False(win.Dirty);
    }

    [Fact]
    public void Rename_trims_the_name()
    {
        var pkg = TwoFiles();

        PackageEditor.Rename(Pick(pkg, "chat"), "  spaced  ");

        Assert.Equal("spaced", Xml.NameOf(Pick(pkg, "spaced").Node));
    }

    // -----------------------------------------------------------------
    // Deleting
    // -----------------------------------------------------------------

    [Fact]
    public void DeleteWindow_removes_it_from_the_list_and_from_the_tree()
    {
        var pkg = TwoFiles();
        var win = Pick(pkg, "chat");
        var doc = win.Doc;

        PackageEditor.DeleteWindow(pkg, win);

        Assert.DoesNotContain(pkg.Windows, w => w.Id == "chat");
        Assert.Single(doc.Root!.Elements("WindowTemplate"));
    }

    /// <summary>
    /// The windows of the same file share one document. That file has to be
    /// written out again even though nothing inside those windows changed —
    /// otherwise the deletion is simply never saved.
    /// </summary>
    [Fact]
    public void DeleteWindow_marks_the_other_windows_of_the_same_file_dirty()
    {
        var pkg = TwoFiles();

        PackageEditor.DeleteWindow(pkg, Pick(pkg, "chat"));

        Assert.True(Pick(pkg, "combat").Dirty);      // same file
        Assert.False(Pick(pkg, "compass").Dirty);    // a different one
    }
}
