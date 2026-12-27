using System.Globalization;
using System.Xml;
using System.Xml.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using DaocUiForge.Core.Editing;
using DaocUiForge.Core.Model;
using DaocUiForge.Core.Render;
using SkiaSharp;
using static DaocUiForge.App.FieldControls;
using static DaocUiForge.Core.Localization.Strings;

namespace DaocUiForge.App;

/// <summary>What the editor changed, and what the host has to do about it.</summary>
public sealed class EditEventArgs : EventArgs
{
    /// <summary>
    /// The element to select again once the window has been drawn. The drawing
    /// pass builds fresh <see cref="RenderedElement"/> objects around the same
    /// XML nodes, so the host finds it back by its <see cref="XElement"/>.
    /// </summary>
    public XElement? Select { get; init; }

    /// <summary>Elements were added, removed or reordered — the tree and the
    /// editor itself have to be rebuilt.</summary>
    public bool Structure { get; init; }

    /// <summary>The window list has to be rebuilt (a name or a dirty mark changed).</summary>
    public bool WindowList { get; init; }

    /// <summary>The current window is gone; pick another one.</summary>
    public bool WindowDeleted { get; init; }
}

/// <summary>
/// The property editor: the fields of the selected element, plus the window's
/// own. Ported from <c>renderInspector</c> and <c>buildWindowGroup</c> of the
/// HTML original (lines 2315–2607), which in turn follow DAoCEd.
///
/// <para><b>Built in code, not in XAML.</b> Which fields an element has depends
/// on its type, and the original builds its DOM the same way. A XAML template
/// would only push the same branching into a set of data templates.</para>
///
/// <para><b>The panel is not rebuilt while typing.</b> A value change writes to
/// the XML and asks for a redraw; rebuilding the fields as well would take the
/// focus out of the box mid-word. Only the structural actions — delete, paste,
/// reorder, visibility — rebuild, because then the fields really are different
/// ones.</para>
/// </summary>
public sealed class PropertyEditor : UserControl
{
    private RenderContext? _ctx;
    private WindowDef? _win;
    private XElement? _def;

    /// <summary>
    /// The clipboard, as in the original: one entry, app-wide, holding a
    /// detached copy rather than the live node so that cut-then-paste works.
    ///
    /// <para>Public because the context menu on the preview offers the same
    /// three actions (DAoCEd's <c>fillPreviewPopup</c>), and a second clipboard
    /// beside this one would be a trap: copy in one place, paste in the other,
    /// and the wrong element arrives.</para>
    /// </summary>
    public XElement? Clipboard { get; set; }

    /// <summary>Raised whenever something was changed.</summary>
    public event EventHandler<EditEventArgs>? Changed;

    /// <summary>Ask the host for a yes/no. Set by <see cref="MainWindow"/>.</summary>
    public Func<string, Task<bool>>? Confirm { get; set; }

    public PropertyEditor()
    {
        Show(null, null, null);
    }

    // -----------------------------------------------------------------
    // Building
    // -----------------------------------------------------------------

    /// <summary>Rebuild the whole panel for this element.</summary>
    public void Show(RenderContext? ctx, WindowDef? win, XElement? def)
    {
        _ctx = ctx;
        _win = win;
        _def = def;

        var stack = new StackPanel();

        if (def is null)
        {
            stack.Children.Add(new TextBlock
            {
                Text = win is null
                    ? T("Open a package and pick a window on the left.")
                    : T("Click an element in the preview, or pick one from the tree."),
                Foreground = Dim,
                FontSize = 12,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(8),
            });
        }
        else
        {
            stack.Children.Add(TypeTag(def));
            stack.Children.Add(Toolbar(def));
            stack.Children.Add(GeometryGroup(def));
            stack.Children.Add(AlignGroup(def, "Alignment", T("Alignment")));

            if (ControlSchema.Knows(def))
            {
                stack.Children.Add(SchemaGroup(def));

                // Seven checkboxes do not fit on a row, so an alignment field
                // becomes a group of its own.
                foreach (var field in ControlSchema.Fields(def))
                    if (field.Kind == FieldKind.Alignment)
                        stack.Children.Add(AlignGroup(def, field.Tag, field.Label));

                if (TabEditor.IsTabs(def))
                {
                    stack.Children.Add(TabsGroup(def));
                    stack.Children.Add(TabContentsGroup(def));
                }

                stack.Children.Add(IdentityGroup(def));
            }
            else
            {
                // A type the table does not know still has to be editable.
                if (ElementEditor.HasText(def)) stack.Children.Add(TextGroup(def));
                stack.Children.Add(TemplateGroup(def));
            }

            if (ExtraGroup(def) is Control extras) stack.Children.Add(extras);
            stack.Children.Add(XmlGroup(def));
        }

        if (win is not null) stack.Children.Add(WindowGroup(win));

        Content = new ScrollViewer
        {
            HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled,
            Content = stack,
        };
    }

