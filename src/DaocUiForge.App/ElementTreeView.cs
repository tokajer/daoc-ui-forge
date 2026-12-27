using System.Xml.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.VisualTree;
using DaocUiForge.Core.Editing;
using DaocUiForge.Core.Model;
using DaocUiForge.Core.Render;
using static DaocUiForge.Core.Localization.Strings;

namespace DaocUiForge.App;

/// <summary>
/// The window's elements as a flat list, in drawing order. Ported from
/// <c>drawElTree</c> of the HTML original (line 2615), which follows DAoCEd's
/// UITreeModel.
///
/// <para><b>Why a list and not a tree.</b> The format nests only one level
/// deep: a window holds its element definitions and that is the end of it. The
/// name stays "tree" because that is what DAoCEd and the original call it.</para>
///
/// <para>It reaches elements the preview cannot: those hidden by
/// <c>&lt;Visible&gt;false&lt;/Visible&gt;</c>, those belonging to another tab,
/// and those that ended up with no size and are therefore unclickable.</para>
/// </summary>
public sealed class ElementTreeView : ListBox
{
    /// <summary>One row of the list — an element definition, or a comment between two.</summary>
    /// <param name="Node">The XML node — what the property editor works on.</param>
    /// <param name="Type">Element type as in the XML, empty for a comment.</param>
    /// <param name="Label">Text, adapter or template — whatever identifies it.</param>
    /// <param name="Tab">Name of the tab it belongs to, empty when it belongs to none.</param>
    /// <param name="Hidden">Carries &lt;Visible&gt;false&lt;/Visible&gt;.</param>
    /// <param name="Drawn">Was on screen in the last pass.</param>
    public sealed record Entry(
        XNode Node, string Type, string Label, string Tab, bool Hidden, bool Drawn)
    {
        /// <summary>The element, or null when this row is a comment.</summary>
        public XElement? Def => Node as XElement;

        /// <summary>The comment, or null when this row is an element.</summary>
        public XComment? Comment => Node as XComment;
    }

    private static readonly IBrush Faint = Palette.Faint;
    private static readonly IBrush CommentBrush = Palette.Good;

    /// <summary>Raised when an element row is picked, with its XML node.</summary>
    public event EventHandler<XElement>? ElementPicked;

    /// <summary>Raised for every pick, comments included.</summary>
    public event EventHandler<XNode?>? NodePicked;

    /// <summary>The node of the selected row, element or comment.</summary>
    public XNode? SelectedNode => (SelectedItem as Entry)?.Node;

    private bool _quiet;

    /// <summary>
    /// Avalonia looks the control template up by the exact type. Without this
    /// a class derived from <see cref="ListBox"/> finds no theme at all and
    /// draws nothing — an empty pane, with the items present and invisible.
    /// </summary>
    protected override Type StyleKeyOverride => typeof(ListBox);

    public ElementTreeView()
    {
        ItemTemplate = new FuncDataTemplate<Entry>((e, _) => Row(e), true);
        SelectionChanged += (_, _) =>
        {
            if (_quiet) return;

            var entry = SelectedItem as Entry;
            NodePicked?.Invoke(this, entry?.Node);
            if (entry?.Def is XElement def) ElementPicked?.Invoke(this, def);
        };
    }

    /// <summary>
    /// Move the selection on a right press as well. Avalonia's
    /// <see cref="ListBox"/> selects on the left button only, so the context
    /// menu would act on whatever was picked last rather than on the row the
    /// pointer is over — and delete is on that menu.
    /// </summary>
    protected override void OnPointerPressed(Avalonia.Input.PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);

