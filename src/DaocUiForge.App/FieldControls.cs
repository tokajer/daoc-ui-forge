using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using DaocUiForge.Core.Render;
using SkiaSharp;
using static DaocUiForge.Core.Localization.Strings;

namespace DaocUiForge.App;

/// <summary>
/// The building blocks the panels on the right are made of: a group box, a
/// labelled row, a text field that reports only real changes, a colour row.
/// They correspond to the small helpers around <c>renderInspector</c> in the
/// HTML original (<c>field</c>, <c>colorRow</c>, the <c>.grp</c>/<c>.rows</c>
/// markup).
///
/// <para>Shared by <see cref="PropertyEditor"/> and
/// <see cref="TemplateEditor"/>: an element and a template are edited in the
/// same shapes, and the two panels sitting side by side must not drift apart in
/// how a value is written or when a change counts as one.</para>
/// </summary>
public static class FieldControls
{
    public static readonly IBrush Dim = Palette.Dim;
    public static readonly IBrush Faint = Palette.Faint;
    public static readonly IBrush Warn = Palette.Gold;
    public static readonly IBrush Good = Palette.Good;
    public static readonly IBrush HeadBrush = Palette.AccentText;
    public static readonly IBrush GroupBrush = Palette.Raised;
    public static readonly IBrush DangerBrush = Palette.Danger;

    /// <summary>
    /// Squares behind an image, so a transparent sprite reads as transparent
    /// rather than as black on black. The original's
    /// <c>repeating-conic-gradient</c>, done with what Avalonia has.
    /// </summary>
    public static readonly IBrush Checkerboard = MakeCheckerboard();

    private static IBrush MakeCheckerboard()
    {
        // Drawn with Skia rather than by poking at the pixels: the App is
        // compiled without /unsafe, and SkiaImage already knows the way over.
        using var tile = new SKBitmap(16, 16);
        using (var c = new SKCanvas(tile))
        {
            c.Clear(new SKColor(0x16, 0x16, 0x16));
            using var light = new SKPaint { Color = new SKColor(0x20, 0x20, 0x20) };
            c.DrawRect(8, 0, 8, 8, light);
            c.DrawRect(0, 8, 8, 8, light);
        }

        return new ImageBrush(SkiaImage.ToAvalonia(tile))
        {
            TileMode = TileMode.Tile,
            Stretch = Stretch.None,
            DestinationRect = new RelativeRect(0, 0, 16, 16, RelativeUnit.Absolute),
        };
    }

    // -----------------------------------------------------------------
    // Layout
    // -----------------------------------------------------------------

    public static Grid NewRows() => new() { ColumnDefinitions = new ColumnDefinitions("2*,3*") };

    /// <summary>A cell of the grid, with a line below it.</summary>
    private static Border Cell(Control content, bool label = false) => new()
    {
        Classes = { "cell" },
        BorderBrush = Palette.Outline,
        BorderThickness = new Thickness(0, 0, label ? 1 : 0, 1),
        MinHeight = 26,
        Child = content,
    };

    private static void Add(Grid g, Control cell, int column, int span = 1)
    {
        Grid.SetRow(cell, g.RowDefinitions.Count - 1);
        Grid.SetColumn(cell, column);
        Grid.SetColumnSpan(cell, span);
        g.Children.Add(cell);
    }

    /// <summary>The groups opened or folded by a click on their title. They stay so for every element.</summary>
    private static readonly Dictionary<string, bool> Opened = new();

    /// <summary>A section of the grid: a line with the title, and the rows below it.</summary>
    /// <param name="id">What a folded group is remembered by, where the title is a name.</param>
    public static Control Group(string title, Grid rows, string? id = null, bool open = true)
    {
        id ??= title;
        rows.IsVisible = Opened.GetValueOrDefault(id, open);

        var arrow = new PathIcon
        {
            Data = Geometry.Parse("M7.41,8.58L12,13.17L16.59,8.58L18,10L12,16L6,10L7.41,8.58Z"),
            Width = 12, Height = 12, Foreground = Faint, Margin = new Thickness(0, 0, 6, 0),
            RenderTransform = rows.IsVisible ? null : new RotateTransform(-90),
        };
        DockPanel.SetDock(arrow, Dock.Left);
        var head = new Border
        {
            Background = GroupBrush,
            BorderBrush = Palette.Outline,
            BorderThickness = new Thickness(0, 0, 0, 1),
            Padding = new Thickness(6, 5),
            Cursor = new Avalonia.Input.Cursor(Avalonia.Input.StandardCursorType.Hand),
            Child = new DockPanel
            {
                Children =
                {
                    arrow,
                    new TextBlock
                    {
                        Text = title,
                        Foreground = HeadBrush,
                        FontSize = 12,
                        TextTrimming = TextTrimming.CharacterEllipsis,
                    },
                },
            },
        };
        head.PointerPressed += (_, _) =>
        {
            rows.IsVisible = !rows.IsVisible;
            Opened[id] = rows.IsVisible;
            arrow.RenderTransform = rows.IsVisible ? null : new RotateTransform(-90);
        };

        return new StackPanel { Children = { head, rows } };
    }

    /// <summary>What is shown on the left, what can be done with it on the right.</summary>
    public static Control Head(Control tag, params Button[] actions)
    {
        var bar = new WrapPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        bar.Children.AddRange(actions);
        DockPanel.SetDock(tag, Dock.Left);
        tag.VerticalAlignment = VerticalAlignment.Center;
        return new DockPanel { Margin = new Thickness(6), Children = { tag, bar } };
    }

