using Avalonia.Collections;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Layout;
using Avalonia.Media;
using DaocUiForge.Core.Editing;
using DaocUiForge.Core.Model;
using DaocUiForge.Core.Render;
using SkiaSharp;
using static DaocUiForge.Core.Localization.Strings;

namespace DaocUiForge.App;

/// <summary>What the picker shows of the row under the cursor.</summary>
public enum PickerPreview { None, Template, Event }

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
/// <para><b>Templates show what they look like</b>, and events the window they open.
/// Picking one out of a thousand names is guesswork otherwise: the names are
/// the package author's and say nothing to anyone else. The picture comes from
/// <see cref="TemplatePreview"/>, which is what the template pane draws
/// through, so a template cannot look like one thing there and another
/// here.</para>
///
/// <para>Choices with a <see cref="Choice.Group"/> stand under headings that fold.
/// Only the group of the current value starts open; a filter opens them all.</para>
/// </summary>
public sealed class PickerDialog : Window
{
    private sealed class Heading(string text, List<Choice> items)
    {
        public string Text => text;
        public List<Choice> Items => items;
        public bool Open { get; set; }
    }

    private readonly IReadOnlyList<Choice> _items;

    /// <summary>What the list shows: headings and choices.</summary>
    private AvaloniaList<object> _rows = new();

    private readonly string _openGroup;
    private readonly ListBox _list;
    private readonly TextBox _filter;

    /// <summary>
    /// Draws the row under the cursor, or null when this list has nothing to
    /// show (adapters, events, fonts). The dialog owns the bitmap it hands back.
    /// </summary>
    private readonly Func<Choice, (SKBitmap? Image, string Note)>? _preview;

    /// <summary>The preview stands beside the list and shrinks its picture to fit: whole windows.</summary>
    private readonly bool _beside;

    private readonly Border? _previewBox;
    private readonly TextBlock? _previewNote;

    /// <summary>The value that was picked, or null when cancelled.</summary>
    private string? _result;

    private PickerDialog(string title, IReadOnlyList<Choice> items, string? current,
        Func<Choice, (SKBitmap?, string)>? preview, bool beside)
    {
        // A value the list does not know stays on offer, or the choice would start on "none".
        bool known = string.IsNullOrEmpty(current)
            || items.Any(c => string.Equals(c.Value, current, StringComparison.OrdinalIgnoreCase));
        _items = known ? items : items.Prepend(new Choice(current!, current!)).ToList();
        _preview = preview;
        _beside = beside;

        Choice? hit = string.IsNullOrEmpty(current) ? null
            : _items.First(c => string.Equals(c.Value, current, StringComparison.OrdinalIgnoreCase));
        _openGroup = hit?.Group ?? "";

        Title = title;
        Width = beside ? 940 : preview is null ? 460 : 560;
        Height = beside ? 620 : 560;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;

        _filter = new TextBox { Watermark = T("Filter…"), Margin = new Avalonia.Thickness(0, 0, 0, 6) };
        _filter.TextChanged += (_, _) => Fill();

        _list = new ListBox
        {
            ItemTemplate = new FuncDataTemplate<object>((o, _) => o switch
            {
                Heading h => HeadingRow(h),
                Choice c => Row(c),
                _ => null,
            }),
        };
        ScrollViewer.SetHorizontalScrollBarVisibility(_list, ScrollBarVisibility.Disabled);
        _list.ContainerPrepared += (_, e) =>
        {
            // The arrow keys step over a heading.
            bool heading = _rows[e.Index] is Heading;
            e.Container.Focusable = !heading;
            if (heading) ((ListBoxItem)e.Container).Padding = new Avalonia.Thickness(0);
            else e.Container.ClearValue(PaddingProperty);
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
        root.Children.Add(foot);
        if (!beside) root.Children.Add(_filter);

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
                Background = beside ? Palette.Surface : FieldControls.Checkerboard,
            };

            // A template stands above the list, a whole window needs the room beside it.
            var head = new DockPanel
            {
                Margin = beside ? new Avalonia.Thickness(10, 0, 0, 0) : new Avalonia.Thickness(0, 0, 0, 8),
            };
            if (beside) head.Width = 440;
            else _previewBox.Height = 130;
            DockPanel.SetDock(_previewNote, Dock.Bottom);
            head.Children.Add(_previewNote);
            head.Children.Add(_previewBox);
            DockPanel.SetDock(head, beside ? Dock.Right : Dock.Top);
            root.Children.Add(head);

            _list.SelectionChanged += (_, _) => ShowPreview();
        }

        if (beside) root.Children.Add(_filter);
        root.Children.Add(_list);
        Content = root;

        Fill();

        // Preselect what is set, so the list opens where the user already is.
        if (hit is { } h) _list.SelectedItem = h;

