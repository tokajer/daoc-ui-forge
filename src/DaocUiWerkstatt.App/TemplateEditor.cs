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
using static DaocUiWerkstatt.Core.Localization.Strings;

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
    private RenderContext? _ctx;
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

    /// <summary>
    /// Rebuild the whole panel for this template. The context rather than the
    /// package, because the preview draws through its texture cache: a texture
    /// already decoded for the window is not decoded a second time.
    /// </summary>
    public void Show(RenderContext? ctx, TemplateEntry? entry)
    {
        _ctx = ctx;
        _pkg = ctx?.Package;
        _entry = entry;

        var stack = new StackPanel { Spacing = 8 };

        if (ctx is null || entry is null)
        {
            stack.Children.Add(new TextBlock
            {
                Text = T("Pick a template on the left."),
                Foreground = Dim,
                FontSize = 12,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(4, 6, 4, 6),
            });
        }
        else
        {
            var pkg = ctx.Package;
            stack.Children.Add(TypeTag(entry));
            stack.Children.Add(PreviewGroup(ctx, entry));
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
            Text = T("{0} · template", t.ShortType),
            Foreground = Brush.Parse("#d8c9a4"),
            FontSize = 12,
        },
    };

    /// <summary>
    /// What the template looks like. The HTML original has nothing of the kind:
    /// its template pane is fields and nothing else, so the only way to see what
    /// a name means there is to find a window that uses it.
    ///
    /// <para>The picture is not rebuilt while a field is typed into, for the
    /// same reason the fields are not (the focus would leave the box). It
    /// refreshes when the panel does.</para>
    /// </summary>
    private Control PreviewGroup(RenderContext ctx, TemplateEntry t)
    {
        var g = NewRows();

        var plan = TemplatePreview.Plan(ctx.Package, t.Node);
        using var bmp = TemplatePreview.Render(ctx.Textures, plan);

        if (bmp is null)
        {
            Wide(g, new TextBlock
            {
                Text = plan.Shape == TemplateShape.None
                    ? T("This template carries no texture of its own, and nothing it names draws one either. There is nothing to show.")
                    : T("Nothing was drawn. The texture is missing from the package or cannot be read; a path into the game folder (atlantis/…) is correct but only readable with the game installed."),
                Foreground = plan.Shape == TemplateShape.None ? Faint : Warn,
                FontSize = 11.5,
                TextWrapping = TextWrapping.Wrap,
            });
            Wide(g, TextureButton());
            return Group(T("Preview"), g);
        }

        // Most templates are small: a 16 px icon at its own size says nothing.
        // Magnify while the picture still fits a 240 x 120 box, which is the
        // shape of the pane rather than a square - a status bar is 100 x 3 and
        // would never grow under one bound for both sides. Whole-number steps
        // and nearest neighbour, so the enlargement adds no pixel the texture
        // does not have.
        int zoom = 1;
        while (zoom < 4
               && bmp.Width * (zoom + 1) <= 240
               && bmp.Height * (zoom + 1) <= 120) zoom++;

        Row(g, T("Size"), new TextBlock
        {
            Text = T("{0} × {1} pixels", bmp.Width, bmp.Height)
                   + (zoom > 1 ? T(", shown at {0}×", zoom) : ""),
            Foreground = Dim,
            FontSize = 11.5,
            VerticalAlignment = VerticalAlignment.Center,
        });

        Row(g, T("Drawn as"), new TextBlock
        {
            Text = ShapeName(plan.Shape),
            Foreground = Dim,
            FontSize = 11.5,
            TextWrapping = TextWrapping.Wrap,
            VerticalAlignment = VerticalAlignment.Center,
        });

        // Said rather than hidden: a status bar shows its foreground bar here,
        // and mistaking that for the template itself would be a trap.
        if (plan.Through.Length > 0)
            Row(g, T("Through"), new TextBlock
            {
                Text = T("<{0}> · {1}", plan.Through, Xml.NameOf(plan.Node)),
                Foreground = Faint,
                FontSize = 11.5,
                TextWrapping = TextWrapping.Wrap,
                VerticalAlignment = VerticalAlignment.Center,
            });

        Wide(g, ImageBox(bmp, zoom));
        Wide(g, TextureButton());
        return Group(T("Preview"), g);
    }

    /// <summary>
    /// DAoCEd's "Textureinstellungen" button: the coordinates on the texture
    /// instead of as numbers. Disabled when the template points into no texture
    /// of its own — there is then nothing to drag, and the picture above comes
    /// from another template (the "Through" row says which).
    /// </summary>
    private Control TextureButton()
    {
        var button = new Button
        {
            Content = T("Texture editor…"),
            FontSize = 11,
            Padding = new Thickness(8, 3),
            Margin = new Thickness(0, 6, 0, 0),
            HorizontalAlignment = HorizontalAlignment.Left,
        };

        bool has = _entry is not null && TextureCoordinates.Of(_entry.Node).Count > 0;
        button.IsEnabled = has;
        ToolTip.SetTip(button, has
            ? T("Drag the pieces this template takes out of its texture")
            : T("This template names no texture coordinates of its own."));

        button.Click += async (_, _) =>
        {
            if (_ctx is null || _entry is null) return;
            if (TopLevel.GetTopLevel(this) is not Window owner) return;

            if (!await TextureCoordinateDialog.EditAsync(owner, _ctx, _entry.Node)) return;

            Edited();
            Show(_ctx, _entry);   // the numbers in the fields moved with it
        };

        return button;
    }

    private static string ShapeName(TemplateShape shape) => shape switch
    {
        TemplateShape.Area => T("one slice of a texture"),
        TemplateShape.HResize => T("left · repeat · right, stretchable across"),
        TemplateShape.VResize => T("top · repeat · bottom, stretchable down"),
        TemplateShape.FullResize => T("nine fields, corners fixed and the rest tiled"),
        TemplateShape.IconSheet => T("a sprite sheet, at its full level"),
        _ => "nothing",
    };

    /// <summary>
    /// The picture over a checkerboard, so a transparent sprite reads as
    /// transparent. Scrollable, because a template may be 659 px wide
    /// (<c>g_rp_chart</c> in the reference package) and scaling it to fit would
    /// defeat the point of looking at it.
    /// </summary>
    private static Control ImageBox(SKBitmap bmp, int zoom)
    {
        var image = new Image
        {
            Source = SkiaImage.ToAvalonia(bmp),
            Width = bmp.Width * zoom,
            Height = bmp.Height * zoom,
            HorizontalAlignment = HorizontalAlignment.Left,
        };
        Avalonia.Media.RenderOptions.SetBitmapInterpolationMode(
            image, Avalonia.Media.Imaging.BitmapInterpolationMode.None);

        return new Border
        {
            BorderBrush = Brush.Parse("#3a332a"),
            BorderThickness = new Thickness(1),
            Background = Checkerboard,
            MaxHeight = 260,
            Margin = new Thickness(0, 4, 0, 0),
            Child = new ScrollViewer
            {
                HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto,
                VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto,
                Content = image,
            },
        };
    }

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
        Row(g, T("Name"), new TextBlock
        {
            Text = t.Name,
            Foreground = Brush.Parse("#d8c9a4"),
            FontSize = 12,
            VerticalAlignment = VerticalAlignment.Center,
        });

        foreach (var field in TemplateCatalog.Fields(t.Node))
            AddField(g, field);

        return Group(T("Properties"), g);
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
            Content = T("{0} field{1} …", rows.Count, (rows.Count == 1 ? "" : "s")),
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
            Content = T("Apply XML"),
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
                status.Text = T("The XML is broken: ") + ex.Message;
                status.IsVisible = true;
            }
        };

        Wide(g, apply);
        Wide(g, status);

        return Group(T("XML of this template"), g);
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
                Text = T("No window uses this template."),
                Foreground = Faint,
                FontSize = 11.5,
                TextWrapping = TextWrapping.Wrap,
            });
            return Group(T("Used in no window"), g);
        }

        var wrap = new WrapPanel { Orientation = Orientation.Horizontal };
        foreach (var win in used)
        {
            var b = Action(win.Id, T("Show this window"), () => WindowRequested?.Invoke(this, win));
            b.Margin = new Thickness(0, 0, 4, 4);
            wrap.Children.Add(b);
        }
        Wide(g, wrap);

        return Group(T("Used in {0} window{1}", used.Count, (used.Count == 1 ? "" : "s")), g);
    }

    private Control DeleteGroup(Package pkg, TemplateEntry t)
    {
        var g = NewRows();

        var delete = Action(T("Delete template"), T("Remove the template from the package"), async () =>
        {
            if (Confirm is not null && !await Confirm(
                    T("Delete the template “{0}”? Every element using it then draws nothing.", t.Name))) return;

            // Delete marks the file itself, before the node leaves the tree —
            // afterwards there is no way back to the file it came from.
            TemplateCatalog.Delete(pkg, t);

            _entry = null;
            Show(_ctx, null);
            Changed?.Invoke(this, new TemplateEditEventArgs { Entry = null, ListChanged = true });
        });
        delete.Foreground = DangerBrush;
        delete.HorizontalAlignment = HorizontalAlignment.Left;
        Row(g, "", delete);

        return Group(T("Remove"), g);
    }
}
