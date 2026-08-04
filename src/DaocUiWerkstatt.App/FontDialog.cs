using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using DaocUiWerkstatt.Core.Editing;
using DaocUiWerkstatt.Core.Formats;
using DaocUiWerkstatt.Core.Model;
using DaocUiWerkstatt.Core.Render;
using static DaocUiWerkstatt.Core.Localization.Strings;

namespace DaocUiWerkstatt.App;

/// <summary>The answer of <see cref="FontDialog"/>.</summary>
/// <param name="Name">The name the XML refers to the font by.</param>
/// <param name="File">The TTF, relative to the package root.</param>
/// <param name="Height">The LINE height in pixels (SKILL §4).</param>
/// <param name="Import">Copy the chosen TTF into the package under <see cref="File"/>.</param>
public sealed record FontBinding(string Name, string File, double Height, bool Import);

/// <summary>
/// Declare a font — DAoCEd's <c>CreateFontAction</c>, done as the format needs
/// it rather than as its own dialog does it.
///
/// <para><b>What DAoCEd's version does.</b> Its <c>FontGeneratorDialog</c> lists
/// the system fonts, a style and a size, and its <c>FontGenerator</c> then draws
/// the characters into an image and writes it to <c>test.jpg</c> — a hard-coded
/// name, in a format the client does not read, with no route into the package. It
/// is an unfinished experiment, and reproducing it faithfully would reproduce
/// something that has never been useful.</para>
///
/// <para><b>What a font is here.</b>
/// <c>&lt;TTFFont&gt;&lt;Name&gt;&lt;File&gt;&lt;Height&gt;</c>, and the trap in
/// it is <c>&lt;Height&gt;</c>: it is the <b>line</b> height in pixels, not the
/// font size. The size follows from the TTF's own metrics
/// (<see cref="TtfMetrics.LineHeightEm"/>), and getting that backwards draws
/// everything about a quarter too large. So the dialog shows both numbers and a
/// line of real text at the size that will actually be used.</para>
///
/// <para>The TTF can be copied into the package on the way (<see
/// cref="ResourceImport"/>), which is the part only the desktop can do.</para>
/// </summary>
public sealed class FontDialog : Window
{
    /// <summary>The same line the font pane draws, so the two can be compared.</summary>
    private const string SampleText = FontPreview.SampleText;

    private readonly Package _pkg;
    private readonly string? _editing;

    private readonly TextBox _name;
    private readonly TextBox _file;
    private readonly TextBox _height;
    private readonly CheckBox _import;
    private readonly TextBlock _problem;
    private readonly TextBlock _note;
    private readonly TextBlock _metrics;
    private readonly Border _sample;
    private readonly Button _ok;

    /// <summary>The TTF picked on disk, when one was — the source of an import.</summary>
    private string? _source;

    private FontBinding? _result;

