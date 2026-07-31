using System.Xml.Linq;
using DaocUiWerkstatt.Core.Model;

namespace DaocUiWerkstatt.Core.Editing;

/// <summary>
/// Edits at package level: renaming and removing whole windows. Ported from
/// <c>buildWindowGroup</c> of the HTML original (line 2560).
///
/// <para>Kept apart from <see cref="ElementEditor"/> because these touch the
/// model as well as the XML — the window list and the dirty marks have to stay
/// in step with the tree, and getting that wrong is only noticed on the next
/// load.</para>
/// </summary>
public static class PackageEditor
{
    /// <summary>
    /// Rename a window: the tag the id was read from is written (see
    /// <see cref="XmlEdit.WindowIdKey"/>), and the model follows.
    ///
    /// <para>An empty name is refused rather than applied. The loader drops
    /// windows without an id (SKILL §4), so an empty one would make the window
    /// vanish on the next load — silently, and only then.</para>
    /// </summary>
    /// <returns>Whether the name was taken.</returns>
    public static bool Rename(WindowDef win, string? id)
    {
        id = id?.Trim();
        if (string.IsNullOrEmpty(id)) return false;

        XmlEdit.SetSub(win.Node, id, XmlEdit.WindowIdKey(win.Node));
        win.Id = id;
        win.Name = id;
        win.Dirty = true;
        return true;
    }

    /// <summary>
    /// The file a node came from, or null when it belongs to no document the
    /// package knows — which happens to a node that has already been removed
    /// (<see cref="System.Xml.Linq.XObject.Document"/> is null then).
    /// </summary>
    public static string? FileOf(Package pkg, XObject node)
    {
        var doc = node.Document;
        if (doc is null) return null;

        foreach (var (key, candidate) in pkg.Docs)
            if (ReferenceEquals(candidate, doc))
                return key;

        return null;
    }

    /// <summary>
    /// Note that the file this node lives in has to be written out.
    ///
    /// <para>For a change that belongs to no window — a template edit, say.
    /// <see cref="PackageWriter.ChangedFiles"/> reads
    /// <see cref="Package.DirtyFiles"/> alongside the dirty windows, so this is
    /// all it takes. The windows of that file are deliberately <i>not</i>
    /// marked: nothing in them changed, and a dot beside them would claim
    /// otherwise. The original has to mark one, because its save list knows
    /// only windows (line 2826).</para>
    /// </summary>
    /// <returns>Whether a file was found to mark.</returns>
    public static bool MarkFileDirty(Package pkg, XObject node)
    {
        if (FileOf(pkg, node) is not string file) return false;
        pkg.DirtyFiles.Add(file);
        return true;
    }

    /// <summary>
    /// Remove a window from the package and from its file.
    ///
    /// <para>The other windows of the same file are marked dirty as well: they
    /// share one <see cref="WindowDef.Doc"/>, so that file has to be written
    /// out again even though nothing in them changed. The original does the
    /// same (line 2589) — miss it and the deletion is simply not saved.</para>
    ///
    /// <para>The file itself is noted too, which the original does not do. Its
    /// list of what to save is <c>windows.filter(w=&gt;w.dirty)</c>, and after
    /// deleting the <i>only</i> window of a file there is no dirty window left
    /// to name it — the deletion then never reaches the disk. See
    /// <see cref="PackageWriter.ChangedFiles"/>.</para>
    /// </summary>
    public static void DeleteWindow(Package pkg, WindowDef win)
    {
        XmlEdit.RemoveWithIndent(win.Node);
        pkg.Windows.Remove(win);
        pkg.DirtyFiles.Add(win.File);

        foreach (var other in pkg.Windows)
            if (string.Equals(other.File, win.File, StringComparison.OrdinalIgnoreCase))
                other.Dirty = true;
    }
}
