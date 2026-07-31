using System.Xml.Linq;
using DaocUiWerkstatt.Core.Model;

namespace DaocUiWerkstatt.Core.Editing;

/// <summary>What kind of value a control property holds, and therefore which
/// field the editor puts in front of it.</summary>
public enum FieldKind
{
    /// <summary>Plain text, one line.</summary>
    String,

    /// <summary>Display text — keeps its leading spaces (see <see cref="Xml.TxDisplay"/>).</summary>
    Text,

    /// <summary>A whole number.</summary>
    Int,

    /// <summary>A yes/no written as <c>true</c>/<c>false</c>.</summary>
    Bool,

    /// <summary>&lt;R&gt;&lt;G&gt;&lt;B&gt;&lt;A&gt; under one tag.</summary>
    Color,

    /// <summary>&lt;X&gt;&lt;Y&gt; under one tag.</summary>
    Point,

    /// <summary>A template name — picked from the package.</summary>
    Template,

    /// <summary>An adapter name — picked from the reference data.</summary>
    Adapter,

    /// <summary>An event name — picked from the reference data.</summary>
    Event,

    /// <summary>A font name — picked from the package.</summary>
    Font,

    /// <summary>A texture name — picked from the package.</summary>
    Texture,

    /// <summary>The seven alignment flags, as one block of checkboxes.</summary>
    Alignment,
}

/// <summary>One property of a control type.</summary>
/// <param name="Tag">The XML tag it lives under.</param>
/// <param name="Label">What the editor writes beside the field.</param>
/// <param name="Kind">Which field to build.</param>
public readonly record struct ControlField(string Tag, string Label, FieldKind Kind);

/// <summary>
/// Which properties each control type has, and of what kind — the table DAoCEd
/// keeps in its <c>daoc.editor.model.nodes.*defNode</c> classes, where every
/// node's <c>loadChildren</c> names its tags and <c>getEditors</c> names the
/// field to edit each one with.
///
/// <para><b>Why this exists.</b> Up to here an element was edited through the
/// handful of tags every type shares — position, size, template, adapter, event,
/// text — plus the raw-XML box for the rest. That covers a label; it does not
/// cover a list box, whose sorting, column count and header event have nowhere
/// to go, and it is the one thing DAoCEd does that the HTML original never
/// ported. The tags below are read straight out of the original tool, so a type
/// gains exactly the fields it has there and no invented ones.</para>
///
/// <para><b>Order is DAoCEd's order</b>, not alphabetical: it is the order the
/// fields appear in its Edit dialog, and it groups what belongs together
/// (template before size before the events).</para>
///
/// <para><b>The table is not a validator.</b> A file may carry tags this does
/// not list — the format is looser than any tool's idea of it, and the raw-XML
/// box stays the way out. Nothing here removes a tag it does not know.</para>
/// </summary>
public static class ControlSchema
{
    private static ControlField F(string tag, string label, FieldKind kind) => new(tag, label, kind);

    private static ControlField Str(string tag, string label) => F(tag, label, FieldKind.String);

    private static ControlField Txt(string tag, string label) => F(tag, label, FieldKind.Text);

    private static ControlField Int(string tag, string label) => F(tag, label, FieldKind.Int);

    private static ControlField Yes(string tag, string label) => F(tag, label, FieldKind.Bool);

    private static ControlField Tpl(string tag, string label) => F(tag, label, FieldKind.Template);

    private static ControlField Ada(string tag, string label) => F(tag, label, FieldKind.Adapter);

    private static ControlField Evt(string tag, string label) => F(tag, label, FieldKind.Event);

    private static ControlField Pt(string tag, string label) => F(tag, label, FieldKind.Point);

    private static ControlField Align(string tag, string label) => F(tag, label, FieldKind.Alignment);

    /// <summary>
    /// The properties every control has, whatever its type — DAoCEd's
    /// <c>ControlNode</c>. &lt;Position&gt; and &lt;Alignment&gt; are here for
    /// completeness; the editor gives both a place of their own, because they
    /// decide where the element lands and that is worth more room than a row.
    /// </summary>
    public static readonly ControlField[] Common =
    {
        Str("ControlId", "Control id"),
        Pt("Position", "Position"),
        Align("Alignment", "Alignment"),
        Str("ToolTipID", "Tooltip id"),
    };

