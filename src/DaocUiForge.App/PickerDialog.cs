using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Layout;
using Avalonia.Media;
using DaocUiForge.Core.Editing;
using DaocUiForge.Core.Model;
using DaocUiForge.Core.Render;
using SkiaSharp;
using static DaocUiForge.Core.Localization.Strings;

namespace DaocUiForge.App;

/// <summary>
/// The filterable list behind the "…" buttons of the property editor. Ported
/// from <c>pickFrom</c> of the HTML original (line 2187).
///
/// <para><b>Why a list and not a drop-down.</b> A real package brings around a
/// thousand templates and the reference data some five hundred adapters. A
/// combo box is unusable at that size; a filter box is not.</para>
///
/// <para>The original caps the display at 400 entries to keep the DOM small.
/// Avalonia's <see cref="ListBox"/> virtualises, so the cap is unnecessary
/// here — and a cap that silently hides matches is worse than a long list.</para>
///
/// <para><b>Templates show what they look like</b> (<see cref="ForTemplates"/>).
/// Picking one out of a thousand names is guesswork otherwise: the names are
/// the package author's and say nothing to anyone else. The picture comes from
/// <see cref="TemplatePreview"/>, which is what the template pane draws
/// through, so a template cannot look like one thing there and another
/// here.</para>
/// </summary>
public sealed class PickerDialog : Window
{
    private readonly IReadOnlyList<Choice> _items;
    private readonly ListBox _list;
    private readonly TextBox _filter;

    /// <summary>
    /// Draws the row under the cursor, or null when this list has nothing to
    /// show (adapters, events, fonts). The dialog owns the bitmap it hands back.
    /// </summary>
    private readonly Func<Choice, (SKBitmap? Image, string Note)>? _preview;

    private readonly Border? _previewBox;
    private readonly TextBlock? _previewNote;

    /// <summary>The value that was picked, or null when cancelled.</summary>
    private string? _result;

    private PickerDialog(string title, IReadOnlyList<Choice> items, string? current,
        Func<Choice, (SKBitmap?, string)>? preview)
    {
        // A value the list does not know stays on offer, or the choice would start on "none".
        bool known = string.IsNullOrEmpty(current)
            || items.Any(c => string.Equals(c.Value, current, StringComparison.OrdinalIgnoreCase));
        _items = known ? items : items.Prepend(new Choice(current!, current!)).ToList();
        _preview = preview;

        Title = title;
        Width = preview is null ? 460 : 560;
        Height = 560;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;

        _filter = new TextBox { Watermark = T("Filter…"), Margin = new Avalonia.Thickness(0, 0, 0, 6) };
        _filter.TextChanged += (_, _) => Fill();

        _list = new ListBox
        {
            ItemTemplate = new FuncDataTemplate<Choice>((c, _) => Row(c), true),
        };
        _list.DoubleTapped += (_, _) => Accept();

        var cancel = new Button { Content = T("Cancel"), IsCancel = true, HorizontalAlignment = HorizontalAlignment.Right };
        cancel.Click += (_, _) => Close();

        var ok = new Button { Classes = { "accent" }, Content = T("Choose"), Margin = new Avalonia.Thickness(0, 0, 6, 0) };
        ok.Click += (_, _) => Accept();

        var foot = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Avalonia.Thickness(0, 6, 0, 0),
            Children = { ok, cancel },
        };

        var root = new DockPanel { Margin = new Avalonia.Thickness(10) };
        DockPanel.SetDock(_filter, Dock.Top);
        DockPanel.SetDock(foot, Dock.Bottom);
        root.Children.Add(_filter);
        root.Children.Add(foot);

        if (preview is not null)
        {
            _previewNote = new TextBlock
            {
                Foreground = Palette.Dim,
                FontSize = 11,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Avalonia.Thickness(0, 4, 0, 0),
            };

            _previewBox = new Border
            {
                BorderBrush = Palette.Outline,
                BorderThickness = new Avalonia.Thickness(1),
                Background = FieldControls.Checkerboard,
                Height = 130,
            };

            // Above the list rather than beside it: a row is a name and the
            // list is the point of the dialog, so the width belongs to it.
            var head = new StackPanel { Margin = new Avalonia.Thickness(0, 0, 0, 8) };
            head.Children.Add(_previewBox);
            head.Children.Add(_previewNote);
            DockPanel.SetDock(head, Dock.Top);
            root.Children.Add(head);

            _list.SelectionChanged += (_, _) => ShowPreview();
        }

        root.Children.Add(_list);
        Content = root;

        Fill();