    // -----------------------------------------------------------------
    // Notifying the host
    // -----------------------------------------------------------------

    /// <summary>
    /// A value changed. The window becomes dirty; the host redraws and puts
    /// the selection back.
    /// </summary>
    private void Edited(bool structure = false, XElement? select = null)
    {
        // The window list only needs rebuilding the first time, when the dirty
        // mark appears — not on every keystroke after that.
        bool firstChange = _win is { Dirty: false };
        if (_win is not null) _win.Dirty = true;

        Changed?.Invoke(this, new EditEventArgs
        {
            Select = select ?? _def,
            Structure = structure,
            WindowList = firstChange,
        });
    }

    // -----------------------------------------------------------------
    // Small building blocks
    // -----------------------------------------------------------------

    private static Control TypeTag(XElement def) => new Border
    {
        Background = Palette.AccentTone,
        Padding = new Thickness(8, 4),
        CornerRadius = new CornerRadius(6),
        HorizontalAlignment = HorizontalAlignment.Left,
        Margin = new Thickness(6),
        Child = new TextBlock
        {
            // "ButtonDef" reads better as "Button" — the original strips the
            // suffix in the same place.
            Text = def.Name.LocalName.EndsWith("Def", StringComparison.Ordinal)
                ? def.Name.LocalName[..^3]
                : def.Name.LocalName,
            Foreground = Palette.AccentText,
            FontSize = 12,
        },
    };

    /// <summary>Text field plus a "…" button opening the filterable list.</summary>
    /// <param name="preview">
    /// What the picker shows of the row under the cursor. Names in a real package are
    /// the author's own; picking one out of a thousand blind is guesswork.
    /// </param>
    private Control Combo(string value, Func<List<Choice>> items, string title, Action<string> onInput,
        PickerPreview preview = PickerPreview.None)
    {
        var box = Field(value, onInput);

        var button = new Button
        {
            Content = "…",
            Padding = new Thickness(9, 2),
            Margin = new Thickness(4, 0, 0, 0),
        };
        ToolTip.SetTip(button, T("Choose from a list"));
        button.Click += async (_, _) =>
        {
            if (TopLevel.GetTopLevel(this) is not Window owner) return;
            string? picked = await PickerDialog.PickAsync(owner, title, items(), box.Text, _ctx, preview);
            if (picked is null) return;     // cancelled — not the same as the empty entry
            box.Text = picked;              // fires TextChanged, which writes the XML
        };

        var dock = new DockPanel();
        DockPanel.SetDock(button, Dock.Right);
        dock.Children.Add(button);
        dock.Children.Add(box);
        return dock;
    }

    /// <summary>
    /// A colour of an element: the four values under one tag, shown as one
    /// swatch (see <see cref="FieldControls.ColorRow"/>).
    /// </summary>
    private Control ElementColorRow(XElement def, string tag = "Color") => FieldControls.ColorRow(
        () => RenderMath.ColorOf(def, tag, SKColors.White),
        c =>
        {
            XmlEdit.SetSub(def, c.Red.ToString(CultureInfo.InvariantCulture), tag, "R");
            XmlEdit.SetSub(def, c.Green.ToString(CultureInfo.InvariantCulture), tag, "G");
            XmlEdit.SetSub(def, c.Blue.ToString(CultureInfo.InvariantCulture), tag, "B");
            XmlEdit.SetSub(def, c.Alpha.ToString(CultureInfo.InvariantCulture), tag, "A");
            Edited();
        });

    // -----------------------------------------------------------------
    // The groups
    // -----------------------------------------------------------------

    /// <summary>
    /// The toolbar of DAoCEd: clipboard, drawing order, deleting, visibility.
    /// All of these change the set of elements, so they rebuild the panel.
    /// </summary>
    private Control Toolbar(XElement def)
    {
        var bar = new WrapPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(2, 0, 2, 4) };

        Button Add(string icon, string label, string tip, Action onClick)
        {
            var b = ToolAction(icon, label, $"{label}: {tip}", onClick);
            b.Classes.Add("only");
            b.Padding = new Thickness(4);
            bar.Children.Add(b);
            return b;
        }

        Add("IconCopy", T("Copy"), T("Copy the element to the clipboard"),
            () => Clipboard = ElementEditor.Copy(def));

        Add("IconCut", T("Cut"), T("Cut the element out"), () =>
        {
            Clipboard = ElementEditor.Cut(def);
            Edited(structure: true, select: null);
        });