    /// <summary>
    /// The seven flags inside &lt;Alignment&gt;, in the order of DAoCEd's
    /// <c>AlignEditor</c>. What they do to the geometry is in
    /// <c>ElementRenderer</c> — and note that <c>OffsetRight</c>/
    /// <c>OffsetBottom</c> are anchors rather than mirrored positions (SKILL §4).
    /// </summary>
    public static readonly (string Tag, string Label)[] AlignmentFlags =
    {
        ("TopLeft", "Top left"),
        ("OffsetRight", "Offset right"),
        ("OffsetBottom", "Offset bottom"),
        ("GrowWidth", "Grow width"),
        ("GrowHeight", "Grow height"),
        ("CenterHorizontally", "Centre horizontally"),
        ("CenterVertically", "Centre vertically"),
    };

    /// <summary>
    /// The type-specific properties, keyed by element tag. Every entry is one
    /// <c>*defNode</c> of DAoCEd 1.80.
    /// </summary>
    private static readonly Dictionary<string, ControlField[]> ByType =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["ButtonDef"] = new[]
            {
                Tpl("TemplateName", "Template"),
                Txt("Label", "Label"),
                Evt("OnClickEvent", "On click"),
                Evt("OnShiftClickEvent", "On shift-click"),
                Ada("ColorAdapter", "Colour adapter"),
                Ada("Adapter", "Adapter"),
                Align("LabelAlignment", "Text alignment"),
            },

            ["ChatControlDef"] = new[]
            {
                Tpl("TemplateName", "Template"),
                Int("LinePadding", "Line padding"),
                Str("BufferName", "Buffer name"),
                Pt("TextOffset", "Text offset"),
                Int("Width", "Width"),
                Int("Height", "Height"),
            },

            ["CheckBoxDef"] = new[]
            {
                Tpl("TemplateName", "Template"),
                Ada("AdapterName", "Adapter"),
                Ada("TextAdapterName", "Text adapter"),
                Txt("Data", "Text"),
                Int("LabelWidth", "Label width"),
                Evt("OnClickEvent", "On click"),
            },

            ["ClickableEditBoxDef"] = new[]
            {
                Tpl("TemplateName", "Template"),
                Int("Width", "Width"),
                Int("Height", "Height"),
                Int("MaxCharacters", "Max characters"),
            },

            ["ComboBoxDef"] = new[]
            {
                Tpl("TemplateName", "Template"),
                Evt("OnChangeEvent", "On change"),
                Ada("AdapterName", "Adapter"),
            },

            ["CompassControlDef"] = new[]
            {
                Tpl("TemplateName", "Template"),
                Ada("AdapterName", "Adapter"),
                Int("Width", "Width"),
                Int("Height", "Height"),
            },

            ["DockableIconDef"] = new[]
            {
                Tpl("IconTemplateName", "Icon template"),
                Tpl("TemplateName", "Template"),
            },

            ["DynamicImageDef"] = new[]
            {
                F("TextureName", "Texture", FieldKind.Texture),
                Pt("Dimensions", "Size"),
                Pt("TextureCoords", "Texture coords"),
            },

            ["EditBoxDef"] = new[]
            {
                Tpl("TemplateName", "Template"),
                Ada("AdapterName", "Adapter"),
                Int("Width", "Width"),
                Int("Height", "Height"),
                Int("MaxCharacters", "Max characters"),
            },

            ["FullResizeImageDef"] = new[]
            {
                Tpl("TemplateName", "Template"),
                Int("Width", "Width"),
                Int("Height", "Height"),
            },

            ["HorizontalResizeButtonDef"] = new[]
            {
                Tpl("TemplateName", "Template"),
                Int("Width", "Width"),
                Evt("OnClickEvent", "On click"),
                Txt("Label", "Label"),
                Int("LabelIndent", "Label indent"),
                Align("LabelAlignment", "Text alignment"),
            },

            ["HorizontalResizeImageButtonDef"] = new[]
            {
                Tpl("ImageAreaTemplateName", "Image template"),
                Tpl("HRButtonTemplateName", "Button template"),
                Int("Width", "Width"),
                Pt("ImageOffset", "Image offset"),
                Txt("Label", "Label"),
                Int("LabelIndent", "Label indent"),
                Evt("OnClickEvent", "On click"),
                Align("LabelAlignment", "Text alignment"),
            },

            ["HorizontalResizeImageDef"] = new[]
            {
                Tpl("TemplateName", "Template"),
                Int("Width", "Width"),
            },

            ["HorizontalSliderDef"] = new[]
            {
                Tpl("TemplateName", "Template"),
                Int("Width", "Width"),
                Int("NumTicks", "Ticks"),
                Evt("OnClickEvent", "On click"),
                Ada("AdapterName", "Adapter"),
            },

