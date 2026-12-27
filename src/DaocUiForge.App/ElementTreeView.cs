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
    /// <param name="Index">Place in drawing order, counted from 1 as in the original. 0 for a comment.</param>
    /// <param name="Node">The XML node — what the property editor works on.</param>
    /// <param name="Type">Element type without the "Def" suffix.</param>
    /// <param name="Label">Text, adapter or template — whatever identifies it.</param>
    /// <param name="Tab">Name of the tab it belongs to, empty when it belongs to none.</param>
    /// <param name="Hidden">Carries &lt;Visible&gt;false&lt;/Visible&gt;.</param>
    /// <param name="Drawn">Was on screen in the last pass.</param>
    public sealed record Entry(
        int Index, XNode Node, string Type, string Label, string Tab, bool Hidden, bool Drawn)
    {
        /// <summary>The element, or null when this row is a comment.</summary>
        public XElement? Def => Node as XElement;

        /// <summary>The comment, or null when this row is an element.</summary>
        public XComment? Comment => Node as XComment;
    }

    private static readonly IBrush Dim = Brush.Parse("#8a8070");
    private static readonly IBrush Faint = Brush.Parse("#6d6355");
    private static readonly IBrush Accent = Brush.Parse("#c8a04a");
    private static readonly IBrush CommentBrush = Brush.Parse("#7f9a7f");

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

    private static Control Row(Entry e)
    {
        if (e.Comment is XComment comment) return CommentRow(comment);

        var panel = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };

        panel.Children.Add(new TextBlock
        {
            Text = e.Index.ToString(),
            Foreground = Faint,
            FontSize = 10.5,
            Width = 26,
            TextAlignment = TextAlignment.Right,
            VerticalAlignment = VerticalAlignment.Center,
        });

        panel.Children.Add(new TextBlock
        {
            Text = e.Type,
            Foreground = Accent,
            FontSize = 11,
            VerticalAlignment = VerticalAlignment.Center,
        });

        if (e.Label.Length > 0)
        {
            panel.Children.Add(new TextBlock
            {
                Text = e.Label,
                Foreground = Dim,
                FontSize = 11,
                MaxWidth = 130,
                TextTrimming = TextTrimming.CharacterEllipsis,
                VerticalAlignment = VerticalAlignment.Center,
            });
        }

        void Tag(string text, IBrush brush) => panel.Children.Add(new Border
        {
            Background = Brush.Parse("#2b2620"),
            Padding = new Thickness(4, 1),
            CornerRadius = new CornerRadius(2),
            VerticalAlignment = VerticalAlignment.Center,
            Child = new TextBlock { Text = text, Foreground = brush, FontSize = 10 },
        });

        if (e.Tab.Length > 0) Tag(e.Tab, Faint);
        if (e.Hidden) Tag("off", Brush.Parse("#e08a6a"));
        // Not hidden and still not drawn: another tab, or nothing came out of it.
        else if (!e.Drawn) Tag(T("not drawn"), Faint);

        return panel;
    }

    /// <summary>No number: a comment takes no place in the drawing order.</summary>
    private static Control CommentRow(XComment comment) => new TextBlock
    {
        // No closing "-->": the interface font renders that as an arrow.
        Text = "<!-- " + ElementEditor.CommentText(comment),
        Foreground = CommentBrush,
        FontSize = 11,
        FontStyle = FontStyle.Italic,
        TextTrimming = TextTrimming.CharacterEllipsis,
        VerticalAlignment = VerticalAlignment.Center,
        Margin = new Thickness(4, 0, 0, 0),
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
        int i = 1;

        foreach (var node in ElementEditor.NodesOf(win.Node))
        {
            if (node is not XElement def)
            {
                entries.Add(new Entry(0, node, "", "", "", false, false));
                continue;
            }

            string label = Xml.TxDisplay(def, "Data");
            if (label.Length == 0) label = Xml.TxDisplay(def, "Label");
            if (label.Length == 0) label = SampleData.AdapterOf(def);
            if (label.Length == 0) label = Xml.Tx(def, "TemplateName");

            entries.Add(new Entry(
                Index: i++,
                Node: def,
                Type: def.Name.LocalName.EndsWith("Def", StringComparison.Ordinal)
                    ? def.Name.LocalName[..^3]
                    : def.Name.LocalName,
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