        Add("IconPaste", T("Paste"), T("Insert the copied element"), () =>
        {
            if (Clipboard is null) return;
            var fresh = ElementEditor.Paste(def, Clipboard);
            Edited(structure: true, select: fresh);
        });

        Add("IconDuplicate", T("Duplicate"), T("Make a copy right beside it"), () =>
        {
            var copy = ElementEditor.Duplicate(def);
            Edited(structure: true, select: copy);
        });

        Add("IconForward", T("Forward"), T("One place later, so it is drawn on top"),
            () => { if (ElementEditor.MoveForward(def)) Edited(structure: true); });

        Add("IconBackward", T("Back"), T("One place earlier, so it is drawn underneath"),
            () => { if (ElementEditor.MoveBackward(def)) Edited(structure: true); });

        Add("IconToFront", T("To the front"), T("Drawn last of all"),
            () => { if (ElementEditor.MoveToFront(def)) Edited(structure: true); });

        Add("IconToBack", T("To the back"), T("Drawn first of all"),
            () => { if (ElementEditor.MoveToBack(def)) Edited(structure: true); });

        Add("IconOrigin", T("Position 0"), T("Back to 0,0"),
            () => { ElementEditor.ResetPosition(def); Edited(structure: true); });

        bool visible = ElementEditor.IsVisible(def);
        Add(visible ? "IconEyeOff" : "IconEye", visible ? T("Hide") : T("Show"), T("Toggle <Visible>"),
            () => { ElementEditor.ToggleVisible(def); Edited(structure: true); });

        Add("IconDelete", T("Delete"), T("Remove the element"), async () =>
        {
            if (Confirm is not null && !await Confirm(T("Delete this element?"))) return;
            ElementEditor.Delete(def);
            Edited(structure: true, select: null);
        });

