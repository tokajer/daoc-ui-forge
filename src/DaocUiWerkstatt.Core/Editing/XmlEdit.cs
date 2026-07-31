using System.Globalization;
using System.Xml.Linq;
using DaocUiWerkstatt.Core.Model;
using DaocUiWerkstatt.Core.Render;

namespace DaocUiWerkstatt.Core.Editing;

/// <summary>
/// Writing counterpart to <see cref="Xml"/>: the helpers the property editor
/// needs to put a value onto the XML tree. Ported from <c>ensure</c> and
/// <c>setSub</c> of the HTML original (lines 2304–2313).
///
/// <para>The principle of the original is kept: every change goes straight onto
/// the tree of <see cref="WindowDef.Doc"/>. Nothing is tracked alongside it, so
/// saving is a plain serialisation.</para>
/// </summary>
public static class XmlEdit
{
    /// <summary>
    /// The child element with this name, created and appended when absent.
    ///
    /// <para>Finding is case-insensitive (through <see cref="Xml.Sub"/>), so an
    /// existing <c>&lt;Adaptername&gt;</c> is found by "AdapterName" and keeps
    /// the spelling the file already uses. Only a genuinely new element gets
    /// the spelling passed in here.</para>
    /// </summary>
    public static XElement Ensure(XElement node, string tag)
    {
        var found = Xml.Sub(node, tag);
        if (found is not null) return found;

        // The namespace of the parent, so a namespaced document stays
        // consistent. DAoC files carry none, and then this is simply "".
        var created = new XElement(node.Name.Namespace + tag);

        // Behind the last child element, on a line of its own. Appending to the
        // node instead would put the new element after the whitespace that
        // indents the closing tag — the tag would then sit on the same line and
        // a one-value change would show up as two changed lines in the diff.
        var last = node.Elements().LastOrDefault();
        var indent = last is null ? null : IndentOf(last);
        if (last is not null && indent is not null) last.AddAfterSelf(indent.Value, created);
        else node.Add(created);

        return created;
    }

    // -----------------------------------------------------------------
    // Indentation
    // -----------------------------------------------------------------
    //
    // The loader parses with LoadOptions.PreserveWhitespace, so every line
    // break and indent of the file is in the tree as a text node. That is what
    // lets PackageWriter write an untouched file back byte for byte — and it
    // means an element moved on its own leaves its indentation behind. Two
    // elements end up on one line, the diff covers half the file, and none of
    // it is visible in the editor.
    //
    // The rule that holds it together: an element travels with the whitespace
    // in front of it, and lands in front of the whitespace of the element it
    // displaces.

    /// <summary>
    /// The whitespace directly in front of a node — its indentation — or null
    /// when the document carries none (parsed without
    /// <see cref="LoadOptions.PreserveWhitespace"/>, or all on one line).
    /// </summary>
    public static XText? IndentOf(XNode node) =>
        node.PreviousNode is XText t && t.Value.Trim().Length == 0 ? t : null;

    /// <summary>
    /// Take the node out of the tree together with its indentation, and return
    /// both so they can be put back somewhere else.
    /// </summary>
    private static (XText? Indent, XElement Element) Detach(XElement el)
    {
        var indent = IndentOf(el);
        indent?.Remove();
        el.Remove();
        return (indent, el);
    }

    /// <summary>Put a detached element back behind <paramref name="anchor"/>.</summary>
    private static void PlaceAfter(XElement anchor, (XText? Indent, XElement Element) it)
    {
        if (it.Indent is not null) anchor.AddAfterSelf(it.Indent, it.Element);
        else anchor.AddAfterSelf(it.Element);
    }

    /// <summary>
    /// Put a detached element back in front of <paramref name="anchor"/> — in
    /// front of the anchor's own indentation, so that the anchor keeps it and
    /// the newcomer starts the line.
    /// </summary>
    private static void PlaceBefore(XElement anchor, (XText? Indent, XElement Element) it)
    {
        XNode at = IndentOf(anchor) ?? (XNode)anchor;
        if (it.Indent is not null) at.AddBeforeSelf(it.Indent, it.Element);
        else at.AddBeforeSelf(it.Element);
    }

    /// <summary>Move an element behind <paramref name="anchor"/>, indentation and all.</summary>
    public static void MoveAfter(XElement el, XElement anchor) => PlaceAfter(anchor, Detach(el));

    /// <summary>Move an element in front of <paramref name="anchor"/>, indentation and all.</summary>
    public static void MoveBefore(XElement el, XElement anchor) => PlaceBefore(anchor, Detach(el));

    /// <summary>
    /// Insert a new element behind <paramref name="anchor"/>, on a line of its
    /// own with the anchor's indentation.
    /// </summary>
    public static void InsertAfter(XElement anchor, XElement fresh)
    {
        var indent = IndentOf(anchor);
        if (indent is not null) anchor.AddAfterSelf(new XText(indent.Value), fresh);
        else anchor.AddAfterSelf(fresh);
    }

    /// <summary>Remove an element and the indentation that belonged to it.</summary>
    public static void RemoveWithIndent(XElement el)
    {
        IndentOf(el)?.Remove();
        el.Remove();
    }