            ["IconDef"] = new[]
            {
                Int("IconId", "Icon id"),
                Txt("Data", "Text"),
                Tpl("TemplateName", "Template"),
                Ada("AdapterName", "Adapter"),
                Int("Width", "Width"),
                Int("Height", "Height"),
                Evt("OnClickEvent", "On click"),
                Ada("StateAdapterName", "State adapter"),
                Ada("LabelAdapterName", "Label adapter"),
                Yes("HideLabel", "Hide label"),
            },

            ["IconSetDef"] = new[]
            {
                Int("Rows", "Rows"),
                Int("Columns", "Columns"),
                Ada("BaseAdapterName", "Base adapter"),
                Tpl("TemplateName", "Template"),
            },

            ["ImageAreaDef"] = new[]
            {
                Tpl("TemplateName", "Template"),
            },

            ["InvisibleButtonDef"] = new[]
            {
                Txt("Label", "Label"),
                Evt("OnClickEvent", "On click"),
                Int("Width", "Width"),
                Int("Height", "Height"),
            },

            ["LabelDef"] = new[]
            {
                F("Color", "Colour", FieldKind.Color),
                F("FontName", "Font", FieldKind.Font),
                Int("Width", "Width"),
                Int("Height", "Height"),
                Int("MaxCharacters", "Max characters"),
                Txt("Data", "Text"),
                Ada("Adapter", "Adapter"),
                Ada("ColorAdapter", "Colour adapter"),
                Yes("TextCentered", "Text centred"),
                Yes("EndAligned", "End aligned"),
            },

            ["ListBoxDef"] = new[]
            {
                Tpl("TemplateName", "Template"),
                Ada("AdapterName", "Adapter"),
                Yes("Sorting", "Sorting"),
                Int("Columns", "Columns"),
                Int("Width", "Width"),
                Int("Height", "Height"),
                Yes("ShowDefaultToolTips", "Default tooltips"),
                Yes("ShowIndicator", "Show indicator"),
                Tpl("IconTemplate", "Icon template"),
                Evt("OnClickEvent", "On click"),
                Evt("OnHeaderClickEvent", "On header click"),
            },

            ["ScalarLabelDef"] = new[]
            {
                F("FontName", "Font", FieldKind.Font),
                Ada("Adapter", "Adapter"),
                Ada("ColorAdapter", "Colour adapter"),
                Int("Width", "Width"),
                Int("Height", "Height"),
                Int("MaxCharacters", "Max characters"),
                F("Color", "Colour", FieldKind.Color),
                Txt("Data", "Text"),
                Yes("TextCentered", "Text centred"),
                Yes("DontDrawWhenZero", "Hide when zero"),
                Yes("DontDrawWhenNegOne", "Hide when −1"),
                Yes("EndAligned", "End aligned"),
            },

            ["StaticFileImageDef"] = new[]
            {
                Str("CanvasName", "Canvas name"),
            },

            ["StatusBarDef"] = new[]
            {
                Tpl("TemplateName", "Template"),
                Ada("AdapterName", "Adapter"),
                Int("Width", "Width"),
            },

            ["StatusIconDef"] = new[]
            {
                Tpl("TemplateName", "Template"),
                Ada("AdapterName", "Adapter"),
            },

            ["TabsDef"] = new[]
            {
                Tpl("TemplateName", "Template"),
                Evt("OnClickEvent", "On click"),
                Int("Width", "Width"),
                Int("Height", "Height"),
            },

            ["TextAreaDef"] = new[]
            {
                Tpl("TemplateName", "Template"),
                Ada("AdapterName", "Adapter"),
                Yes("HasHotSpots", "Has hot spots"),
                Int("MaxCharacters", "Max characters"),
                Int("Width", "Width"),
                Int("Height", "Height"),
                Str("HotspotDelineator", "Hotspot delineator"),
            },

            ["TreeControlDef"] = new[]
            {
                Tpl("TemplateName", "Template"),
                Ada("AdapterName", "Adapter"),
                Int("Width", "Width"),
                Int("Height", "Height"),
                Int("Column1Width", "Column 1 width"),
                Int("Column2Width", "Column 2 width"),
                Int("Column1Offset", "Column 1 offset"),
                Int("Column2Offset", "Column 2 offset"),
            },

            ["VerticalResizeImageDef"] = new[]
            {
                Tpl("TemplateName", "Template"),
                Int("Height", "Height"),
            },

            ["VerticalSliderDef"] = new[]
            {
                Tpl("TemplateName", "Template"),
                Int("Height", "Height"),
                Int("NumTicks", "Ticks"),
                Evt("OnClickEvent", "On click"),
                Ada("AdapterName", "Adapter"),
            },

