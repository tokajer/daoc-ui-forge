using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using DaocUiWerkstatt.Core.Editing;
using DaocUiWerkstatt.Core.Model;
using static DaocUiWerkstatt.Core.Localization.Strings;

namespace DaocUiWerkstatt.App;

/// <summary>The answer of <see cref="TextureFileDialog"/>.</summary>
/// <param name="Name">The name the XML refers to the texture by.</param>
/// <param name="File">The path it points at, relative to the package root.</param>
public sealed record TextureBinding(string Name, string File);

/// <summary>
/// A texture's name and the file behind it, with a "…" that opens a real file
/// picker — DAoCEd's "Ressourcen · Ändern" (and its Add, which is the same
/// dialog with empty fields).
///
/// <para><b>Why a picker and not a typed path.</b> This port asked for the path
/// through <see cref="PromptDialog"/>, which is what the HTML original does —
/// because a browser cannot know where a file sits on disk. On the desktop it
/// can, and a path typed from memory is the one way to bind a texture to a file
/// that is not there. The picker opens in the package folder and the answer is
/// turned back into a package-relative path, because that is what the XML holds
/// and an absolute one would break on the next machine.</para>
///
/// <para>Whether the file is really in the package is <b>said, not enforced</b>:
/// a texture may legitimately point into the Atlantis game folder (SKILL §4),
/// and a binding may be written before the file is copied in.</para>
/// </summary>
public sealed class TextureFileDialog : Window
{
    private readonly Package _pkg;
    private readonly string? _editing;

    private readonly TextBox _name;
    private readonly TextBox _file;
    private readonly TextBlock _problem;
    private readonly TextBlock _note;
    private readonly Button _ok;

    private TextureBinding? _result;

    private TextureFileDialog(Package pkg, string? editing, string name, string file, string? root)
    {
        _pkg = pkg;
        _editing = editing;

        Title = editing is null ? T("Bind a texture") : T("Texture: ") + editing;
        Width = 520;
        SizeToContent = SizeToContent.Height;
        CanResize = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = Brush.Parse("#1b1713");

        _name = new TextBox { Text = name, Watermark = T("Name") };
        _file = new TextBox { Text = file, Watermark = T("custom/Assets/Textures/…") };

        _problem = new TextBlock
        {
            Foreground = FieldControls.Warn,
            FontSize = 11.5,
            TextWrapping = TextWrapping.Wrap,
            IsVisible = false,
        };

        _note = new TextBlock
        {
            Foreground = FieldControls.Dim,
            FontSize = 11.5,
            TextWrapping = TextWrapping.Wrap,
        };

        _ok = new Button { Content = T("OK"), Margin = new Avalonia.Thickness(0, 0, 6, 0) };
        var cancel = new Button { Content = T("Cancel") };

        var browse = new Button
        {
            Content = "…",
            Padding = new Avalonia.Thickness(9, 2),
            Margin = new Avalonia.Thickness(4, 0, 0, 0),
        };
        ToolTip.SetTip(browse, T("Choose the file on disk"));
        browse.Click += async (_, _) => await BrowseAsync(root);

        _name.TextChanged += (_, _) => Judge();
        _file.TextChanged += (_, _) => Judge();

        void Accept()
        {
            if (!_ok.IsEnabled) return;
            _result = new TextureBinding((_name.Text ?? "").Trim(), (_file.Text ?? "").Trim());
            Close();
        }

        foreach (var box in new[] { _name, _file })
            box.KeyDown += (_, e) =>
            {
                if (e.Key == Key.Enter) Accept();
                else if (e.Key == Key.Escape) Close();
            };

        _ok.Click += (_, _) => Accept();
        cancel.Click += (_, _) => Close();

        var fileRow = new DockPanel();
        DockPanel.SetDock(browse, Dock.Right);
        fileRow.Children.Add(browse);
        fileRow.Children.Add(_file);

        Judge();

        Content = new StackPanel
        {
            Margin = new Avalonia.Thickness(16),
            Spacing = 6,
            Children =
            {
                new TextBlock { Text = T("Name"), Foreground = FieldControls.Dim, FontSize = 11.5 },
                _name,
                new TextBlock
                {
                    Text = T("File"), Foreground = FieldControls.Dim, FontSize = 11.5,
                    Margin = new Avalonia.Thickness(0, 6, 0, 0),
                },
                fileRow,
                _note,
                _problem,
                new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    HorizontalAlignment = HorizontalAlignment.Right,
                    Margin = new Avalonia.Thickness(0, 10, 0, 0),
                    Children = { _ok, cancel },
                },
            },
        };
    }

    /// <summary>
    /// The file picker, and the path turned back into a package-relative one.
    /// A file outside the package folder keeps its absolute path and the note
    /// says it is not in the package — which is the truth, and better than
    /// silently writing something the game cannot resolve.
    /// </summary>
    private async Task BrowseAsync(string? root)
    {
        var start = root is not null && Directory.Exists(root)
            ? await StorageProvider.TryGetFolderFromPathAsync(root)
            : null;

        var picked = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = T("Choose a texture file"),
            AllowMultiple = false,
            SuggestedStartLocation = start,
            FileTypeFilter = new[]
            {
                new FilePickerFileType("Textures")
                {
                    Patterns = new[] { "*.tga", "*.dds", "*.png", "*.bmp", "*.jpg", "*.jpeg" },
                },
                new FilePickerFileType(T("Every file")) { Patterns = new[] { "*" } },
            },
        });

        if (picked.FirstOrDefault()?.TryGetLocalPath() is not string path) return;
        _file.Text = Relative(path, root);
    }

    /// <summary>
    /// The path as the XML wants it: relative to the package root, with forward
    /// slashes. Outside the package there is nothing to make it relative to, so
    /// it stays as it is and the note says so.
    /// </summary>
    internal static string Relative(string path, string? root)
    {
        path = path.Replace('\\', '/');
        if (string.IsNullOrEmpty(root)) return path;

        string prefix = root.Replace('\\', '/').TrimEnd('/') + "/";
        return path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
            ? path[prefix.Length..]
            : path;
    }

    /// <summary>The live check: the name, and whether the file is really there.</summary>
    private void Judge()
    {
        string name = (_name.Text ?? "").Trim();
        string file = (_file.Text ?? "").Trim();

        string? said = null;
        if (name.Length == 0) said = T("A texture needs a name.");
        else if (!string.Equals(name, _editing, StringComparison.OrdinalIgnoreCase)
                 && TextureCatalog.NameTaken(_pkg, name))
            said = T("A texture called “{0}” is already declared.", name);

        _problem.Text = said ?? "";
        _problem.IsVisible = said is not null;
        _ok.IsEnabled = said is null && file.Length > 0;

        _note.Text = file.Length == 0
            ? T("The path is relative to the package root.")
            : TextureCatalog.FileInPackage(_pkg, file)
                ? T("The file is in the package.")
                : T("No such file is in the package. That is correct for a texture from the game folder (atlantis/…) and a mistake otherwise — the element stays empty.");
    }

    /// <summary>
    /// Ask for a name and a file. <paramref name="editing"/> names the texture
    /// being changed, or null to bind a new one; <paramref name="root"/> is the
    /// package folder the picker starts in and the paths are made relative to.
    /// Returns null when cancelled.
    /// </summary>
    public static async Task<TextureBinding?> AskAsync(
        Window owner, Package pkg, string? editing, string name, string file, string? root)
    {
        var dlg = new TextureFileDialog(pkg, editing, name, file, root);
        await dlg.ShowDialog(owner);
        return dlg._result;
    }
}
