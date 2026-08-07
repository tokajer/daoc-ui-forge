using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using DaocUiForge.Core.Editing;
using DaocUiForge.Core.Render;
using static DaocUiForge.App.FieldControls;
using static DaocUiForge.Core.Localization.Strings;

namespace DaocUiForge.App;

/// <summary>
/// The font pane's right-hand side: which TTF a font name stands for, the font
/// size it declares, the line advance that follows from it, and a line of text
/// drawn through the very same <see cref="FontProvider"/> the windows are drawn
/// with.
///
/// <para>Neither the HTML original nor DAoCEd has this. The original loads the
/// fonts and never lists them; DAoCEd's font action writes a JPEG to its working
/// directory and has nothing to do with the package's declarations. And
/// &lt;Height&gt; is the field of this format most often read wrong (SKILL §4) —
/// a panel that shows both numbers beside each other is the shortest way to stop
/// making that mistake.</para>
/// </summary>
public sealed class FontView : UserControl
{
    private const string SampleText = FontPreview.SampleText;

    /// <summary>"Change…" was used. The host owns the dialog and does the work.</summary>
    public event EventHandler<FontEntry>? EditRequested;

    public event EventHandler<FontEntry>? DeleteRequested;

    /// <summary>A "used by" button was pressed — go to that window.</summary>
    public event EventHandler<string>? SampleRequested;

    public FontView()
    {
        Show(null, null);
    }

    /// <summary>Rebuild the whole panel for this font.</summary>
    public void Show(RenderContext? ctx, FontEntry? entry)
    {
        var stack = new StackPanel { Spacing = 8 };

        if (ctx is null || entry is null)
        {
            stack.Children.Add(new TextBlock
            {
                Text = T("Pick a font on the left."),
                Foreground = Dim,
                FontSize = 12,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(4, 6, 4, 6),
            });
        }
        else
        {
            stack.Children.Add(TypeTag());
            stack.Children.Add(Toolbar(entry));
            stack.Children.Add(FileGroup(ctx, entry));
            stack.Children.Add(SizeGroup(entry));
            stack.Children.Add(PreviewGroup(ctx, entry));
        }

        Content = new ScrollViewer
        {
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Content = stack,
        };
    }

    private static Control TypeTag() => new Border
    {
        Background = Brush.Parse("#2b2620"),
        Padding = new Thickness(8, 4),
        CornerRadius = new CornerRadius(3),
        HorizontalAlignment = HorizontalAlignment.Left,
        Child = new TextBlock
        {
            Text = T("TTF font"),
            Foreground = Brush.Parse("#d8c9a4"),
            FontSize = 12,
        },
    };

    private Control Toolbar(FontEntry entry)
    {
        var bar = new WrapPanel { Orientation = Orientation.Horizontal };

        var change = new Button { Content = T("Change…"), FontSize = 11, Padding = new Thickness(7, 3) };
        ToolTip.SetTip(change, T("Rename it, repoint it, or change the font size"));
        change.Click += (_, _) => EditRequested?.Invoke(this, entry);

        var delete = new Button
        {
            Content = T("Delete"),
            FontSize = 11,
            Padding = new Thickness(7, 3),
            Foreground = DangerBrush,
        };
        ToolTip.SetTip(delete, T("Remove the declaration from the package"));
        delete.Click += (_, _) => DeleteRequested?.Invoke(this, entry);

        bar.Children.Add(change);
        bar.Children.Add(delete);
        foreach (var child in bar.Children) child.Margin = new Thickness(0, 0, 4, 4);
        return bar;
    }