            ["VerticalStatusbarDef"] = new[]
            {
                Tpl("TemplateName", "Template"),
                Ada("AdapterName", "Adapter"),
                Int("Height", "Height"),
                Yes("DontDrawWhenZero", "Hide when zero"),
            },
        };

    /// <summary>
    /// Human-readable names for the types, from DAoCEd's <c>ControlTypes</c>
    /// table — what its "Add control" dialog lists.
    /// </summary>
    private static readonly Dictionary<string, string> Names =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["ButtonDef"] = "Button",
            ["ChatControlDef"] = "Chat area",
            ["CheckBoxDef"] = "Checkbox",
            ["ClickableEditBoxDef"] = "Clickable edit box",
            ["ComboBoxDef"] = "Combobox",
            ["CompassControlDef"] = "Compass",
            ["DockableIconDef"] = "Dockable icon",
            ["DynamicImageDef"] = "Dynamic image",
            ["EditBoxDef"] = "Editbox",
            ["FullResizeImageDef"] = "Full resize image",
            ["HorizontalResizeButtonDef"] = "Horizontal resize button",
            ["HorizontalResizeImageButtonDef"] = "Horizontal resize image button",
            ["HorizontalResizeImageDef"] = "Horizontal resize image",
            ["HorizontalSliderDef"] = "Horizontal slider",
            ["IconDef"] = "Icon",
            ["IconSetDef"] = "Icon set",
            ["ImageAreaDef"] = "Image",
            ["InvisibleButtonDef"] = "Invisible button",
            ["LabelDef"] = "Label",
            ["ListBoxDef"] = "Listbox",
            ["ScalarLabelDef"] = "Scalar label",
            ["StaticFileImageDef"] = "Static file image",
            ["StatusBarDef"] = "Statusbar",
            ["StatusIconDef"] = "Status icon",
            ["TabsDef"] = "Tabs",
            ["TextAreaDef"] = "Textarea",
            ["TreeControlDef"] = "Tree",
            ["VerticalResizeImageDef"] = "Vertical resize image",
            ["VerticalSliderDef"] = "Vertical slider",
            ["VerticalStatusbarDef"] = "Vertical statusbar",
        };

    /// <summary>Every control type that can be created, in alphabetical order of
    /// their readable names — as DAoCEd's "Add control" dialog lists them.</summary>
    public static IReadOnlyList<(string Tag, string Name)> Types =>
        Names.Select(p => (p.Key, p.Value)).OrderBy(p => p.Value, StringComparer.Ordinal).ToList();

    /// <summary>The readable name of a type, or the tag itself for one we do not know.</summary>
    public static string NameOf(string tag) =>
        Names.TryGetValue(tag, out string? name) ? name : Short(tag);

    /// <summary>"ButtonDef" reads better as "Button".</summary>
    public static string Short(string tag) =>
        tag.EndsWith("Def", StringComparison.OrdinalIgnoreCase) ? tag[..^3] : tag;

    /// <summary>
    /// The properties of this type, or an empty list for a type the table does
    /// not know — a package may hold one, and it still has to be editable
    /// through the generic fields and the raw XML.
    /// </summary>
    public static IReadOnlyList<ControlField> Fields(string tag) =>
        ByType.TryGetValue(tag, out var fields) ? fields : Array.Empty<ControlField>();

    /// <summary>The properties of this element, by its tag.</summary>
    public static IReadOnlyList<ControlField> Fields(XElement def) => Fields(def.Name.LocalName);

    /// <summary>Do we know this type at all?</summary>
    public static bool Knows(string tag) => ByType.ContainsKey(tag);

    /// <summary>Do we know this element's type?</summary>
    public static bool Knows(XElement def) => Knows(def.Name.LocalName);

    /// <summary>
    /// Is the flag inside &lt;Alignment&gt; (or another alignment block) set?
    /// Only the literal <c>true</c> counts — the same reading
    /// <c>ElementRenderer.Flag</c> does, so the checkbox and the picture cannot
    /// disagree.
    /// </summary>
    public static bool Flag(XElement? def, string tag, string flag) =>
        Xml.Tx(Xml.Sub(def, tag), flag) == "true";

    /// <summary>
    /// Set or clear a flag inside an alignment block. Clearing removes the tag
    /// rather than writing <c>false</c> — that is how the packages carry it, and
    /// an empty block is removed with the last flag so the file does not fill up
    /// with them.
    /// </summary>
    public static void SetFlag(XElement def, string tag, string flag, bool on)
    {
        if (on)
        {
            XmlEdit.SetSub(def, "true", tag, flag);
            return;
        }

        var block = Xml.Sub(def, tag);
        if (block is null) return;

        XmlEdit.RemoveSub(block, flag);
        if (!block.HasElements) XmlEdit.RemoveWithIndent(block);
    }
}
