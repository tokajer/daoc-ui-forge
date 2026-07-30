using System.Globalization;
using System.Xml;
using System.Xml.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using DaocUiWerkstatt.Core.Editing;
using DaocUiWerkstatt.Core.Model;
using DaocUiWerkstatt.Core.Render;
using SkiaSharp;

namespace DaocUiWerkstatt.App;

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
    private static readonly IBrush Dim = Brush.Parse("#8a8070");
    private static readonly IBrush Faint = Brush.Parse("#6d6355");
    private static readonly IBrush Warn = Brush.Parse("#e0a45a");
    private static readonly IBrush Good = Brush.Parse("#8fa88f");
    private static readonly IBrush HeadBrush = Brush.Parse("#8a6d2f");
    private static readonly IBrush GroupBrush = Brush.Parse("#221e19");
    private static readonly IBrush DangerBrush = Brush.Parse("#e08a6a");

    private RenderContext? _ctx;
    private WindowDef? _win;
    private XElement? _def;

    /// <summary>
    /// The clipboard, as in the original: one entry, app-wide, holding a
    /// detached copy rather than the live node so that cut-then-paste works.
    /// </summary>
    private XElement? _clipboard;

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

        var stack = new StackPanel { Spacing = 8 };

        if (def is null)
        {
            stack.Children.Add(new TextBlock
            {
                Text = win is null
                    ? "Open a package and pick a window on the left."
                    : "Click an element in the preview, or pick one from the tree.",
                Foreground = Dim,
                FontSize = 12,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(4, 6, 4, 6),
            });
        }
        else
        {
            stack.Children.Add(TypeTag(def));
            stack.Children.Add(Toolbar(def));
            stack.Children.Add(GeometryGroup(def));
            if (ElementEditor.HasText(def)) stack.Children.Add(TextGroup(def));
            stack.Children.Add(TemplateGroup(def));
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
        Background = Brush.Parse("#2b2620"),
        Padding = new Thickness(8, 4),
        CornerRadius = new CornerRadius(3),
        HorizontalAlignment = HorizontalAlignment.Left,
        Child = new TextBlock
        {
            // "ButtonDef" reads better as "Button" — the original strips the
            // suffix in the same place.
            Text = def.Name.LocalName.EndsWith("Def", StringComparison.Ordinal)
                ? def.Name.LocalName[..^3]
                : def.Name.LocalName,
            Foreground = Brush.Parse("#d8c9a4"),
            FontSize = 12,
        },
    };

    private static Grid NewRows() => new()
    {
        ColumnDefinitions = new ColumnDefinitions("Auto,*"),
        Margin = new Thickness(0, 4, 0, 0),
    };

    private static Border Group(string title, Grid rows)
    {
        var stack = new StackPanel();
        stack.Children.Add(new TextBlock
        {
            Text = title.ToUpperInvariant(),
            Foreground = HeadBrush,
            FontSize = 10.5,
        });
        stack.Children.Add(rows);

        return new Border
        {
            Background = GroupBrush,
            Padding = new Thickness(8, 6),
            CornerRadius = new CornerRadius(3),
            Child = stack,
        };
    }

    private static void Row(Grid g, string label, Control control)
    {
        int r = g.RowDefinitions.Count;
        g.RowDefinitions.Add(new RowDefinition(GridLength.Auto));

        var text = new TextBlock
        {
            Text = label,
            Foreground = Dim,
            FontSize = 11.5,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 2, 8, 2),
        };
        Grid.SetRow(text, r);
        Grid.SetColumn(text, 0);

        control.Margin = new Thickness(0, 2, 0, 2);
        Grid.SetRow(control, r);
        Grid.SetColumn(control, 1);

        g.Children.Add(text);
        g.Children.Add(control);
    }

    private static void Wide(Grid g, Control control)
    {
        int r = g.RowDefinitions.Count;
        g.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
        Grid.SetRow(control, r);
        Grid.SetColumn(control, 0);
        Grid.SetColumnSpan(control, 2);
        g.Children.Add(control);
    }

    /// <summary>A dim note under a field — a sample value, a warning, a description.</summary>
    private static void Note(Grid g, string text, IBrush brush)
    {
        int r = g.RowDefinitions.Count;
        g.RowDefinitions.Add(new RowDefinition(GridLength.Auto));

        var block = new TextBlock
        {
            Text = text,
            Foreground = brush,
            FontSize = 11,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 0, 0, 4),
        };
        Grid.SetRow(block, r);
        Grid.SetColumn(block, 1);
        g.Children.Add(block);
    }

    /// <summary>
    /// A text field that reports only real changes.
    ///
    /// <para><b>Why the comparison.</b> Attaching the handler after the initial
    /// value is not enough: a <see cref="TextBox"/> raises
    /// <see cref="TextBox.TextChanged"/> once more while its template is being
    /// applied, and the value that arrives is the one that was already there.
    /// Acting on it wrote every field back on the first build — which marked
    /// the window dirty without anyone touching it and, worse, created
    /// &lt;Width&gt; and &lt;Name&gt; elements in files that had none.</para>
    ///
    /// <para>Writing back the same value is not an edit anyway, so the guard is
    /// right on its own terms — this is only where it was noticed.</para>
    /// </summary>
    private static TextBox Field(string value, Action<string> onInput)
    {
        var box = new TextBox { Text = value, FontSize = 12, Padding = new Thickness(6, 3) };

        string last = value;
        box.TextChanged += (_, _) =>
        {
            string now = box.Text ?? "";
            if (now == last) return;
            last = now;
            onInput(now);
        };
        return box;
    }

    /// <summary>
    /// A numeric field. Mirrors the original's <c>num(v)</c>: whatever cannot
    /// be read counts as 0, so a half-typed "-" does not throw.
    /// </summary>
    private static TextBox NumField(string value, Action<double> onInput) =>
        Field(value, s => onInput(RenderMath.Num(s)));

    /// <summary>Text field plus a "…" button opening the filterable list.</summary>
    private Control Combo(string value, Func<List<Choice>> items, string title, Action<string> onInput)
    {
        var box = Field(value, onInput);

        var button = new Button
        {
            Content = "…",
            Padding = new Thickness(9, 2),
            Margin = new Thickness(4, 0, 0, 0),
        };
        ToolTip.SetTip(button, "Choose from a list");
        button.Click += async (_, _) =>
        {
            if (TopLevel.GetTopLevel(this) is not Window owner) return;
            string? picked = await PickerDialog.PickAsync(owner, title, items(), box.Text);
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
    /// Colour as a swatch, a hex value and an alpha value. DAoC stores colours
    /// as four separate values &lt;R&gt;&lt;G&gt;&lt;B&gt;&lt;A&gt;; typing
    /// those one by one is impractical, so they are bundled here — the XML
    /// structure is untouched by that.
    ///
    /// <para>No native colour dialog: that would mean the
    /// Avalonia.Controls.ColorPicker package, and a hex field plus a swatch
    /// does the same job with what is already here.</para>
    /// </summary>
    private Control ColorRow(XElement def)
    {
        var swatch = new Border
        {
            Width = 26,
            BorderThickness = new Thickness(1),
            BorderBrush = Brush.Parse("#000"),
            CornerRadius = new CornerRadius(2),
            Margin = new Thickness(0, 0, 6, 0),
        };
        SKColor Current() => RenderMath.ColorOf(def, "Color", SKColors.White);

        void Paint(SKColor c) =>
            swatch.Background = new SolidColorBrush(Color.FromArgb(c.Alpha, c.Red, c.Green, c.Blue));

        void Push(byte r, byte g, byte b, byte a)
        {
            XmlEdit.SetSub(def, r.ToString(CultureInfo.InvariantCulture), "Color", "R");
            XmlEdit.SetSub(def, g.ToString(CultureInfo.InvariantCulture), "Color", "G");
            XmlEdit.SetSub(def, b.ToString(CultureInfo.InvariantCulture), "Color", "B");
            XmlEdit.SetSub(def, a.ToString(CultureInfo.InvariantCulture), "Color", "A");
            Paint(new SKColor(r, g, b, a));
            Edited();
        }

        var start = Current();
        Paint(start);

        // Through Field, so a repeated value is not an edit — otherwise the
        // first build would write a <Color> block into elements that had none.
        var hex = Field($"#{start.Red:x2}{start.Green:x2}{start.Blue:x2}", text =>
        {
            string v = text.Trim().TrimStart('#');
            // The short form #abc is expanded, as in the original.
            if (v.Length == 3) v = string.Concat(v.Select(c => $"{c}{c}"));
            if (v.Length != 6 || !v.All(Uri.IsHexDigit)) return;   // half-typed: wait

            Push(Convert.ToByte(v[..2], 16), Convert.ToByte(v.Substring(2, 2), 16),
                 Convert.ToByte(v.Substring(4, 2), 16), Current().Alpha);
        });
        hex.Width = 92;
        ToolTip.SetTip(hex, "Hex value, e.g. #c8a04a");

        var alpha = Field(start.Alpha.ToString(CultureInfo.InvariantCulture), text =>
        {
            var c = Current();
            Push(c.Red, c.Green, c.Blue, (byte)Math.Clamp((int)RenderMath.Num(text, 255), 0, 255));
        });
        alpha.Width = 56;
        alpha.Margin = new Thickness(6, 0, 0, 0);
        ToolTip.SetTip(alpha, "Opacity (0–255)");

        var panel = new StackPanel { Orientation = Orientation.Horizontal };
        panel.Children.Add(swatch);
        panel.Children.Add(hex);
        panel.Children.Add(alpha);
        return panel;
    }

    private Button Action(string label, string tip, Action onClick)
    {
        var b = new Button { Content = label, FontSize = 11, Padding = new Thickness(7, 3) };
        ToolTip.SetTip(b, tip);
        b.Click += (_, _) => onClick();
        return b;
    }

    // -----------------------------------------------------------------
    // The groups
    // -----------------------------------------------------------------

    /// <summary>
    /// The toolbar of DAoCEd: clipboard, drawing order, deleting, visibility.
    /// All of these change the set of elements, so they rebuild the panel.
    /// </summary>
    private Control Toolbar(XElement def)
    {
        var bar = new WrapPanel { Orientation = Orientation.Horizontal };

        void Add(string label, string tip, Action onClick) =>
            bar.Children.Add(Action(label, tip, onClick));

        Add("Copy", "Copy the element to the clipboard",
            () => _clipboard = ElementEditor.Copy(def));

        Add("Cut", "Cut the element out", () =>
        {
            _clipboard = ElementEditor.Cut(def);
            Edited(structure: true, select: null);
        });

        Add("Paste", "Insert the copied element", () =>
        {
            if (_clipboard is null) return;
            var fresh = ElementEditor.Paste(def, _clipboard);
            Edited(structure: true, select: fresh);
        });

        Add("Duplicate", "Make a copy right beside it", () =>
        {
            var copy = ElementEditor.Duplicate(def);
            Edited(structure: true, select: copy);
        });

        Add("▲ forward", "One place later, so it is drawn on top",
            () => { if (ElementEditor.MoveForward(def)) Edited(structure: true); });

        Add("▼ back", "One place earlier, so it is drawn underneath",
            () => { if (ElementEditor.MoveBackward(def)) Edited(structure: true); });

        Add("Front", "Drawn last of all",
            () => { if (ElementEditor.MoveToFront(def)) Edited(structure: true); });

        Add("Back", "Drawn first of all",
            () => { if (ElementEditor.MoveToBack(def)) Edited(structure: true); });

        Add("Position 0", "Back to 0,0",
            () => { ElementEditor.ResetPosition(def); Edited(structure: true); });

        bool visible = ElementEditor.IsVisible(def);
        Add(visible ? "Hide" : "Show", "Toggle <Visible>",
            () => { ElementEditor.ToggleVisible(def); Edited(structure: true); });

        var delete = Action("Delete", "Remove the element", async () =>
        {
            if (Confirm is not null && !await Confirm("Delete this element?")) return;
            ElementEditor.Delete(def);
            Edited(structure: true, select: null);
        });
        delete.Foreground = DangerBrush;
        bar.Children.Add(delete);

        foreach (var child in bar.Children)
            child.Margin = new Thickness(0, 0, 4, 4);

        return bar;
    }

    private Control GeometryGroup(XElement def)
    {
        var g = NewRows();
        var pos = Xml.Sub(def, "Position");

        Row(g, "X", NumField(Xml.Tx(pos, "X"),
            v => { XmlEdit.SetSub(def, v, "Position", "X"); Edited(); }));
        Row(g, "Y", NumField(Xml.Tx(pos, "Y"),
            v => { XmlEdit.SetSub(def, v, "Position", "Y"); Edited(); }));
        Row(g, "Width", NumField(Xml.Tx(def, "Width"),
            v => { XmlEdit.SetSub(def, v, "Width"); Edited(); }));
        Row(g, "Height", NumField(Xml.Tx(def, "Height"),
            v => { XmlEdit.SetSub(def, v, "Height"); Edited(); }));

        // Nudging by a pixel. Because these change the value the fields show,
        // they rebuild the panel — otherwise X and Y would go stale.
        var nudge = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 3 };
        foreach (var (label, dx, dy) in new[]
                 {
                     ("◄", -1d, 0d), ("►", 1d, 0d), ("▲", 0d, -1d), ("▼", 0d, 1d),
                 })
        {
            nudge.Children.Add(Action(label, "Move by one pixel", () =>
            {
                ElementEditor.Nudge(def, dx, dy);
                Edited(structure: true);
            }));
        }
        Row(g, "Nudge", nudge);

        return Group("Position & size", g);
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
        Row(g, "Content", content);

        Row(g, "Font", Combo(Xml.Tx(def, "FontName"),
            () => ChoiceList.Fonts(_ctx!.Package), "Choose a font",
            v => { XmlEdit.SetOrRemove(def, v, "FontName"); Edited(); }));

        Row(g, "Colour", ColorRow(def));

        return Group("Text & font", g);
    }

    private Control TemplateGroup(XElement def)
    {
        var g = NewRows();
        var pkg = _ctx!.Package;

        string template = Xml.Tx(def, "TemplateName");
        Row(g, "Template", Combo(template,
            () => ChoiceList.Templates(pkg), "Choose a template",
            v => { XmlEdit.SetOrRemove(def, v, "TemplateName"); Edited(); }));

        if (template.Length > 0 && template != "none" && !pkg.ByNameLc.ContainsKey(template))
        {
            Note(g, $"The template “{template}” is not defined in this package. " +
                    "The element stays invisible in the game too — pick one that exists.", Warn);
        }

        Row(g, "ControlId", Field(Xml.Tx(def, "ControlId"),
            v => { XmlEdit.SetOrRemove(def, v, "ControlId"); Edited(); }));

        string adapterKey = XmlEdit.AdapterKey(def);
        string adapter = SampleData.AdapterOf(def);
        Row(g, "Adapter", Combo(adapter,
            () => ChoiceList.Adapters(_ctx.Reference), "Choose an adapter",
            v => { XmlEdit.SetOrRemove(def, v, adapterKey); Edited(); }));

        if (adapter.Length > 0)
        {
            string? sample = SampleData.For(
                adapter, (int)RenderMath.Num(Xml.Tx(def, "MaxCharacters")), _ctx.Reference);
            if (sample is not null) Note(g, $"Sample value: “{sample}”", Faint);
        }

        string eventKey = XmlEdit.EventKey(def);
        string action = XmlEdit.EventOf(def);
        Row(g, "Action", Combo(action,
            () => ChoiceList.Events(_ctx.Reference), "Choose an event",
            // Events have no visible effect, so no redraw is needed — but the
            // window still becomes dirty and the value has to be kept.
            v => { XmlEdit.SetOrRemove(def, v, eventKey); Edited(); }));

        if (action.Length > 0 && _ctx.Reference.Events.TryGetValue(action, out var description))
            Note(g, ChoiceList.Plain(description), Good);

        // Fields that only mean something in the running game (sorting, state
        // lookup, icon source). They are shown when they are there, so they
        // stay editable instead of being silently carried along.
        foreach (var (tag, label, hint, isEvent) in new[]
                 {
                     ("OnHeaderClickEvent", "Header click",
                      "Event fired when the column heading is clicked", true),
                     ("StateAdapterName", "State adapter",
                      "Supplies the element's state in the game", false),
                     ("BaseAdapterName", "Base adapter",
                      "Basis for picking the icon", false),
                 })
        {
            if (Xml.Sub(def, tag) is null) continue;

            string t = tag;
            Row(g, label, Combo(Xml.Tx(def, tag),
                () => isEvent ? ChoiceList.Events(_ctx.Reference) : ChoiceList.Adapters(_ctx.Reference),
                $"Choose {label.ToLowerInvariant()}",
                v => { XmlEdit.SetOrRemove(def, v, t); Edited(); }));
            Note(g, hint, Faint);
        }

        return Group("Template & identification", g);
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
            Content = "Apply XML",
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
                status.Text = "The XML is broken: " + ex.Message;
                status.IsVisible = true;
            }
        };

        Wide(g, apply);
        Wide(g, status);

        return Group("XML of this element", g);
    }

    private Control WindowGroup(WindowDef win)
    {
        var g = NewRows();

        Row(g, "Width", NumField(Xml.Tx(win.Node, "Width"),
            v => { XmlEdit.SetSub(win.Node, v, "Width"); Edited(); }));
        Row(g, "Height", NumField(Xml.Tx(win.Node, "Height"),
            v => { XmlEdit.SetSub(win.Node, v, "Height"); Edited(); }));
        // <TitleHeight> is a drag zone, not a visible bar (SKILL §4).
        Row(g, "Title height", NumField(Xml.Tx(win.Node, "TitleHeight"),
            v => { XmlEdit.SetSub(win.Node, v, "TitleHeight"); Edited(); }));

        // The id goes into the tag it was read from — see XmlEdit.WindowIdKey
        // for why the original's <WindowId> would be the wrong one.
        Row(g, "Id", Field(win.Id, v =>
        {
            if (!PackageEditor.Rename(win, v)) return;   // an empty name is refused
            Changed?.Invoke(this, new EditEventArgs { Select = _def, WindowList = true });
        }));

        Row(g, "File", new TextBlock
        {
            Text = win.File,
            Foreground = Faint,
            FontSize = 11,
            TextWrapping = TextWrapping.Wrap,
            VerticalAlignment = VerticalAlignment.Center,
        });

        var delete = Action("Delete window", "Remove the window from the package", async () =>
        {
            if (Confirm is not null && !await Confirm($"Delete the window “{win.Id}”?")) return;
            if (_ctx is null) return;

            PackageEditor.DeleteWindow(_ctx.Package, win);
            Changed?.Invoke(this, new EditEventArgs { WindowList = true, WindowDeleted = true });
        });
        delete.Foreground = DangerBrush;
        delete.HorizontalAlignment = HorizontalAlignment.Left;
        Row(g, "", delete);

        return Group($"Window — {win.Id}", g);
    }
}