        return bar;
    }

    /// <summary>Folded until its title is clicked, and then as it was left.</summary>
    private static Control Group(string title, Grid rows, string? id = null) =>
        FieldControls.Group(title, rows, id, open: false);

    private Control GeometryGroup(XElement def)
    {
        var g = NewRows();
        var pos = Xml.Sub(def, "Position");

        Row(g, T("X"), NumField(Xml.Tx(pos, "X"),
            v => { XmlEdit.SetSub(def, v, "Position", "X"); Edited(); }));
        Row(g, T("Y"), NumField(Xml.Tx(pos, "Y"),
            v => { XmlEdit.SetSub(def, v, "Position", "Y"); Edited(); }));
        Row(g, T("Width"), NumField(Xml.Tx(def, "Width"),
            v => { XmlEdit.SetSub(def, v, "Width"); Edited(); }));
        Row(g, T("Height"), NumField(Xml.Tx(def, "Height"),
            v => { XmlEdit.SetSub(def, v, "Height"); Edited(); }));

        // Nudging by a pixel. Because these change the value the fields show,
        // they rebuild the panel — otherwise X and Y would go stale.
        var nudge = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 3 };
        foreach (var (label, dx, dy) in new[]
                 {
                     ("◄", -1d, 0d), ("►", 1d, 0d), ("▲", 0d, -1d), ("▼", 0d, 1d),
                 })
        {
            nudge.Children.Add(Action(label, T("Move by one pixel"), () =>
            {
                ElementEditor.Nudge(def, dx, dy);
                Edited(structure: true);
            }));
        }
        Row(g, T("Nudge"), nudge);

        return Group(T("Position & size"), g);
    }

    /// <summary>
    /// The type's own properties, in DAoCEd's order (<see cref="ControlSchema"/>).
    /// Width and height are left out: the geometry group above carries them.
    /// </summary>
    private Control SchemaGroup(XElement def)
    {
        var g = NewRows();

        foreach (var field in ControlSchema.Fields(def))
        {
            if (field.Kind == FieldKind.Alignment) continue;   // a group of its own
            if (field.Tag is "Width" or "Height") continue;    // in "Position & size"

            SchemaField(g, def, field);
        }

        return Group(T("{0} properties", ControlSchema.NameOf(def.Name.LocalName)), g, "properties");
    }

    private static string FirstLine(string text) =>
        text.IndexOf('\n') is >= 0 and var cut ? text[..cut] + " …" : text;

    private void SchemaField(Grid g, XElement def, ControlField field)
    {
        string tag = field.Tag;

        // SetSub, not SetOrRemove: the tag belongs to the type and the packages
        // carry it even when empty.
        void Write(string v)
        {
            XmlEdit.SetSub(def, v, tag);
            Edited();
        }

        switch (field.Kind)
        {
            case FieldKind.Text:
            {
                // Display text keeps its leading spaces (Xml.TxDisplay).
                var box = Field(Xml.TxDisplay(def, tag), Write);
                box.AcceptsReturn = true;
                box.TextWrapping = TextWrapping.Wrap;
                box.MinHeight = 44;
                Row(g, field.Label, box);
                break;
            }

            case FieldKind.Int:
                Row(g, field.Label, NumField(Xml.Tx(def, tag),
                    v => { XmlEdit.SetSub(def, v, tag); Edited(); }));
                break;

            case FieldKind.Bool:
            {
                var check = new CheckBox { IsChecked = Xml.Tx(def, tag) == "true" };
                check.IsCheckedChanged += (_, _) =>
                    Write(check.IsChecked == true ? "true" : "false");
                Row(g, field.Label, check);
                break;
            }

            case FieldKind.Color:
                Row(g, field.Label, ElementColorRow(def, tag));
                break;

            case FieldKind.Point:
                Row(g, field.Label + T(" X"), NumField(Xml.Tx(Xml.Sub(def, tag), "X"),
                    v => { XmlEdit.SetSub(def, v, tag, "X"); Edited(); }));
                Row(g, field.Label + T(" Y"), NumField(Xml.Tx(Xml.Sub(def, tag), "Y"),
                    v => { XmlEdit.SetSub(def, v, tag, "Y"); Edited(); }));
                break;

            case FieldKind.Template:
            {
                string value = Xml.Tx(def, tag);
                Row(g, field.Label, Combo(value,
                    () => ChoiceList.Templates(_ctx!.Package,
                        ChoiceList.TemplateTypesFor(def.Name.LocalName, tag)),
                    T("Choose a template"), Write, PickerPreview.Template));

                if (value.Length > 0 && value != "none"
                    && _ctx is not null && !_ctx.Package.ByNameLc.ContainsKey(value))
                {
                    Note(g, T("The template \"{0}\" is not defined in this package.", value), Warn);
                }
                break;
            }

            case FieldKind.Adapter:
            {
                string value = Xml.Tx(def, tag);
                Row(g, field.Label, Combo(value,
                    () => ChoiceList.Adapters(_ctx!.Reference), T("Choose an adapter"), Write));

                if (value.Length > 0 && _ctx is not null)
                {
                    string? sample = SampleData.For(
                        value, (int)RenderMath.Num(Xml.Tx(def, "MaxCharacters")), _ctx.Reference);
                    if (sample is not null) Note(g, T("Sample value: \"{0}\"", FirstLine(sample)), Faint);
                }
                break;
            }

            case FieldKind.Event:
            {
                string value = Xml.Tx(def, tag);
                Row(g, field.Label, Combo(value,
                    () => ChoiceList.Events(_ctx!.Reference), T("Choose an event"), Write,
                    PickerPreview.Event));

                if (value.Length > 0 && _ctx is not null
                    && _ctx.Reference.Events.TryGetValue(value, out string? description) && description.Length > 0)
                {
                    Note(g, T(ChoiceList.Plain(description)), Good);
                }
                break;
            }

            case FieldKind.Font:
                Row(g, field.Label, Combo(Xml.Tx(def, tag),
                    () => ChoiceList.Fonts(_ctx!.Package), T("Choose a font"), Write));
                break;

            case FieldKind.Texture:
            {
                string value = Xml.Tx(def, tag);
                Row(g, field.Label, Combo(value,
                    () => ChoiceList.Textures(_ctx!.Package), T("Choose a texture"), Write));

                if (value.Length > 0 && _ctx is not null
                    && !_ctx.Package.Textures.ContainsKey(value))
                {
                    Note(g, T("No texture \"{0}\" is declared in this package.", value), Warn);
                }
                break;
            }

            default:
                Row(g, field.Label, Field(Xml.Tx(def, tag), Write));
                break;
        }
    }

    /// <summary>An alignment block as its seven flags: DAoCEd's AlignEditor.</summary>
    private Control AlignGroup(XElement def, string tag, string title)
    {
        var g = NewRows();

        foreach (var (flag, label) in ControlSchema.AlignmentFlags)
        {
            string f = flag;
            var check = new CheckBox
            {
                IsChecked = ControlSchema.Flag(def, tag, f),
            };
            ToolTip.SetTip(check, Hints.TryGetValue(f, out string? hint) ? hint : $"<{f}>");

            check.IsCheckedChanged += (_, _) =>
            {
                ControlSchema.SetFlag(def, tag, f, check.IsChecked == true);
                // Structural: alignment moves the element, so the geometry
                // fields above go stale.
                Edited(structure: true);
            };
            Row(g, label, check);
        }

        return Group(title, g);
    }

    /// <summary>The flag names do not say what they do. OffsetRight/OffsetBottom
    /// are anchors, not mirrored positions (SKILL 4).</summary>
    private static readonly Dictionary<string, string> Hints = new(StringComparer.Ordinal)
    {
        ["TopLeft"] = T("Anchor at the window's top left corner"),
        ["OffsetRight"] = T("Measure the position from the right edge, not the left"),
        ["OffsetBottom"] = T("Measure the position from the bottom edge, not the top"),
        ["GrowWidth"] = T("Fill the window's width"),
        ["GrowHeight"] = T("Fill the window's height"),
        ["CenterHorizontally"] = T("Center between the left and right edges"),
        ["CenterVertically"] = T("Center between the top and bottom edges"),
    };

    // -----------------------------------------------------------------
    // Tabs
    // -----------------------------------------------------------------
    //
    // DAoCEd's TabEditor, the one part of a control type ControlSchema cannot
    // reach: <Tab> and <TabControl> are nested blocks, and the schema covers
    // leaf tags. Until now they were editable only through the raw XML box.

    /// <summary>The tabs themselves, in the order the tab row draws them.</summary>
    private Control TabsGroup(XElement def)
    {
        var g = NewRows();
        var tabs = TabEditor.Tabs(def);

        foreach (var tab in tabs)
        {
            var t = tab;
            var row = new DockPanel();

            var remove = Action(T("Remove"), T("Remove the tab and the assignments naming it"), async () =>
            {
                string what = TabEditor.NameOf(t) is { Length: > 0 } n ? n : TabEditor.IdOf(t);
                if (Confirm is not null && !await Confirm(T("Remove the tab \"{0}\"?", what))) return;
                TabEditor.RemoveTab(def, t);
                Edited(structure: true);
            });
            remove.Foreground = DangerBrush;
            remove.Margin = new Thickness(4, 0, 0, 0);
            DockPanel.SetDock(remove, Dock.Right);
            row.Children.Add(remove);

            var id = Field(TabEditor.IdOf(t), v => { TabEditor.SetId(def, t, v); Edited(); });
            id.Width = 54;
            ToolTip.SetTip(id, T("The id the assignments name. Changing it carries them along."));
            DockPanel.SetDock(id, Dock.Left);
            row.Children.Add(id);

            var name = Field(TabEditor.NameOf(t), v => { TabEditor.SetName(t, v); Edited(); });
            name.Margin = new Thickness(4, 0, 0, 0);
            row.Children.Add(name);

            Row(g, T("Id / name"), row);
        }

        if (tabs.Count == 0)
            Note(g, T("No tabs yet. Without one the window draws every element at once."), Faint);

        var add = Action(T("+ Tab"), T("Add a tab at the end of the row"), () =>
        {
            TabEditor.AddTab(def);
            Edited(structure: true);
        });
        add.HorizontalAlignment = HorizontalAlignment.Left;
        Row(g, "", add);

        return Group(T("Tabs"), g);
    }

    /// <summary>
    /// The assignments, grouped under the tab they name. Grouped rather than
    /// listed flat because a real window carries a lot of them: 193 in
    /// training_window of the reference package. The rows of a tab are built
    /// when it is opened, so a closed one costs nothing.
    /// </summary>
    private Control TabContentsGroup(XElement def)
    {
        var g = NewRows();
        var tabs = TabEditor.Tabs(def);

        var byTab = TabEditor.Members(def)
            .GroupBy(TabEditor.TabIdOf, StringComparer.Ordinal)
            .ToDictionary(x => x.Key, x => x.ToList(), StringComparer.Ordinal);

        var ids = tabs.Select(TabEditor.IdOf).Distinct(StringComparer.Ordinal).ToList();

        // An assignment may name a tab that is not in the list. That hides its
        // element on every tab (WindowRenderer.HiddenByTab), so it has to be
        // visible here rather than only in the file.
        foreach (string orphan in byTab.Keys)
            if (!ids.Contains(orphan, StringComparer.Ordinal))
                ids.Add(orphan);

        foreach (string id in ids)
        {
            string tabId = id;
            var mine = byTab.TryGetValue(tabId, out var list) ? list : new List<XElement>();
            var expander = new Expander
            {
                Header = T("{0}  ({1})", TabLabel(tabs, tabId), mine.Count),
                FontSize = 12,
                Margin = new Thickness(0, 2, 0, 0),
                IsExpanded = tabId.Length > 0 && tabId == _ctx?.ActiveTab,
            };

            if (expander.IsExpanded) expander.Content = TabMemberRows(def, tabId, mine);
            else expander.PropertyChanged += (_, e) =>
            {
                if (e.Property != Expander.IsExpandedProperty) return;
                if (expander.IsExpanded && expander.Content is null)
                    expander.Content = TabMemberRows(def, tabId, mine);
            };

            Wide(g, expander);
        }

        Note(g, T("An element without an assignment shows on every tab."), Faint);

        return Group(T("Tab contents"), g);
    }

    private static string TabLabel(IReadOnlyList<XElement> tabs, string id)
    {
        if (id.Length == 0) return T("Without a tab id");

        var tab = tabs.FirstOrDefault(t => TabEditor.IdOf(t) == id);
        if (tab is null) return T("{0} (no such tab)", id);

        string name = TabEditor.NameOf(tab);
        return name.Length == 0 ? id : T("{0} - {1}", id, name);
    }

    private Control TabMemberRows(XElement def, string tabId, List<XElement> members)
    {
        var g = NewRows();
        var window = def.Parent;

        foreach (var member in members)
        {
            var m = member;
            var row = new DockPanel();

            // "x" rather than "Remove": the row already carries a text field
            // and a picker, and the panel is a column, not a page.
            var remove = Action("x", T("Remove the assignment; the element shows on every tab again"), () =>
            {
                TabEditor.RemoveMember(m);
                Edited(structure: true);
            });
            remove.Foreground = DangerBrush;
            remove.Margin = new Thickness(4, 0, 0, 0);
            DockPanel.SetDock(remove, Dock.Right);
            row.Children.Add(remove);

            /* Moving an assignment to another tab. The first version of this
               panel had a tab drop-down on the row, and four controls in a pane
               270 px wide overlapped into an unreadable stripe — so it came out
               again and moving meant a remove here and an add there, with the
               control id typed a second time in between.

               A button that opens the picker costs one glyph of width instead of
               a drop-down's hundred, and the picker is what the rest of the app
               uses for a list that does not fit. */
            var move = Action("→", T("Move this assignment to another tab"), async () =>
            {
                var tabs = TabEditor.Tabs(def);
                if (tabs.Count < 2)
                {
                    Edited();
                    return;
                }

                var choices = tabs
                    .Select(t => new Choice(TabLabel(tabs, TabEditor.IdOf(t)), TabEditor.IdOf(t)))
                    .ToList();

                string? picked = await PickerDialog.PickAsync(
                    TopLevel.GetTopLevel(this) as Window ?? new Window(),
                    T("Move to which tab?"), choices, tabId);
                if (string.IsNullOrEmpty(picked)) return;

                // Two blocks naming one control on one tab are noise in the
                // file and two rows here that cannot be told apart.
                if (TabEditor.AlreadyOn(def, picked, TabEditor.ControlIdOf(m)))
                    TabEditor.RemoveMember(m);
                else if (!TabEditor.MoveMember(m, picked))
                    return;

                Edited(structure: true);
            });
            move.Margin = new Thickness(4, 0, 0, 0);
            ToolTip.SetTip(move, T("Move this assignment to another tab"));
            DockPanel.SetDock(move, Dock.Right);
            row.Children.Add(move);

            var pick = Combo(TabEditor.ControlIdOf(m),
                () => window is null ? new List<Choice>() : ChoiceList.Controls(window),
                T("Choose a control"),
                v => { XmlEdit.SetSub(m, v, "ControlId"); Edited(); });
            pick.Width = 112;
            DockPanel.SetDock(pick, Dock.Left);
            row.Children.Add(pick);

            // What the id points at, as text rather than as a second field: the
            // element itself is edited by picking it, not from here. It gives
            // way first when the pane is narrow, which is why it is trimmed.
            var found = window is null ? null : Control(window, TabEditor.ControlIdOf(m));
            row.Children.Add(new TextBlock
            {
                Text = found is null ? T("no element with this id") : ControlSchema.NameOf(found.Name.LocalName),
                Foreground = found is null ? Warn : Dim,
                FontSize = 11.5,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(6, 0, 0, 0),
                TextTrimming = TextTrimming.CharacterEllipsis,
            });

            Wide(g, row);
        }

        var add = Action(T("+ Control"), T("Show one more element on this tab"), () =>
        {
            TabEditor.AddMember(def, tabId, "");
            Edited(structure: true);
        });
        add.HorizontalAlignment = HorizontalAlignment.Left;
        Row(g, "", add);

        return g;
    }

    /// <summary>The element an assignment names, or null when nothing carries the id.</summary>
    private static XElement? Control(XElement window, string controlId) =>
        ElementEditor.ElementsOf(window)
            .FirstOrDefault(e => Xml.Tx(e, "ControlId") == controlId);

    /// <summary>Id and tooltip id: DAoCEd's ControlNode, on every type.</summary>
    private Control IdentityGroup(XElement def)
    {
        var g = NewRows();

        Row(g, T("Control id"), Field(Xml.Tx(def, "ControlId"),
            v => { XmlEdit.SetSub(def, v, "ControlId"); Edited(); }));
        Note(g, T("Names the control for tabs and for the game's own lookups."), Faint);

        Row(g, T("Tooltip id"), Field(Xml.Tx(def, "ToolTipID"),
            v => { XmlEdit.SetOrRemove(def, v, "ToolTipID"); Edited(); }));

        return Group(T("Identification"), g);
    }

    /// <summary>
    /// Leaf tags the type is not supposed to have, shown so they are not
    /// silently invisible. Nested blocks stay to the raw XML box.
    /// </summary>
    private Control? ExtraGroup(XElement def)
    {
        if (!ControlSchema.Knows(def)) return null;

        var known = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "ControlId", "Position", "Alignment", "ToolTipID", "Width", "Height", "Visible",
        };
        foreach (var field in ControlSchema.Fields(def)) known.Add(field.Tag);

        var extras = def.Elements()
            .Where(e => !e.HasElements && !known.Contains(e.Name.LocalName))
            .ToList();
        if (extras.Count == 0) return null;

        var g = NewRows();
        foreach (var extra in extras)
        {
            string tag = extra.Name.LocalName;
            Row(g, tag, Field(Xml.Tx(def, tag),
                v => { XmlEdit.SetSub(def, v, tag); Edited(); }));
        }

        Note(g, T("Not part of a {0} as the editor knows it. Left alone, and editable here.", ControlSchema.NameOf(def.Name.LocalName)), Faint);

        return Group(T("Further tags"), g);
    }

    private Control TextGroup(XElement def)
    {
        var g = NewRows();

        // The display text keeps its leading spaces — DAoC aligns with them
        // (see Xml.TxDisplay).
        string key = XmlEdit.TextKey(def);
        var content = Field(Xml.TxDisplay(def, key), v =>
        {
            XmlEdit.SetSub(def, v, key);
            Edited();
        });
        content.AcceptsReturn = true;
        content.TextWrapping = TextWrapping.Wrap;
        content.MinHeight = 56;
        Row(g, T("Content"), content);

        Row(g, T("Font"), Combo(Xml.Tx(def, "FontName"),
            () => ChoiceList.Fonts(_ctx!.Package), T("Choose a font"),
            v => { XmlEdit.SetOrRemove(def, v, "FontName"); Edited(); }));

        Row(g, T("Colour"), ElementColorRow(def));

        return Group(T("Text & font"), g);
    }

    private Control TemplateGroup(XElement def)
    {
        var g = NewRows();
        var pkg = _ctx!.Package;

        string template = Xml.Tx(def, "TemplateName");
        Row(g, T("Template"), Combo(template,
            () => ChoiceList.Templates(pkg, ChoiceList.TemplateTypesFor(def.Name.LocalName, "TemplateName")),
            T("Choose a template"),
            v => { XmlEdit.SetOrRemove(def, v, "TemplateName"); Edited(); },
            PickerPreview.Template));

        if (template.Length > 0 && template != "none" && !pkg.ByNameLc.ContainsKey(template))
        {
            Note(g, T("The template “{0}” is not defined in this package. The element stays invisible in the game too — pick one that exists.", template), Warn);
        }

        Row(g, T("ControlId"), Field(Xml.Tx(def, "ControlId"),
            v => { XmlEdit.SetOrRemove(def, v, "ControlId"); Edited(); }));

        string adapterKey = XmlEdit.AdapterKey(def);
        string adapter = SampleData.AdapterOf(def);
        Row(g, T("Adapter"), Combo(adapter,
            () => ChoiceList.Adapters(_ctx.Reference), T("Choose an adapter"),
            v => { XmlEdit.SetOrRemove(def, v, adapterKey); Edited(); }));

        if (adapter.Length > 0)
        {
            string? sample = SampleData.For(
                adapter, (int)RenderMath.Num(Xml.Tx(def, "MaxCharacters")), _ctx.Reference);
            if (sample is not null) Note(g, T("Sample value: “{0}”", FirstLine(sample)), Faint);
        }

        string eventKey = XmlEdit.EventKey(def);
        string action = XmlEdit.EventOf(def);
        Row(g, T("Action"), Combo(action,
            () => ChoiceList.Events(_ctx.Reference), T("Choose an event"),
            // Events have no visible effect, so no redraw is needed — but the
            // window still becomes dirty and the value has to be kept.
            v => { XmlEdit.SetOrRemove(def, v, eventKey); Edited(); }, PickerPreview.Event));

        if (action.Length > 0 && _ctx.Reference.Events.TryGetValue(action, out var description) && description.Length > 0)
            Note(g, T(ChoiceList.Plain(description)), Good);

        // Fields that only mean something in the running game (sorting, state
        // lookup, icon source). They are shown when they are there, so they
        // stay editable instead of being silently carried along.
        foreach (var (tag, label, hint, isEvent) in new[]
                 {
                     ("OnHeaderClickEvent", T("Header click"),
                      T("Event fired when the column heading is clicked"), true),
                     ("StateAdapterName", T("State adapter"),
                      T("Supplies the element's state in the game"), false),
                     ("BaseAdapterName", T("Base adapter"),
                      T("Basis for picking the icon"), false),
                 })
        {
            if (Xml.Sub(def, tag) is null) continue;

            string t = tag;
            Row(g, label, Combo(Xml.Tx(def, tag),
                () => isEvent ? ChoiceList.Events(_ctx.Reference) : ChoiceList.Adapters(_ctx.Reference),
                T("Choose {0}", label.ToLowerInvariant()),
                v => { XmlEdit.SetOrRemove(def, v, t); Edited(); },
                isEvent ? PickerPreview.Event : PickerPreview.None));
            Note(g, hint, Faint);
        }

        return Group(T("Template & identification"), g);
    }

    /// <summary>
    /// The element as raw XML. The way out for everything the fields above do
    /// not cover — the format has more tags than any panel will ever show.
    /// </summary>
    private Control XmlGroup(XElement def)
    {
        var g = NewRows();

        var box = new TextBox
        {
            Text = ElementEditor.ToXml(def),
            AcceptsReturn = true,
            MinHeight = 150,
            FontFamily = new FontFamily("monospace"),
            FontSize = 11,
            Padding = new Thickness(6, 3),
        };
        Wide(g, box);

        var status = new TextBlock
        {
            Foreground = Warn,
            FontSize = 11,
            TextWrapping = TextWrapping.Wrap,
            IsVisible = false,
        };

        var apply = new Button
        {
            Content = T("Apply XML"),
            HorizontalAlignment = HorizontalAlignment.Stretch,
            Margin = new Thickness(0, 4, 0, 0),
        };
        apply.Click += (_, _) =>
        {
            try
            {
                // Parsed before anything is replaced, so a typo cannot cost
                // the element.
                var fresh = ElementEditor.ReplaceFromXml(def, box.Text ?? "");
                status.IsVisible = false;
                Edited(structure: true, select: fresh);
            }
            catch (XmlException ex)
            {
                status.Text = T("The XML is broken: ") + ex.Message;
                status.IsVisible = true;
            }
        };

        Wide(g, apply);
        Wide(g, status);

        return Group(T("XML of this element"), g);
    }

    private Control WindowGroup(WindowDef win)
    {
        var g = NewRows();

        Row(g, T("Width"), NumField(Xml.Tx(win.Node, "Width"),
            v => { XmlEdit.SetSub(win.Node, v, "Width"); Edited(); }));
        Row(g, T("Height"), NumField(Xml.Tx(win.Node, "Height"),
            v => { XmlEdit.SetSub(win.Node, v, "Height"); Edited(); }));
        // <TitleHeight> is a drag zone, not a visible bar (SKILL §4).
        Row(g, T("Title height"), NumField(Xml.Tx(win.Node, "TitleHeight"),
            v => { XmlEdit.SetSub(win.Node, v, "TitleHeight"); Edited(); }));

        // The id goes into the tag it was read from — see XmlEdit.WindowIdKey
        // for why the original's <WindowId> would be the wrong one.
        Row(g, T("Id"), Field(win.Id, v =>
        {
            if (!PackageEditor.Rename(win, v)) return;   // an empty name is refused
            Changed?.Invoke(this, new EditEventArgs { Select = _def, WindowList = true });
        }));

        Row(g, T("File"), new TextBlock
        {
            Text = win.File,
            Foreground = Faint,
            FontSize = 11,
            TextWrapping = TextWrapping.Wrap,
            VerticalAlignment = VerticalAlignment.Center,
        });

        return Group(T("Window — {0}", win.Id), g, "window");
    }

    /// <summary>Ask, then take the window shown out of the package.</summary>
    public async Task DeleteWindowAsync()
    {
        if (_ctx is null || _win is not { } win) return;
        if (Confirm is not null && !await Confirm(T("Delete the window “{0}”?", win.Id))) return;

        PackageEditor.DeleteWindow(_ctx.Package, win);
        Changed?.Invoke(this, new EditEventArgs { WindowList = true, WindowDeleted = true });
    }
}
