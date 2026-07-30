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
    /// Remove a window from the package and from its file.
    ///
    /// <para>The other windows of the same file are marked dirty as well: they
    /// share one <see cref="WindowDef.Doc"/>, so that file has to be written
    /// out again even though nothing in them changed. The original does the
    /// same (line 2589) — miss it and the deletion is simply not saved.</para>
    /// </summary>
    public static void DeleteWindow(Package pkg, WindowDef win)
    {
        win.Node.Remove();
        pkg.Windows.Remove(win);

        foreach (var other in pkg.Windows)
            if (string.Equals(other.File, win.File, StringComparison.OrdinalIgnoreCase))
                other.Dirty = true;
    }
}
