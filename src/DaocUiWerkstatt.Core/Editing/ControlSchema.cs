using System.Xml.Linq;
using DaocUiWerkstatt.Core.Model;

namespace DaocUiWerkstatt.Core.Editing;

public enum FieldKind
{
    String,

    /// <summary>Display text: keeps leading spaces (see <see cref="Xml.TxDisplay"/>).</summary>
    Text,

    Int,
    Bool,

    /// <summary>R/G/B/A under one tag.</summary>
    Color,

    /// <summary>X/Y under one tag.</summary>
    Point,

    Template,
    Adapter,
    Event,
    Font,
    Texture,

    /// <summary>The seven flags of <see cref="ControlSchema.AlignmentFlags"/>.</summary>
    Alignment,
}

public readonly record struct ControlField(string Tag, string Label, FieldKind Kind);

/// <summary>
/// Which properties each control type has, taken from DAoCEd 1.80's
/// daoc.editor.model.nodes.*defNode classes: loadChildren names the tags,
/// getEditors names the field kind. Order is DAoCEd's, not alphabetical.
///
/// <para>Not a validator: a file may carry tags this does not list, and nothing
/// here removes one.</para>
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

    private static ControlField Aln(string tag, string label) => F(tag, label, FieldKind.Alignment);

    /// <summary>DAoCEd's ControlNode: what every control type carries.</summary>
    public static readonly ControlField[] Common =
    {
        Str("ControlId", "Control id"),
        Pt("Position", "Position"),
        Aln("Alignment", "Alignment"),
        Str("ToolTipID", "Tooltip id"),
    };

    /// <summary>The flags inside an alignment block, in DAoCEd's AlignEditor order.</summary>
    public static readonly (string Tag, string Label)[] AlignmentFlags =
    {
        ("TopLeft", "Top left"),
        ("OffsetRight", "Offset right"),
        ("OffsetBottom", "Offset bottom"),
        ("GrowWidth", "Grow width"),
        ("GrowHeight", "Grow height"),
        ("CenterHorizontally", "Center horizontally"),
        ("CenterVertically", "Center vertically"),
    };

    private static readonly Dictionary<string, ControlField[]> ByType =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["ButtonDef"] = new[]
            {
                Tpl("TemplateName", "Template"),
                Txt("Label", "Label"),
                Evt("OnClickEvent", "On click"),
                Evt("OnShiftClickEvent", "On shift-click"),
                Ada("ColorAdapter", "Color adapter"),
                Ada("Adapter", "Adapter"),
                Aln("LabelAlignment", "Text alignment"),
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
                Aln("LabelAlignment", "Text alignment"),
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
                Aln("LabelAlignment", "Text alignment"),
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
                F("Color", "Color", FieldKind.Color),
                F("FontName", "Font", FieldKind.Font),
                Int("Width", "Width"),
                Int("Height", "Height"),
                Int("MaxCharacters", "Max characters"),
                Txt("Data", "Text"),
                Ada("Adapter", "Adapter"),
                Ada("ColorAdapter", "Color adapter"),
                Yes("TextCentered", "Text centered"),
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
                Ada("ColorAdapter", "Color adapter"),
                Int("Width", "Width"),
                Int("Height", "Height"),
                Int("MaxCharacters", "Max characters"),
                F("Color", "Color", FieldKind.Color),
                Txt("Data", "Text"),
                Yes("TextCentered", "Text centered"),
                Yes("DontDrawWhenZero", "Hide when zero"),
                Yes("DontDrawWhenNegOne", "Hide when -1"),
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

    /// <summary>Readable names, from DAoCEd's ControlTypes table.</summary>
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

    public static IReadOnlyList<(string Tag, string Name)> Types =>
        Names.Select(p => (p.Key, p.Value)).OrderBy(p => p.Value, StringComparer.Ordinal).ToList();

    public static string NameOf(string tag) =>
        Names.TryGetValue(tag, out string? name) ? name : Short(tag);

    public static string Short(string tag) =>
        tag.EndsWith("Def", StringComparison.OrdinalIgnoreCase) ? tag[..^3] : tag;

    /// <summary>Empty for a type the table does not know; it stays editable through the raw XML.</summary>
    public static IReadOnlyList<ControlField> Fields(string tag) =>
        ByType.TryGetValue(tag, out var fields) ? fields : Array.Empty<ControlField>();

    public static IReadOnlyList<ControlField> Fields(XElement def) => Fields(def.Name.LocalName);

    public static bool Knows(string tag) => ByType.ContainsKey(tag);

    public static bool Knows(XElement def) => Knows(def.Name.LocalName);

    /// <summary>Only the literal "true" counts, as in ElementRenderer.Flag.</summary>
    public static bool Flag(XElement? def, string tag, string flag) =>
        Xml.Tx(Xml.Sub(def, tag), flag) == "true";

    /// <summary>
    /// Clearing removes the flag instead of writing false, and drops the block
    /// with the last one: that is how the packages carry it.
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