        // Preselect what is set, so the list opens where the user already is.
        if (current is not null)
        {
            var hit = _list.ItemsSource?.Cast<Choice>()
                .FirstOrDefault(c => string.Equals(c.Value, current, StringComparison.OrdinalIgnoreCase));
            if (hit is { Value.Length: > 0 } h) _list.SelectedItem = h;
        }

        ShowPreview();
        Opened += (_, _) => _filter.Focus();
    }

    /// <summary>One row: the name, and the hint dimmed behind it.</summary>
    private static Control Row(Choice c) => new StackPanel
    {
        Orientation = Orientation.Horizontal,
        Spacing = 8,
        Children =
        {
            new TextBlock { Text = c.Label },
            new TextBlock
            {
                Text = c.Hint,
                Foreground = Palette.Faint,
                FontSize = 11,
                VerticalAlignment = VerticalAlignment.Center,
            },
        },
    };

    private void Fill()
    {
        var shown = ChoiceList.Filter(_items, _filter.Text).ToList();
        _list.ItemsSource = shown;
        if (shown.Count > 0 && _list.SelectedItem is null) _list.SelectedIndex = 0;
    }

    /// <summary>Draw the row under the cursor into the box at the top.</summary>
    private void ShowPreview()
    {
        if (_preview is null || _previewBox is null || _previewNote is null) return;

        if (_list.SelectedItem is not Choice c || c.Value.Length == 0)
        {
            _previewBox.Child = null;
            _previewNote.Text = "";
            return;
        }

        var (bmp, note) = _preview(c);
        _previewNote.Text = note;

        if (bmp is null)
        {
            _previewBox.Child = null;
            return;
        }

        using (bmp)
        {
            // Whole-number steps and nearest neighbour, as on the template
            // pane: an enlargement must add no pixel the texture does not have.
            int zoom = 1;
            while (zoom < 4 && bmp.Width * (zoom + 1) <= 500 && bmp.Height * (zoom + 1) <= 120) zoom++;

            var image = new Image
            {
                Source = SkiaImage.ToAvalonia(bmp),
                Width = bmp.Width * zoom,
                Height = bmp.Height * zoom,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Top,
            };
            Avalonia.Media.RenderOptions.SetBitmapInterpolationMode(
                image, Avalonia.Media.Imaging.BitmapInterpolationMode.None);

            _previewBox.Child = new ScrollViewer
            {
                HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto,
                VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto,
                Content = image,
            };
        }
    }

    private void Accept()
    {
        if (_list.SelectedItem is Choice c) _result = c.Value;
        Close();
    }

    /// <summary>
    /// Show the list and wait for a pick. Returns null when the user
    /// cancelled — which is not the same as picking the empty entry, and the
    /// caller has to tell those apart.
    /// </summary>
    public static async Task<string?> PickAsync(
        Window owner, string title, IReadOnlyList<Choice> items, string? current,
        Func<Choice, (SKBitmap?, string)>? preview = null)
    {
        var dlg = new PickerDialog(title, items, current, preview);
        await dlg.ShowDialog(owner);
        return dlg._result;
    }

    /// <summary>
    /// The picker for template names, with a picture of the row under the
    /// cursor. The one place a name and its appearance meet.
    /// </summary>
    public static Task<string?> ForTemplates(
        Window owner, string title, RenderContext ctx, string? current) =>
        PickAsync(owner, title, ChoiceList.Templates(ctx.Package), current,
            c => TemplateShot(ctx, c.Value));

    /// <summary>
    /// Draw one template by name, and say what came of it. "none" is a real
    /// answer in this format ("deliberately invisible"), not a failure, so it
    /// gets a sentence of its own rather than the missing-texture one.
    /// </summary>
    private static (SKBitmap?, string) TemplateShot(RenderContext ctx, string name)
    {
        if (string.Equals(name, "none", StringComparison.OrdinalIgnoreCase))
            return (null, T("none — the element stays invisible on purpose."));

        if (Core.Ingest.PackageLoader.FindTemplate(ctx.Package, name) is not { } tpl)
            return (null, T("No template of that name is in the package."));

        var plan = TemplatePreview.Plan(ctx.Package, tpl);
        var bmp = TemplatePreview.Render(ctx.Textures, plan);

        string note = bmp is not null
            ? T("{0} × {1} px", bmp.Width, bmp.Height)
              + (plan.Through.Length > 0 ? T(" · through <{0}> · {1}", plan.Through, Xml.NameOf(plan.Node)) : "")
            : plan.Shape == TemplateShape.None
                ? T("This template carries no texture of its own and nothing it names draws one.")
                : T("Nothing was drawn — the texture is missing, unreadable, or in the game folder.");

        return (bmp, note);
    }
}