    private FontDialog(Package pkg, string? editing, string name, string file, double height, string? root)
    {
        _pkg = pkg;
        _editing = editing;

        Title = editing is null ? T("Declare a font") : T("Font: ") + editing;
        Width = 560;
        SizeToContent = SizeToContent.Height;
        CanResize = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = Brush.Parse("#1b1713");

        _name = new TextBox { Text = name, Watermark = T("Name") };
        _file = new TextBox { Text = file, Watermark = T("custom/Assets/Fonts/…") };
        _height = new TextBox
        {
            Text = height.ToString(System.Globalization.CultureInfo.InvariantCulture),
            Width = 76,
        };

        _import = new CheckBox
        {
            Content = T("Copy the file into the package"),
            FontSize = 12,
            IsVisible = false,
        };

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

        _metrics = new TextBlock
        {
            Foreground = FieldControls.Faint,
            FontSize = 11.5,
            TextWrapping = TextWrapping.Wrap,
        };

        _sample = new Border
        {
            Background = Brush.Parse("#141110"),
            Padding = new Avalonia.Thickness(8, 6),
            CornerRadius = new Avalonia.CornerRadius(3),
            MinHeight = 44,
        };

        _ok = new Button { Content = T("OK"), Margin = new Avalonia.Thickness(0, 0, 6, 0) };
        var cancel = new Button { Content = T("Cancel") };

        var browse = new Button
        {
            Content = "…",
            Padding = new Avalonia.Thickness(9, 2),
            Margin = new Avalonia.Thickness(4, 0, 0, 0),
        };
        ToolTip.SetTip(browse, T("Choose the TTF on disk"));
        browse.Click += async (_, _) => await BrowseAsync(root);

        _name.TextChanged += (_, _) => Judge();
        _file.TextChanged += (_, _) => Judge();
        _height.TextChanged += (_, _) => Judge();
        _import.IsCheckedChanged += (_, _) => Judge();

        void Accept()
        {
            if (!_ok.IsEnabled) return;
            _result = new FontBinding(
                (_name.Text ?? "").Trim(),
                (_file.Text ?? "").Trim(),
                RenderMath.Num(_height.Text, 11),
                _import.IsVisible && _import.IsChecked == true);
            Close();
        }

        foreach (var box in new[] { _name, _file, _height })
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

        var heightRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        heightRow.Children.Add(_height);
        heightRow.Children.Add(_metrics);

        Judge();

        Content = new StackPanel
        {
            Margin = new Avalonia.Thickness(16),
            Spacing = 6,
            Children =
            {
                Label("Name"),
                _name,
                Label(T("TTF file"), top: true),
                fileRow,
                _import,
                Label(T("Line height in pixels"), top: true),
                heightRow,
                _note,
                _problem,
                Label("Preview", top: true),
                _sample,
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

    private static TextBlock Label(string text, bool top = false) => new()
    {
        Text = text,
        Foreground = FieldControls.Dim,
        FontSize = 11.5,
        Margin = new Avalonia.Thickness(0, top ? 6 : 0, 0, 0),
    };

    private async Task BrowseAsync(string? root)
    {
        var start = root is not null && Directory.Exists(root)
            ? await StorageProvider.TryGetFolderFromPathAsync(root)
            : null;

        var picked = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = T("Choose a TrueType font"),
            AllowMultiple = false,
            SuggestedStartLocation = start,
            FileTypeFilter = new[]
            {
                new FilePickerFileType(T("TrueType font")) { Patterns = new[] { "*.ttf" } },
                new FilePickerFileType(T("Every file")) { Patterns = new[] { "*" } },
            },
        });

        if (picked.FirstOrDefault()?.TryGetLocalPath() is not string path) return;

        _source = path;
        _file.Text = TextureFileDialog.Relative(path, root);

        // A file from outside the package is one the package cannot resolve, so
        // the offer to copy it in appears exactly where it is the answer.
        bool outside = !FontCatalog.FileReachable(_pkg, _file.Text);
        _import.IsVisible = outside;
        _import.IsChecked = outside;
        if (outside) _file.Text = SuggestedPath(path);

        Judge();
    }

    /// <summary>
    /// Where an imported TTF should go: beside the fonts the package already
    /// has, else a sensible default. The same reasoning as the texture path
    /// suggestion — a fixed folder is right for one package and wrong for the
    /// next.
    /// </summary>
    private string SuggestedPath(string source)
    {
        string folder = _pkg.Fonts.Values
            .Select(f => f.File.Replace('\\', '/'))
            .Select(p => p.LastIndexOf('/') is var i && i > 0 ? p[..(i + 1)] : "")
            .FirstOrDefault(p => p.Length > 0) ?? "custom/Assets/Fonts/";

        return folder + Path.GetFileName(source);
    }

    /// <summary>
    /// The live check, and the two numbers that matter: the line height typed
    /// and the font size that follows from the TTF's metrics.
    /// </summary>
    private void Judge()
    {
        string name = (_name.Text ?? "").Trim();
        string file = (_file.Text ?? "").Trim();
        double height = RenderMath.Num(_height.Text, 0);

        string? said = null;
        if (name.Length == 0) said = T("A font needs a name.");
        else if (!string.Equals(name, _editing, StringComparison.OrdinalIgnoreCase)
                 && FontCatalog.NameTaken(_pkg, name))
            said = T("A font called “{0}” is already declared.", name);
        else if (height < 6 || height > 200)
            said = T("The line height has to be between 6 and 200 pixels.");

        _problem.Text = said ?? "";
        _problem.IsVisible = said is not null;
        _ok.IsEnabled = said is null && file.Length > 0;

        bool importing = _import.IsVisible && _import.IsChecked == true;
        _note.Text = file.Length == 0
            ? T("The path is relative to the package root.")
            : importing
                ? T("The file is copied into the package as {0} when you confirm.", file)
                : FontCatalog.FileReachable(_pkg, file)
                    ? T("The file is reachable.")
                    : T("No such file is in the package or the game folder. The labels using this font fall back to a system face, at a size worked out from a guess.");

        ShowSample(file, height);
    }

    /// <summary>
    /// A line of text at the size the drawing layer will use. Drawn with
    /// Avalonia's own text stack rather than through <see cref="FontProvider"/>:
    /// the point here is the <i>size</i>, and the size is arithmetic both sides
    /// agree on (<see cref="FontEntry.SizePx"/>).
    /// </summary>
    private void ShowSample(string file, double height)
    {
        double em = LineHeightEmOf(file);
        double size = Math.Max(6,
            RenderMath.JsRound(Math.Max(height, 6) / (em > 0 ? em : FontProvider.DefaultLineHeightEm) * 10) / 10);

        _metrics.Text = em > 0
            ? T("= {0:0.#} px font size  (the TTF's line height is {1:0.###} em)", size, em)
            : T("= {0:0.#} px font size  (no metrics readable, {1} em assumed)", size, FontProvider.DefaultLineHeightEm);

        _sample.Child = new TextBlock
        {
            Text = SampleText,
            FontSize = size,
            Foreground = Brush.Parse("#d8c9a4"),
            TextTrimming = TextTrimming.CharacterEllipsis,
        };
    }

    /// <summary>
    /// The TTF's line height in em — from the file on disk when one was just
    /// picked, else from the package or the game folder.
    /// </summary>
    private double LineHeightEmOf(string file)
    {
        try
        {
            if (_source is not null && File.Exists(_source))
                return TtfMetrics.LineHeightEm(File.ReadAllBytes(_source));

            if (Core.Ingest.FileResolver.Find(_pkg.Files, file) is string key)
                return TtfMetrics.LineHeightEm(_pkg.Files[key]);

            if (Core.Ingest.GameFolder.Find(_pkg, file) is string gameKey
                && Core.Ingest.GameFolder.Read(_pkg, gameKey) is byte[] bytes)
                return TtfMetrics.LineHeightEm(bytes);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // The preview is decoration; a file that vanished is not worth a crash.
        }

        return 0;
    }

    /// <summary>The TTF picked on disk, when the answer says to import it.</summary>
    public string? Source => _source;

    /// <summary>
    /// Ask for a font. <paramref name="editing"/> names the font being changed,
    /// or null to declare a new one. Returns the answer and, when it says to
    /// import, the file on disk to copy — null when cancelled.
    /// </summary>
    public static async Task<(FontBinding Binding, string? Source)?> AskAsync(
        Window owner, Package pkg, string? editing, string name, string file, double height, string? root)
    {
        var dlg = new FontDialog(pkg, editing, name, file, height, root);
        await dlg.ShowDialog(owner);
        return dlg._result is null ? null : (dlg._result, dlg.Source);
    }
}