    private static Control FileGroup(RenderContext ctx, FontEntry entry)
    {
        var g = NewRows();

        Row(g, T("File"), new TextBlock
        {
            Text = entry.File.Length > 0 ? entry.File : "—",
            Foreground = Faint,
            FontSize = 11,
            TextWrapping = TextWrapping.Wrap,
            VerticalAlignment = VerticalAlignment.Center,
        });

        bool reachable = FontCatalog.FileReachable(ctx.Package, entry.File);
        if (!reachable)
            Note(g, T("The TTF is not in the package or the game folder. Text in this font is drawn with a system face, and multi-line text is spaced by a guessed line height — so it will not match the game."), Warn);

        Row(g, T("Used"), new TextBlock
        {
            Text = entry.Uses == 0
                ? T("by nothing in this package")
                : T("{0} time{1}", entry.Uses, (entry.Uses == 1 ? "" : "s")),
            Foreground = entry.Uses == 0 ? Warn : Dim,
            FontSize = 11.5,
            VerticalAlignment = VerticalAlignment.Center,
        });

        return Group(entry.Name, g);
    }

    /// <summary>
    /// The two numbers, and which is which. This is the whole reason the panel
    /// exists — see the class comment.
    /// </summary>
    private static Control SizeGroup(FontEntry entry)
    {
        var g = NewRows();

        Row(g, T("Font size"), new TextBlock
        {
            Text = T("{0:0.#} px  (the <Height> in the XML)", entry.Height),
            Foreground = Dim,
            FontSize = 11.5,
            VerticalAlignment = VerticalAlignment.Center,
        });

        Row(g, T("Line advance"), new TextBlock
        {
            Text = T("{0:0.#} px", entry.LinePx),
            Foreground = Dim,
            FontSize = 11.5,
            VerticalAlignment = VerticalAlignment.Center,
        });

        Row(g, T("TTF metrics"), new TextBlock
        {
            Text = entry.Resolved
                ? T("{0:0.###} em per line", entry.LineHeightEm)
                : T("unreadable — {0} em assumed", FontProvider.DefaultLineHeightEm),
            Foreground = entry.Resolved ? Faint : Warn,
            FontSize = 11.5,
            VerticalAlignment = VerticalAlignment.Center,
        });

        Note(g, T("<Height> is the font size, not the line height: it is the pixel size the client hands the rasteriser, and the line advance follows from what the TTF says a line is worth. Reading it the other way draws everything about a quarter too small."), Faint);

        return Group(T("Size"), g);
    }

    /// <summary>
    /// A line of text through the drawing layer's own font provider, so what is
    /// shown here is what a label in that font will look like.
    /// </summary>
    private Control PreviewGroup(RenderContext ctx, FontEntry entry)
    {
        var g = NewRows();

        var bmp = Draw(ctx, entry);
        if (bmp is null)
        {
            Wide(g, new TextBlock
            {
                Text = T("Nothing to draw."),
                Foreground = Faint,
                FontSize = 11.5,
            });
            return Group(T("Preview"), g);
        }

        using (bmp)
        {
            var image = new Image
            {
                Source = SkiaImage.ToAvalonia(bmp),
                Width = bmp.Width,
                Height = bmp.Height,
                HorizontalAlignment = HorizontalAlignment.Left,
            };
            Avalonia.Media.RenderOptions.SetBitmapInterpolationMode(image, BitmapInterpolationMode.None);

            Wide(g, new Border
            {
                Background = Brush.Parse("#141110"),
                BorderBrush = Brush.Parse("#3a332a"),
                BorderThickness = new Thickness(1),
                Margin = new Thickness(0, 4, 0, 0),
                Child = new ScrollViewer
                {
                    HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
                    VerticalScrollBarVisibility = ScrollBarVisibility.Disabled,
                    Content = image,
                },
            });
        }

        var sample = Action(T("Show a window using it"), T("Go to a window that names this font"),
            () => SampleRequested?.Invoke(this, entry.Name));
        sample.HorizontalAlignment = HorizontalAlignment.Left;
        sample.IsEnabled = entry.Uses > 0;
        Row(g, "", sample);

        return Group(T("Preview"), g);
    }

    /// <summary>
    /// The sample line, through the drawing layer's own route
    /// (<see cref="FontPreview"/>) — the same code path a label takes, shadow
    /// and half-leading included. The caller owns the bitmap.
    /// </summary>
    private static SkiaSharp.SKBitmap? Draw(RenderContext ctx, FontEntry entry) =>
        FontPreview.Draw(ctx, entry.Name, SampleText);
}