        if (!e.GetCurrentPoint(this).Properties.IsRightButtonPressed) return;
        if ((e.Source as Visual)?.FindAncestorOfType<ListBoxItem>() is { } row)
            SelectedItem = row.DataContext;
    }

    /// <summary>As DAoCEd shows it: a symbol, what identifies the control, and its type in brackets.</summary>
    private static Control Row(Entry e)
    {
        var panel = new DockPanel();
        void Add(Control c, Dock side)
        {
            DockPanel.SetDock(c, side);
            panel.Children.Add(c);
        }

        Add(new PathIcon
        {
            Width = 14,
            Height = 14,
            Margin = new Thickness(0, 0, 7, 0),
            Foreground = e.Comment is null ? Palette.AccentText : CommentBrush,
            Data = Application.Current?.FindResource("Icon" + IconOf(e.Type)) as Geometry ?? new StreamGeometry(),
        }, Dock.Left);

        void Tag(string text, IBrush brush) => Add(new Border
        {
            Background = Palette.AccentTone,
            Padding = new Thickness(4, 1),
            Margin = new Thickness(4, 0, 0, 0),
            CornerRadius = new CornerRadius(4),
            VerticalAlignment = VerticalAlignment.Center,
            Child = new TextBlock { Text = text, Foreground = brush, FontSize = 10 },
        }, Dock.Right);

        if (e.Tab.Length > 0) Tag(e.Tab, Faint);
        if (e.Hidden) Tag(T("off"), Palette.Danger);
        // Not hidden and still not drawn: another tab, or nothing came out of it.
        else if (e.Def is not null && !e.Drawn) Tag(T("not drawn"), Faint);

        string type = ControlSchema.NameOf(e.Type);
        var text = new TextBlock
        {
            Text = e.Comment is { } comment ? "<!-- " + ElementEditor.CommentText(comment) + " -->"
                : e.Label.Length > 0 ? $"{e.Label} ({type})" : type,
            FontSize = 12,
            // Without the ligatures that make an arrow of "-->".
            FontFeatures = new FontFeatureCollection { FontFeature.Parse("-calt"), FontFeature.Parse("-liga") },
            TextTrimming = TextTrimming.CharacterEllipsis,
            VerticalAlignment = VerticalAlignment.Center,
        };
        if (e.Comment is not null) text.Foreground = CommentBrush;
        panel.Children.Add(text);
        return panel;
    }

    private static string IconOf(string type) => type switch
    {
        "" => "TypeComment",
        "LabelDef" => "TypeLabel",
        "ScalarLabelDef" => "TypeNumber",
        "ButtonDef" or "HorizontalResizeButtonDef" or "HorizontalResizeImageButtonDef" => "TypeButton",
        "InvisibleButtonDef" => "TypeClick",
        "CheckBoxDef" => "TypeCheck",
        "ImageAreaDef" or "DynamicImageDef" or "StaticFileImageDef" => "TypeImage",
        "FullResizeImageDef" or "HorizontalResizeImageDef" or "VerticalResizeImageDef" => "TypeStretch",
        "IconDef" or "IconSetDef" or "StatusIconDef" or "DockableIconDef" => "TypeIcon",
        "HorizontalSliderDef" or "VerticalSliderDef" => "TypeSlider",
        "StatusBarDef" or "VerticalStatusbarDef" => "TypeBar",
        "TabsDef" => "TypeTabs",
        "ListBoxDef" => "TypeList",
        "TreeControlDef" => "TypeTree",
        "TextAreaDef" => "TypeText",
        "EditBoxDef" or "ClickableEditBoxDef" => "TypeEdit",
        "ComboBoxDef" => "TypeCombo",
        "CompassControlDef" => "TypeCompass",
        "ChatControlDef" => "TypeChat",
        _ => "TypeOther",
    };

    /// <summary>
    /// Rebuild the list for a window. <paramref name="rendered"/> supplies
    /// which elements actually made it onto the image; null means none did.
    /// </summary>
    public void Fill(WindowDef? win, RenderedWindow? rendered)
    {
        if (win is null)
        {
            ItemsSource = null;
            return;
        }

        // Which tab an element belongs to, by its ControlId — the same link
        // the renderer uses to decide what to draw.
        var drawn = rendered is null
            ? new HashSet<XElement>()
            : rendered.Elements.Select(el => el.Def).ToHashSet();

        var entries = new List<Entry>();

        foreach (var node in ElementEditor.NodesOf(win.Node))
        {
            if (node is not XElement def)
            {
                entries.Add(new Entry(node, "", "", "", false, false));
                continue;
            }

            string label = Xml.TxDisplay(def, "Data");
            if (label.Length == 0) label = Xml.TxDisplay(def, "Label");
            if (label.Length == 0) label = SampleData.AdapterOf(def);
            if (label.Length == 0) label = Xml.Tx(def, "TemplateName");

            entries.Add(new Entry(
                Node: def,
                Type: def.Name.LocalName,
                Label: label.Trim(),
                Tab: TabOf(def, rendered),
                Hidden: !ElementEditor.IsVisible(def),
                Drawn: drawn.Contains(def)));
        }

        // The list finds its old row again among the new ones and reports that
        // as a pick, which would take the selection away from a fresh copy.
        _quiet = true;
        ItemsSource = entries;
        _quiet = false;
    }

    /// <summary>
    /// Names of the tabs an element sits on, joined by "/". The mapping is not
    /// in the element — it lives in the window's &lt;TabControl&gt; blocks,
    /// keyed by &lt;ControlId&gt;. That is the table the renderer decides
    /// visibility with, and reading the same one is what keeps the tree and the
    /// picture from disagreeing.
    /// </summary>
    private static string TabOf(XElement def, RenderedWindow? rendered)
    {
        if (rendered is null || rendered.Tabs.Count == 0) return "";

        string cid = Xml.Tx(def, "ControlId");
        if (cid.Length == 0) return "";
        if (!rendered.TabMembers.TryGetValue(cid, out var ids)) return "";

        return string.Join("/", rendered.Tabs
            .Where(t => ids.Contains(t.Id, StringComparer.Ordinal))
            .Select(t => t.Name));
    }

    /// <summary>
    /// Select the row belonging to this node, without raising
    /// <see cref="ElementPicked"/> — used when the selection came from the
    /// preview and would otherwise bounce back and forth.
    /// </summary>
    public void SelectNode(XNode? node)
    {
        _quiet = true;
        try
        {
            SelectedItem = node is null || ItemsSource is not IEnumerable<Entry> entries
                ? null
                : entries.FirstOrDefault(e => ReferenceEquals(e.Node, node));
        }
        finally
        {
            _quiet = false;
        }
    }
}
