using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using DaocUiWerkstatt.Core.Editing;
using DaocUiWerkstatt.Core.Render;
using static DaocUiWerkstatt.App.FieldControls;
using static DaocUiWerkstatt.Core.Localization.Strings;

namespace DaocUiWerkstatt.App;

/// <summary>
/// The file pane's right-hand side: what a file in the package is, how large,
/// what points at it, and — for an image — what it looks like.
///
/// <para>The other half of DAoCEd's <c>ImportFileAction</c>. Its importer copies
/// a file into the custom directory and that is the whole feature; there is no
/// list afterwards, because DAoCEd edits a folder on disk and the file manager
/// is the list. Here the package may have come out of a ZIP, so the list has to
/// exist — and once it does, "which of these does nothing" becomes a question
/// worth asking of a package that has been edited for years.</para>
/// </summary>
public sealed class FileView : UserControl
{
    /// <summary>"Replace…" was used — the host owns the picker.</summary>
    public event EventHandler<PackageFile>? ReplaceRequested;

    /// <summary>"Save a copy…" was used.</summary>
    public event EventHandler<PackageFile>? ExportRequested;

    /// <summary>A texture name below the file was clicked.</summary>
    public event EventHandler<string>? TextureRequested;

    public FileView()
    {
        Show(null, null);
    }

    /// <summary>Rebuild the whole panel for this file.</summary>
    public void Show(RenderContext? ctx, PackageFile? file)
    {
        var stack = new StackPanel { Spacing = 8 };

        if (ctx is null || file is null)
        {
            stack.Children.Add(new TextBlock
            {
                Text = T("Pick a file on the left, or import one with “+ File…”."),
                Foreground = Dim,
                FontSize = 12,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(4, 6, 4, 6),
            });
        }
        else
        {
            stack.Children.Add(TypeTag(file));
            stack.Children.Add(Toolbar(file));
            stack.Children.Add(FactsGroup(file));
            if (UsersGroup(file) is Control users) stack.Children.Add(users);
            if (PreviewGroup(ctx, file) is Control preview) stack.Children.Add(preview);
        }

        Content = new ScrollViewer
        {
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Content = stack,
        };
    }

    private static Control TypeTag(PackageFile file) => new Border
    {
        Background = Brush.Parse("#2b2620"),
        Padding = new Thickness(8, 4),
        CornerRadius = new CornerRadius(3),
        HorizontalAlignment = HorizontalAlignment.Left,
        Child = new TextBlock
        {
            Text = file.Kind == "—" ? "File" : T("{0} file", file.Kind),
            Foreground = Brush.Parse("#d8c9a4"),
            FontSize = 12,
        },
    };

    private Control Toolbar(PackageFile file)
    {
        var bar = new WrapPanel { Orientation = Orientation.Horizontal };

        var replace = new Button { Content = T("Replace…"), FontSize = 11, Padding = new Thickness(7, 3) };
        ToolTip.SetTip(replace, T("Copy another file over this one, keeping the path"));
        replace.Click += (_, _) => ReplaceRequested?.Invoke(this, file);

        var export = new Button { Content = T("Save a copy…"), FontSize = 11, Padding = new Thickness(7, 3) };
        ToolTip.SetTip(export, T("Write this file out to disk"));
        export.Click += (_, _) => ExportRequested?.Invoke(this, file);

        bar.Children.Add(replace);
        bar.Children.Add(export);
        foreach (var child in bar.Children) child.Margin = new Thickness(0, 0, 4, 4);
        return bar;
    }

    private static Control FactsGroup(PackageFile file)
    {
        var g = NewRows();

        Row(g, T("Path"), new TextBlock
        {
            Text = file.Path,
            Foreground = Faint,
            FontSize = 11,
            TextWrapping = TextWrapping.Wrap,
            VerticalAlignment = VerticalAlignment.Center,
        });

        Row(g, T("Size"), new TextBlock
        {
            Text = FileCatalog.Size(file.Bytes),
            Foreground = Dim,
            FontSize = 11.5,
            VerticalAlignment = VerticalAlignment.Center,
        });

        if (file.Added)
            Note(g, T("Imported in this session and not written out yet. “Save changes…” or a ZIP export puts it on disk."), Warn);

        return Group(System.IO.Path.GetFileName(file.Path), g);
    }

    /// <summary>
    /// The texture declarations pointing at this file. Null when there are none
    /// and the file is not an XML — that is the "nothing uses this" case, and it
    /// gets a sentence rather than an empty group.
    /// </summary>
    private Control? UsersGroup(PackageFile file)
    {
        var g = NewRows();

        if (file.TextureNames.Count == 0)
        {
            if (file.Kind == "XML") return null;

            Wide(g, new TextBlock
            {
                Text = T("No <Texture> declaration points at this file. It is carried in every export all the same."),
                Foreground = Warn,
                FontSize = 11.5,
                TextWrapping = TextWrapping.Wrap,
            });
            return Group(T("Declared as"), g);
        }

        foreach (string name in file.TextureNames)
        {
            string n = name;
            var button = Action(n, T("Go to this texture"), () => TextureRequested?.Invoke(this, n));
            button.HorizontalAlignment = HorizontalAlignment.Left;
            Wide(g, button);
        }

        return Group(T("Declared as"), g);
    }

    /// <summary>
    /// The image, through the texture cache — so a file already decoded for the
    /// preview is not decoded a second time, and so the bitmap is <b>not</b>
    /// disposed here: it belongs to the context.
    /// </summary>
    private static Control? PreviewGroup(RenderContext ctx, PackageFile file)
    {
        var tex = ctx.Textures.Load(file.Path);
        if (tex is null) return null;

        var g = NewRows();

        Row(g, T("Pixels"), new TextBlock
        {
            Text = T("{0} × {1}", tex.Width, tex.Height),
            Foreground = Dim,
            FontSize = 11.5,
            VerticalAlignment = VerticalAlignment.Center,
        });

        var image = new Image
        {
            Source = SkiaImage.ToAvalonia(tex),
            Width = tex.Width,
            Height = tex.Height,
        };
        Avalonia.Media.RenderOptions.SetBitmapInterpolationMode(image, BitmapInterpolationMode.None);

        Wide(g, new Border
        {
            Background = Checkerboard,
            BorderBrush = Brush.Parse("#3a332a"),
            BorderThickness = new Thickness(1),
            MaxHeight = 320,
            Margin = new Thickness(0, 4, 0, 0),
            Child = new ScrollViewer
            {
                HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Content = image,
            },
        });

        return Group(T("Preview"), g);
    }
}
