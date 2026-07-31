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
using static DaocUiWerkstatt.App.FieldControls;

namespace DaocUiWerkstatt.App;

/// <summary>What the template editor changed, and what the host has to do about it.</summary>
public sealed class TemplateEditEventArgs : EventArgs
{
    /// <summary>
    /// The template as it now stands, or null when it was deleted. Replacing
    /// the XML builds a new node, so the host cannot keep the old entry.
    /// </summary>
    public TemplateEntry? Entry { get; init; }

    /// <summary>The list on the left has to be rebuilt (a name, a type or a row is gone).</summary>
    public bool ListChanged { get; init; }
}

/// <summary>
/// The template editor: every field of a template, editable, plus where it is
/// used. Ported from <c>renderTplInspector</c> of the HTML original
/// (line 2817), which follows DAoCEd's template management.
///
/// <para>The panel is generic on purpose — there are around 40 template types
/// and no list of their fields anywhere. What a field looks like comes from its
/// shape, which <see cref="TemplateCatalog.Fields"/> decides and this only
/// turns into controls.</para>
///
/// <para>As in <see cref="PropertyEditor"/>, the panel is not rebuilt while
/// typing: a value goes onto the XML tree and the window is drawn again, but
/// rebuilding the fields would take the focus out of the box mid-word.</para>
/// </summary>
public sealed class TemplateEditor : UserControl
{
    private Package? _pkg;
    private TemplateEntry? _entry;

    /// <summary>Raised whenever something was changed.</summary>
    public event EventHandler<TemplateEditEventArgs>? Changed;

    /// <summary>A window from the "used in" list was clicked.</summary>
    public event EventHandler<WindowDef>? WindowRequested;

    /// <summary>Ask the host for a yes/no. Set by <see cref="MainWindow"/>.</summary>
    public Func<string, Task<bool>>? Confirm { get; set; }

    public TemplateEditor()
    {
        Show(null, null);
    }

    /// <summary>Rebuild the whole panel for this template.</summary>
    public void Show(Package? pkg, TemplateEntry? entry)
    {
        _pkg = pkg;
        _entry = entry;

        var stack = new StackPanel { Spacing = 8 };

        if (pkg is null || entry is null)
        {
            stack.Children.Add(new TextBlock
            {
                Text = "Pick a template on the left.",
                Foreground = Dim,
                FontSize = 12,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(4, 6, 4, 6),
            });
        }
        else
        {
            stack.Children.Add(TypeTag(entry));
            stack.Children.Add(PropertiesGroup(entry));
            stack.Children.Add(XmlGroup(pkg, entry));
            stack.Children.Add(UsageGroup(pkg, entry));
            stack.Children.Add(DeleteGroup(pkg, entry));
        }

        Content = new ScrollViewer
        {
            HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled,
            Content = stack,
        };
    }

    /// <summary>
    /// A field was edited. The file becomes dirty — no window changed, so
    /// nothing else would notice — and the host draws the current window again,
    /// because it may well be showing this very template.
    /// </summary>
    private void Edited(bool listChanged = false, TemplateEntry? entry = null)
    {
        if (_pkg is not null && (entry ?? _entry) is { } t)
            PackageEditor.MarkFileDirty(_pkg, t.Node);

        Changed?.Invoke(this, new TemplateEditEventArgs
        {
            Entry = entry ?? _entry,
            ListChanged = listChanged,
        });
    }

    // -----------------------------------------------------------------
    // The groups
    // -----------------------------------------------------------------

    private static Control TypeTag(TemplateEntry t) => new Border
    {
        Background = Brush.Parse("#2b2620"),
        Padding = new Thickness(8, 4),
        CornerRadius = new CornerRadius(3),
        HorizontalAlignment = HorizontalAlignment.Left,
        Child = new TextBlock
        {
            Text = $"{t.ShortType} · template",
            Foreground = Brush.Parse("#d8c9a4"),
            FontSize = 12,
        },
    };

    /// <summary>
    /// Every direct field of the template, in the shape that suits it: a value,
    /// a colour, a pair of coordinates, or a block that folds open.
    /// </summary>
    private Control PropertiesGroup(TemplateEntry t)
    {
        var g = NewRows();

        // The name is the template's identity, not one of its values. It is
        // shown so the panel says which template this is, but renaming goes
        // through the XML box — every element referring to the old name would
        // have to be found and changed with it.
        Row(g, "Name", new TextBlock
        {
            Text = t.Name,
            Foreground = Brush.Parse("#d8c9a4"),
            FontSize = 12,
            VerticalAlignment = VerticalAlignment.Center,
        });

        foreach (var field in TemplateCatalog.Fields(t.Node))
            AddField(g, field);

        return Group("Properties", g);
    }

    private void AddField(Grid g, TemplateField field)
    {
        switch (field.Kind)
        {
            case TemplateFieldKind.Value:
                Row(g, field.Label, ValueBox(field.Node));
                break;

            case TemplateFieldKind.Color:
                Row(g, field.Label, ColorBox(field));
                break;

            case TemplateFieldKind.Pair:
                Row(g, field.Label, PairBox(field));
                break;

            case TemplateFieldKind.Block:
                AddBlock(g, field);
                break;
        }
    }

    private TextBox ValueBox(XElement node) =>
        Field(node.Value.Trim(), v => { node.Value = v; Edited(); });