        ShowPreview();
        Opened += (_, _) => _filter.Focus();
    }

    /// <summary>One row: the name, and the hint dimmed behind it.</summary>
    private static Control Row(Choice c)
    {
        var name = new TextBlock { Text = c.Label, Margin = new Avalonia.Thickness(c.Group.Length > 0 ? 14 : 0, 0, 8, 0) };
        DockPanel.SetDock(name, Dock.Left);
        return new DockPanel
        {
            Children =
            {
                name,
                new TextBlock
                {
                    Text = c.Hint,
                    Foreground = Palette.Faint,
                    FontSize = 11,
                    TextTrimming = TextTrimming.CharacterEllipsis,
                    VerticalAlignment = VerticalAlignment.Center,
                },
            },
        };
    }

    /// <summary>A heading; a click folds what stands under it.</summary>
    private Control HeadingRow(Heading h)
    {
        var arrow = new TextBlock { Text = h.Open ? "▾" : "▸", Width = 14, Foreground = Palette.Dim };
        var row = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Children =
            {
                arrow,
                new TextBlock { Text = h.Text, FontWeight = FontWeight.SemiBold },
                new TextBlock
                {
                    Text = h.Items.Count.ToString(System.Globalization.CultureInfo.InvariantCulture),
                    Margin = new Avalonia.Thickness(8, 0, 0, 0),
                    Foreground = Palette.Faint,
                    FontSize = 11,
                    VerticalAlignment = VerticalAlignment.Center,
                },
            },
        };
        var box = new Border { Background = Brushes.Transparent, Padding = new Avalonia.Thickness(8, 7), Child = row };
        box.PointerPressed += (_, e) =>
        {
            e.Handled = true;       // or the list selects the heading
            h.Open = !h.Open;
            arrow.Text = h.Open ? "▾" : "▸";
            int at = _rows.IndexOf(h) + 1;
            if (h.Open) _rows.InsertRange(at, h.Items.Cast<object>());
            else _rows.RemoveRange(at, h.Items.Count);
        };
        box.DoubleTapped += (_, e) => e.Handled = true;
        return box;
    }

    private void Fill()
    {
        bool filtered = !string.IsNullOrWhiteSpace(_filter.Text);
        var rows = new AvaloniaList<object>();
        foreach (var group in ChoiceList.Filter(_items, _filter.Text).GroupBy(c => c.Group))
        {
            var items = group.ToList();
            bool open = true;
            if (group.Key.Length > 0)
            {
                open = filtered || group.Key == _openGroup;
                rows.Add(new Heading(group.Key, items) { Open = open });
            }
            if (open) rows.AddRange(items.Cast<object>());
        }

        _rows = rows;
        _list.ItemsSource = rows;
        _list.SelectedItem = rows.FirstOrDefault(r => r is Choice);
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
            if (_beside)
            {
                _previewBox.Child = new Image
                {
                    Source = SkiaImage.ToAvalonia(bmp),
                    Stretch = Stretch.Uniform,
                    StretchDirection = StretchDirection.DownOnly,
                    Margin = new Avalonia.Thickness(8),
                };
                return;
            }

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
                HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Content = image,
            };
        }
    }

    private void Accept()
    {
        if (_list.SelectedItem is not Choice c) return;
        _result = c.Value;
        Close();
    }

    /// <summary>
    /// Show the list and wait for a pick. Returns null when the user
    /// cancelled — which is not the same as picking the empty entry, and the
    /// caller has to tell those apart.
    /// </summary>
    public static async Task<string?> PickAsync(
        Window owner, string title, IReadOnlyList<Choice> items, string? current,
        RenderContext? ctx = null, PickerPreview preview = PickerPreview.None)
    {
        // Drawing a window leaves its traces in the context, so not in the one of the main window.
        using var own = ctx is null || preview != PickerPreview.Event ? null : new RenderContext(ctx.Package,
            new Core.Render.RenderOptions { ShowEditorHints = false, MarkMissing = false }, ctx.Reference);

        Func<Choice, (SKBitmap?, string)>? shot = ctx is null ? null : preview switch
        {
            PickerPreview.Template => c => TemplateShot(ctx, c.Value),
            PickerPreview.Event => c => EventShot(own!, c),
            _ => null,
        };
        var dlg = new PickerDialog(title, items, current, shot, shot is not null && preview == PickerPreview.Event);
        await dlg.ShowDialog(owner);
        return dlg._result;
    }

    /// <summary>The window an event opens, and what the event does.</summary>
    private static (SKBitmap?, string) EventShot(RenderContext ctx, Choice c)
    {
        if (WindowEvents.Target(ctx.Package, c.Value) is not { } win)
            return (null, c.Hint + "\n" + T("This event opens no window."));

        using var drawn = WindowRenderer.Render(ctx, win);
        return (drawn.Bitmap.Copy(), c.Hint + "\n" + win.Id);
    }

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
