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

    /// <summary>
    /// Squares behind the image, so a transparent sprite is visible as
    /// transparent rather than as black on black.
    /// </summary>
    private static readonly IBrush Checkerboard = MakeCheckerboard();

    private RenderContext? _ctx;

    /// <summary>A frame was clicked — the host switches to that template.</summary>
    public event EventHandler<string>? TemplateRequested;

    public TextureView()
    {
        Show(null, null);
    }

    /// <summary>Rebuild the whole panel for this texture.</summary>
    public void Show(RenderContext? ctx, TextureEntry? entry)
    {
        _ctx = ctx;

        var stack = new StackPanel { Spacing = 8 };

        if (ctx is null || entry is null)
        {
            stack.Children.Add(new TextBlock
            {
                Text = "Pick a texture on the left.",
                Foreground = Dim,
                FontSize = 12,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(4, 6, 4, 6),
            });
        }
        else
        {
            stack.Children.Add(TypeTag());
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
            Text = "Texture",
            Foreground = Brush.Parse("#d8c9a4"),
            FontSize = 12,
        },
    };

    private static Control FileGroup(TextureEntry entry)
    {
        var g = NewRows();

        Row(g, "File", new TextBlock
        {
            Text = entry.Path.Length > 0 ? entry.Path : "—",
            Foreground = Faint,
            FontSize = 11,
            TextWrapping = TextWrapping.Wrap,
            VerticalAlignment = VerticalAlignment.Center,
        });

        Row(g, "Used", new TextBlock
        {
            Text = entry.Uses == 0
                ? "by nothing in this package"
                : $"{entry.Uses} time{(entry.Uses == 1 ? "" : "s")}",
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
                Text = "The texture could not be loaded — the file is missing from the " +
                       "package, or its format cannot be read. A path into the game folder " +
                       "(atlantis/…) is correct but only readable with the game installed.",
                Foreground = Warn,
                FontSize = 11.5,
                TextWrapping = TextWrapping.Wrap,
            });
            return Group("Preview", g);
        }

        var marks = TextureCatalog.SlicesOf(ctx.Package, entry.Name);

        Row(g, "Size", new TextBlock
        {
            Text = $"{tex.Width} × {tex.Height} pixels",
            Foreground = Dim,
            FontSize = 11.5,
            VerticalAlignment = VerticalAlignment.Center,
        });

        Row(g, "Slices", new TextBlock
        {
            Text = marks.Count switch
            {
                0 => "no template cuts a piece out of it",
                1 => "1 template cuts a piece out of it",
                _ => $"{marks.Count} templates cut pieces out of it"
                     + (marks.Count > MaxMarks ? $" ({MaxMarks} framed)" : ""),
            },
            Foreground = Dim,
            FontSize = 11.5,
            TextWrapping = TextWrapping.Wrap,
            VerticalAlignment = VerticalAlignment.Center,
        });

        Wide(g, ImageBox(tex, marks));
        return Group("Preview", g);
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
            ToolTip.SetTip(frame, $"{m.Template}  ({m.X:0},{m.Y:0}) {m.Width:0}×{m.Height:0}");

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

    /// <summary>
    /// A 16 × 16 tile of two dark squares, tiled behind the image. The
    /// original's <c>repeating-conic-gradient</c>, done with what Avalonia has.
    /// </summary>
    private static IBrush MakeCheckerboard()
    {
        // Drawn with Skia rather than by poking at the pixels: the App is
        // compiled without /unsafe, and SkiaImage already knows the way over.
        using var tile = new SkiaSharp.SKBitmap(16, 16);
        using (var c = new SkiaSharp.SKCanvas(tile))
        {
            c.Clear(new SkiaSharp.SKColor(0x1a, 0x17, 0x12));
            using var light = new SkiaSharp.SKPaint { Color = new SkiaSharp.SKColor(0x22, 0x1e, 0x18) };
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
}