    /// <summary>
    /// Set the text of a nested element, creating what is missing along the
    /// way. <c>SetSub(def, "12", "Position", "X")</c> writes
    /// <c>&lt;Position&gt;&lt;X&gt;12&lt;/X&gt;&lt;/Position&gt;</c>.
    /// </summary>
    public static void SetSub(XElement node, string value, params string[] path)
    {
        if (path.Length == 0) throw new ArgumentException("Path is empty.", nameof(path));

        var n = node;
        for (int i = 0; i < path.Length - 1; i++) n = Ensure(n, path[i]);
        Ensure(n, path[^1]).Value = value;
    }

    /// <summary>
    /// Numeric overload. Formats with the invariant culture on purpose: on a
    /// German system <c>5.5.ToString()</c> yields "5,5", which
    /// <see cref="RenderMath.Num"/> then reads back as 5 — a value silently
    /// altered by the machine's locale.
    /// </summary>
    public static void SetSub(XElement node, double value, params string[] path) =>
        SetSub(node, value.ToString("R", CultureInfo.InvariantCulture), path);

    /// <summary>
    /// Remove a direct child element (the first one matching, as with
    /// <see cref="Xml.Sub"/>). Returns whether anything was there.
    /// </summary>
    public static bool RemoveSub(XElement node, string tag)
    {
        var found = Xml.Sub(node, tag);
        if (found is null) return false;
        found.Remove();
        return true;
    }

    /// <summary>
    /// Set a value, or remove the element when the value is empty. Used for
    /// the fields where "nothing" and "empty" mean the same thing to the game
    /// but an empty element is noise in the file — the template name, the
    /// adapter, the event.
    /// </summary>
    public static void SetOrRemove(XElement node, string? value, string tag)
    {
        if (string.IsNullOrEmpty(value)) RemoveSub(node, tag);
        else SetSub(node, value, tag);
    }

    // -----------------------------------------------------------------
    // Which tag a value belongs in
    // -----------------------------------------------------------------
    //
    // Several fields exist under more than one name. The original picks the
    // write target with a chain of `tx(def,'X')!=='' ? 'X' : …` — but `tx`
    // there is case-insensitive too, so its "AdapterName vs Adaptername"
    // branches can never come apart. What it was reaching for is what these
    // do: write into the tag the file already uses, and only fall back to a
    // default when none of them is there.
    //
    // A deliberate deviation on that default. The original defaults adapters
    // to <Adapter> and events to <ActionCode>, while its *reading* side looks
    // at <Adapter> first and at <ActionCode> only for events. Writing to a tag
    // the reader does not consult first means the edit silently does nothing.
    // The defaults here are therefore the names that actually occur in real
    // packages: <AdapterName> (1653 uses against 644 for <Adapter> in the
    // reference package) and <OnClickEvent> (1041 uses; <ActionCode> and
    // <Command> do not appear at all).

    /// <summary>Tags that may carry an adapter, in the order they are read
    /// (see <see cref="SampleData.AdapterOf"/>).</summary>
    private static readonly string[] AdapterTags =
        { "Adapter", "AdapterName", "TextAdapterName", "LabelAdapterName" };

    /// <summary>Tags that may carry a click event, in the order they are read.</summary>
    private static readonly string[] EventTags =
        { "ActionCode", "Command", "OnClickEvent" };

    /// <summary>Tags that may carry display text, in the order they are read.</summary>
    private static readonly string[] TextTags = { "Data", "Label", "Text" };

    /// <summary>
    /// Which of <paramref name="tags"/> the element already has, else
    /// <paramref name="fallback"/>.
    /// </summary>
    private static string KeyOf(XElement? def, string[] tags, string fallback)
    {
        foreach (string tag in tags)
            if (Xml.Sub(def, tag) is not null) return tag;
        return fallback;
    }

    /// <summary>Where the display text of this element goes.</summary>
    public static string TextKey(XElement? def) => KeyOf(def, TextTags, "Data");

    /// <summary>Where the adapter name of this element goes.</summary>
    public static string AdapterKey(XElement? def) => KeyOf(def, AdapterTags, "AdapterName");

    /// <summary>Where the click event of this element goes.</summary>
    public static string EventKey(XElement? def) => KeyOf(def, EventTags, "OnClickEvent");

    /// <summary>
    /// The click event currently set, read in the same order the original
    /// displays it: <c>ActionCode</c>, <c>Command</c>, <c>OnClickEvent</c>.
    /// </summary>
    public static string EventOf(XElement? def)
    {
        foreach (string tag in EventTags)
        {
            string v = Xml.Tx(def, tag);
            if (v.Length > 0) return v;
        }
        return "";
    }

    /// <summary>
    /// Where the id of a window goes: the tag it was read from.
    ///
    /// <para><b>Deviation from the original.</b> Its inspector writes the id
    /// into &lt;WindowId&gt; unconditionally (line 2571) — while its own
    /// loader takes the id from <see cref="Xml.NameOf"/> and falls back to
    /// &lt;WindowId&gt; only when there is no name (line 1094). For every
    /// window that has a &lt;Name&gt;, and that is nearly all of them, the
    /// rename therefore does not survive a reload: the file still carries the
    /// old name, and &lt;WindowId&gt; is not even unique (SKILL §4).</para>
    ///
    /// <para>So the id is written back into the tag it came from.</para>
    /// </summary>
    public static string WindowIdKey(XElement? win)
    {
        if (Xml.Sub(win, "Name") is not null) return "Name";
        if (Xml.Sub(win, "n") is not null) return "n";
        if (Xml.Sub(win, "WindowId") is not null) return "WindowId";
        return "Name";
    }
}
