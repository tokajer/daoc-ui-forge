using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using DaocUiWerkstatt.Core.Editing;
using DaocUiWerkstatt.Core.Render;
using static DaocUiWerkstatt.App.FieldControls;
using static DaocUiWerkstatt.Core.Localization.Strings;

namespace DaocUiWerkstatt.App;

/// <summary>
/// The texture pane's right-hand side: the file behind a texture name, the
/// image itself at its own size, and a frame around every piece a template cuts
/// out of it. Ported from <c>renderTexInspector</c> of the HTML original
/// (line 2703).
///
/// <para>The frames are the point of the panel. A DAoC texture is an atlas of a
/// few hundred sprites, and the only way to see which part of it a template
/// means is to draw the rectangle on top — clicking one goes to that
/// template.</para>
/// </summary>
public sealed class TextureView : UserControl
{
    /// <summary>How many frames are drawn at most, as in the original.</summary>
    private const int MaxMarks = 120;

    private static readonly IBrush MarkFill = new SolidColorBrush(Color.FromArgb(26, 200, 160, 74));
    private static readonly IBrush MarkStroke = new SolidColorBrush(Color.FromArgb(191, 200, 160, 74));

    private RenderContext? _ctx;
    private TextureEntry? _entry;

    /// <summary>A frame was clicked — the host switches to that template.</summary>
    public event EventHandler<string>? TemplateRequested;

    /// <summary>
    /// "Change…" or "Delete" was used (DAoCEd's Ressourcen toolbar). The host
    /// owns the file picker and the confirmation, so it does the work; this only
    /// says which texture it is about. Null means the entry is gone.
    /// </summary>
    public event EventHandler<TextureEntry?>? EditRequested;

    public event EventHandler<TextureEntry>? DeleteRequested;

    public TextureView()
    {
        Show(null, null);
    }

    /// <summary>Rebuild the whole panel for this texture.</summary>
    public void Show(RenderContext? ctx, TextureEntry? entry)
    {
        _ctx = ctx;
        _entry = entry;

        var stack = new StackPanel { Spacing = 8 };

        if (ctx is null || entry is null)
        {
            stack.Children.Add(new TextBlock
            {
                Text = T("Pick a texture on the left."),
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
            stack.Children.Add(FileGroup(entry));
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
            Text = T("Texture"),
            Foreground = Brush.Parse("#d8c9a4"),
            FontSize = 12,
        },
    };

    /// <summary>
    /// DAoCEd's Ressourcen toolbar. "Hinzufügen" is the "+ Texture…" button of
    /// the main toolbar and is not repeated here.
    /// </summary>
    private Control Toolbar(TextureEntry entry)
    {
        var bar = new WrapPanel { Orientation = Orientation.Horizontal };

        var change = new Button { Content = T("Change…"), FontSize = 11, Padding = new Thickness(7, 3) };
        ToolTip.SetTip(change, T("Rename it, or point it at another file"));
        change.Click += (_, _) => EditRequested?.Invoke(this, entry);

        var delete = new Button
        {
            Content = T("Delete"),
            FontSize = 11,
            Padding = new Thickness(7, 3),
            Foreground = Brush.Parse("#e08a6a"),
        };
        ToolTip.SetTip(delete, T("Remove the declaration from the package"));
        delete.Click += (_, _) => DeleteRequested?.Invoke(this, entry);

        bar.Children.Add(change);
        bar.Children.Add(delete);
        foreach (var child in bar.Children) child.Margin = new Thickness(0, 0, 4, 4);
        return bar;
    }

    private static Control FileGroup(TextureEntry entry)
    {
        var g = NewRows();

        Row(g, T("File"), new TextBlock
        {
            Text = entry.Path.Length > 0 ? entry.Path : "—",
            Foreground = Faint,
            FontSize = 11,
            TextWrapping = TextWrapping.Wrap,
            VerticalAlignment = VerticalAlignment.Center,
        });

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

    private Control PreviewGroup(RenderContext ctx, TextureEntry entry)
    {
        var g = NewRows();

        // Through the cache, so a texture already decoded for the preview is
        // not decoded again — and so the bitmap must NOT be disposed here: it
        // belongs to the context. SkiaImage copies the pixels.
        var tex = ctx.Textures.Load(entry.Path.Length > 0 ? entry.Path : entry.Name);

        if (tex is null)
        {
            Wide(g, new TextBlock
            {
                Text = T("The texture could not be loaded — the file is missing from the package, or its format cannot be read. A path into the game folder (atlantis/…) is correct but only readable with the game installed."),
                Foreground = Warn,
                FontSize = 11.5,
                TextWrapping = TextWrapping.Wrap,
            });
            return Group(T("Preview"), g);
        }

        var marks = TextureCatalog.SlicesOf(ctx.Package, entry.Name);

        Row(g, T("Size"), new TextBlock
        {
            Text = T("{0} × {1} pixels", tex.Width, tex.Height),
            Foreground = Dim,
            FontSize = 11.5,
            VerticalAlignment = VerticalAlignment.Center,
        });

        Row(g, T("Slices"), new TextBlock
        {
            Text = marks.Count switch
            {
                0 => T("no template cuts a piece out of it"),
                1 => T("1 template cuts a piece out of it"),
                _ => T("{0} templates cut pieces out of it", marks.Count)
                     + (marks.Count > MaxMarks ? T(" ({0} framed)", MaxMarks) : ""),
            },
            Foreground = Dim,
            FontSize = 11.5,
            TextWrapping = TextWrapping.Wrap,
            VerticalAlignment = VerticalAlignment.Center,
        });

        Wide(g, ImageBox(tex, marks));
        return Group(T("Preview"), g);
    }

    /// <summary>
    /// The texture at its own size, with the slice frames on top. Scrollable in
    /// both directions — an atlas is routinely 512 or 1024 pixels wide, and
    /// scaling it to fit would defeat the purpose of looking at it.
    /// </summary>
    private Control ImageBox(SkiaSharp.SKBitmap tex, IReadOnlyList<TextureSlice> marks)
    {
        var canvas = new Canvas
        {
            Width = tex.Width,
            Height = tex.Height,
            Background = Checkerboard,
        };

        var image = new Image
        {
            Source = SkiaImage.ToAvalonia(tex),
            Width = tex.Width,
            Height = tex.Height,
        };
        // The single pixel is what matters here as much as in the preview.
        Avalonia.Media.RenderOptions.SetBitmapInterpolationMode(image, BitmapInterpolationMode.None);
        canvas.Children.Add(image);

        foreach (var m in marks.Take(MaxMarks))
        {
            var frame = new Border
            {
                Width = Math.Max(1, m.Width),
                Height = Math.Max(1, m.Height),
                Background = MarkFill,
                BorderBrush = MarkStroke,
                BorderThickness = new Thickness(1),
                Cursor = new Avalonia.Input.Cursor(Avalonia.Input.StandardCursorType.Hand),
            };
            ToolTip.SetTip(frame, T("{0}  ({1:0},{2:0}) {3:0}×{4:0}", m.Template, m.X, m.Y, m.Width, m.Height));

            string name = m.Template;
            frame.PointerPressed += (_, _) => TemplateRequested?.Invoke(this, name);

            Canvas.SetLeft(frame, m.X);
            Canvas.SetTop(frame, m.Y);
            canvas.Children.Add(frame);
        }

        return new Border
        {
            BorderBrush = Brush.Parse("#3a332a"),
            BorderThickness = new Thickness(1),
            MaxHeight = 340,
            Margin = new Thickness(0, 4, 0, 0),
            Child = new ScrollViewer
            {
                HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Content = canvas,
            },
        };
    }
}