    /// <summary>
    /// The channels of a colour behind one swatch. A missing &lt;A&gt; is
    /// created when the opacity is set, as in the original — the format leaves
    /// it out where it is fully opaque.
    /// </summary>
    private Control ColorBox(TemplateField field)
    {
        var parts = new Dictionary<char, XElement>();
        foreach (var p in field.Parts)
            parts[char.ToUpperInvariant(p.Name.LocalName[0])] = p;

        byte Get(char c, byte fallback) =>
            parts.TryGetValue(c, out var e)
                ? (byte)Math.Clamp((int)RenderMath.Num(e.Value.Trim(), fallback), 0, 255)
                : fallback;

        void Set(char c, byte v)
        {
            if (parts.TryGetValue(c, out var e))
            {
                e.Value = v.ToString(CultureInfo.InvariantCulture);
                return;
            }

            // Only the alpha channel is ever missing; the others define the
            // block in the first place.
            var fresh = XmlEdit.Ensure(field.Node, c.ToString());
            fresh.Value = v.ToString(CultureInfo.InvariantCulture);
            parts[c] = fresh;
        }

        return ColorRow(
            () => new SKColor(Get('R', 255), Get('G', 255), Get('B', 255), Get('A', 255)),
            c =>
            {
                Set('R', c.Red);
                Set('G', c.Green);
                Set('B', c.Blue);
                Set('A', c.Alpha);
                Edited();
            });
    }

    /// <summary>Two coordinates on one line — the original puts X and Y side by side too.</summary>
    private Control PairBox(TemplateField field)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4 };

        foreach (var part in field.Parts)
        {
            var box = ValueBox(part);
            box.Width = 62;
            ToolTip.SetTip(box, part.Name.LocalName);
            row.Children.Add(box);
        }

        return row;
    }

    /// <summary>
    /// A nested block: a button that folds the block's fields open underneath.
    /// Two columns cannot show a tree, so the contents come flattened with
    /// dotted labels (<see cref="TemplateCatalog.Flatten"/>).
    /// </summary>
    private void AddBlock(Grid g, TemplateField field)
    {
        var rows = TemplateCatalog.Flatten(field.Node);

        var inner = NewRows();
        foreach (var row in rows) AddField(inner, row);

        var body = new Border
        {
            BorderBrush = Brush.Parse("#4a3f2a"),
            BorderThickness = new Thickness(2, 0, 0, 0),
            Margin = new Thickness(10, 2, 0, 6),
            Padding = new Thickness(8, 0, 0, 0),
            IsVisible = false,
            Child = inner,
        };

        var toggle = new Button
        {
            Content = $"{rows.Count} field{(rows.Count == 1 ? "" : "s")} …",
            FontSize = 11.5,
            Padding = new Thickness(8, 3),
            HorizontalAlignment = HorizontalAlignment.Left,
        };
        toggle.Click += (_, _) => body.IsVisible = !body.IsVisible;

        Row(g, field.Label, toggle);
        Wide(g, body);
    }

    /// <summary>
    /// The template as raw XML — the way to everything the fields above cannot
    /// reach, including its name and its type.
    /// </summary>
    private Control XmlGroup(Package pkg, TemplateEntry t)
    {
        var g = NewRows();

        var box = new TextBox
        {
            Text = t.Node.ToString(),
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
                // Parsed before anything is replaced, so a typo cannot cost the
                // template.
                var fresh = TemplateCatalog.ReplaceFromXml(pkg, t, box.Text ?? "");
                status.IsVisible = false;

                // The name and the type may have changed with it, so the list
                // is rebuilt and the panel follows the new node.
                _entry = fresh;
                Edited(listChanged: true, entry: fresh);
            }
            catch (XmlException ex)
            {
                status.Text = "The XML is broken: " + ex.Message;
                status.IsVisible = true;
            }
        };

        Wide(g, apply);
        Wide(g, status);

        return Group("XML of this template", g);
    }

    /// <summary>
    /// Which windows use the template. Each is a button, because "where does
    /// this thing show up" is a question you ask in order to go there.
    /// </summary>
    private Control UsageGroup(Package pkg, TemplateEntry t)
    {
        var g = NewRows();
        var used = TemplateCatalog.UsedBy(pkg, t.Name);

        if (used.Count == 0)
        {
            Wide(g, new TextBlock
            {
                Text = "No window uses this template.",
                Foreground = Faint,
                FontSize = 11.5,
                TextWrapping = TextWrapping.Wrap,
            });
            return Group("Used in no window", g);
        }

        var wrap = new WrapPanel { Orientation = Orientation.Horizontal };
        foreach (var win in used)
        {
            var b = Action(win.Id, "Show this window", () => WindowRequested?.Invoke(this, win));
            b.Margin = new Thickness(0, 0, 4, 4);
            wrap.Children.Add(b);
        }
        Wide(g, wrap);

        return Group($"Used in {used.Count} window{(used.Count == 1 ? "" : "s")}", g);
    }

    private Control DeleteGroup(Package pkg, TemplateEntry t)
    {
        var g = NewRows();

        var delete = Action("Delete template", "Remove the template from the package", async () =>
        {
            if (Confirm is not null && !await Confirm(
                    $"Delete the template “{t.Name}”? " +
                    "Every element using it then draws nothing.")) return;

            // Delete marks the file itself, before the node leaves the tree —
            // afterwards there is no way back to the file it came from.
            TemplateCatalog.Delete(pkg, t);

            _entry = null;
            Show(pkg, null);
            Changed?.Invoke(this, new TemplateEditEventArgs { Entry = null, ListChanged = true });
        });
        delete.Foreground = DangerBrush;
        delete.HorizontalAlignment = HorizontalAlignment.Left;
        Row(g, "", delete);

        return Group("Remove", g);
    }
}