    /// <summary>A flat button with a symbol, as above the lists on the left.</summary>
    public static Button ToolAction(string icon, string label, string tip, Action onClick)
    {
        var b = new Button { Classes = { "tool", "small" }, Content = label };
        if (Application.Current!.TryFindResource(icon, out var symbol)) b.Tag = symbol;
        ToolTip.SetTip(b, tip);
        b.Click += (_, _) => onClick();
        return b;
    }

    public static void Row(Grid g, string label, Control control)
    {
        g.RowDefinitions.Add(new RowDefinition(GridLength.Auto));

        var text = new TextBlock
        {
            Text = label,
            Foreground = Dim,
            FontSize = 12,
            TextTrimming = TextTrimming.CharacterEllipsis,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(8, 2),
        };
        ToolTip.SetTip(text, label);
        Add(g, Cell(text, label: true), 0);

        // A field fills its cell, anything else keeps off the lines.
        if (control is not (TextBox or DockPanel)) control.Margin = new Thickness(6, 2);
        // Its template holds the box in a 32 px high part.
        if (control is CheckBox) control.Margin = new Thickness(6, -3);
        Add(g, Cell(control), 1);
    }

    public static void Wide(Grid g, Control control)
    {
        g.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
        if (control.Margin == default && control is not TextBox) control.Margin = new Thickness(6, 4);
        Add(g, control, 0, 2);
    }

    /// <summary>A dim note under a field: a sample value, a warning, a description.</summary>
    public static void Note(Grid g, string text, IBrush brush)
    {
        g.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
        Add(g, Cell(new TextBlock
        {
            Text = text,
            Foreground = brush,
            FontSize = 11,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(8, 3),
        }), 0, 2);
    }

    // -----------------------------------------------------------------
    // Fields
    // -----------------------------------------------------------------

    /// <summary>
    /// While a field reports a letter: the visit it was typed in, from entering the field to
    /// leaving it. Undo takes back a visit as a whole.
    /// </summary>
    public static object? Typing { get; private set; }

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
    ///
    /// <para>The undo of the box itself is off: Ctrl+Z belongs to the undo of the package,
    /// which would otherwise record the undone letters as another edit.</para>
    /// </summary>
    public static TextBox Field(string value, Action<string> onInput)
    {
        var box = new TextBox { Text = value, FontSize = 12, Padding = new Thickness(6, 3), IsUndoEnabled = false };

        object visit = new();
        box.LostFocus += (_, _) => visit = new object();

        string last = value;
        box.TextChanged += (_, _) =>
        {
            string now = box.Text ?? "";
            if (now == last) return;
            last = now;
            Typing = box.IsFocused ? visit : null;
            onInput(now);
            Typing = null;
        };
        return box;
    }

    /// <summary>
    /// A numeric field. Mirrors the original's <c>num(v)</c>: whatever cannot
    /// be read counts as 0, so a half-typed "-" does not throw.
    /// </summary>
    public static TextBox NumField(string value, Action<double> onInput) =>
        Field(value, s => onInput(RenderMath.Num(s)));

    public static Button Action(string label, string tip, Action onClick)
    {
        var b = new Button { Content = label, FontSize = 11, Padding = new Thickness(7, 3) };
        ToolTip.SetTip(b, tip);
        b.Click += (_, _) => onClick();
        return b;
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
    ///
    /// <para>Where the four values live is the caller's business — an element
    /// keeps them under &lt;Color&gt;, a template field is the block
    /// itself.</para>
    /// </summary>
    /// <param name="alpha">
    /// Whether the opacity field belongs on the row. Off for a colour that has
    /// no opacity to give — the stage behind the preview, say. A box that
    /// cannot change anything is worse than no box.
    /// </param>
    public static Control ColorRow(Func<SKColor> get, Action<SKColor> set, bool alpha = true)
    {
        var swatch = new Border
        {
            Width = 26,
            BorderThickness = new Thickness(1),
            BorderBrush = Palette.Outline,
            CornerRadius = new CornerRadius(4),
            Margin = new Thickness(0, 0, 6, 0),
        };

        void Paint(SKColor c) =>
            swatch.Background = new SolidColorBrush(Color.FromArgb(c.Alpha, c.Red, c.Green, c.Blue));

        void Push(SKColor c)
        {
            set(c);
            Paint(c);
        }

        var start = get();
        Paint(start);

        // Through Field, so a repeated value is not an edit — otherwise the
        // first build would write a colour into elements that had none.
        var hex = Field($"#{start.Red:x2}{start.Green:x2}{start.Blue:x2}", text =>
        {
            string v = text.Trim().TrimStart('#');
            // The short form #abc is expanded, as in the original.
            if (v.Length == 3) v = string.Concat(v.Select(c => $"{c}{c}"));
            if (v.Length != 6 || !v.All(Uri.IsHexDigit)) return;   // half-typed: wait

            Push(new SKColor(
                Convert.ToByte(v[..2], 16), Convert.ToByte(v.Substring(2, 2), 16),
                Convert.ToByte(v.Substring(4, 2), 16), get().Alpha));
        });
        hex.Width = 70;
        ToolTip.SetTip(hex, T("Hex value, e.g. #c8a04a"));

        var panel = new StackPanel { Orientation = Orientation.Horizontal };
        panel.Children.Add(swatch);
        panel.Children.Add(hex);

        if (!alpha) return panel;

        var opacity = Field(start.Alpha.ToString(CultureInfo.InvariantCulture), text =>
        {
            var c = get();
            Push(c.WithAlpha((byte)Math.Clamp((int)RenderMath.Num(text, 255), 0, 255)));
        });
        opacity.Width = 44;
        opacity.Margin = new Thickness(6, 0, 0, 0);
        ToolTip.SetTip(opacity, T("Opacity (0–255)"));

        panel.Children.Add(opacity);
        return panel;
    }
}
