using System.Text;
using System.Xml.Linq;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using DaocUiWerkstatt.Core.Ingest;
using DaocUiWerkstatt.Core.Model;
using DaocUiWerkstatt.Core.Render;

namespace DaocUiWerkstatt.App;

/// <summary>
/// The single window of the application: package list on the left, preview in
/// the middle, selection on the right. Corresponds to the three columns of the
/// HTML original (<c>aside.left</c>, <c>.stage-wrap</c>, <c>aside.right</c>).
///
/// <para>Still plain code-behind, no view models. There is one screen and no
/// shared state worth abstracting yet; the split becomes worthwhile with the
/// property editor, when edits have to travel back into the XML tree.</para>
/// </summary>
public partial class MainWindow : Window
{
    /// <summary>Simulated status effects, in the order of the drop-down.</summary>
    private static readonly (string Label, int Value)[] States =
    {
        ("healthy", 0),
        ("mesmerized (mez)", 1),
        ("stunned (diz)", 2),
        ("poisoned", 3),
        ("nearsighted", 4),
    };

    private Package? _package;

    /// <summary>
    /// Lives as long as the package: it owns the texture and font caches, and
    /// throwing those away on every redraw would make the preview crawl.
    /// </summary>
    private RenderContext? _context;

    private readonly RenderOptions _options = new();

    private WindowDef? _current;
    private RenderedWindow? _rendered;

    /// <summary>Which window to select once a package is loaded, if any.</summary>
    private string? _wantedWindow;

    /// <summary>The filter the list was last built with (see FillWindowList).</summary>
    private string? _lastFilter;

    public MainWindow() : this(null, null)
    {
    }

    /// <param name="initialPackage">
    /// Folder or ZIP to open on startup, from the command line. Null opens
    /// nothing and waits for the file pickers.
    /// </param>
    /// <param name="initialWindow">
    /// Window to select instead of the first one. Null selects the first.
    /// </param>
    public MainWindow(string? initialPackage, string? initialWindow = null)
    {
        _wantedWindow = initialWindow;

        InitializeComponent();

        StateBox.ItemsSource = States.Select(s => s.Label).ToList();

        OpenFolderButton.Click += OnOpenFolder;
        OpenZipButton.Click += OnOpenZip;

        FilterBox.TextChanged += (_, _) => FillWindowList();
        WindowList.SelectionChanged += OnWindowSelected;

        ZoomSlider.ValueChanged += (_, _) =>
        {
            Preview.Zoom = ZoomSlider.Value / 100.0;
            ZoomText.Text = $"{ZoomSlider.Value:0}%";
        };

        // Grid and backdrop are pure preview decoration — no redraw needed.
        GridCheck.IsCheckedChanged += (_, _) => Preview.ShowGrid = GridCheck.IsChecked == true;
        BackgroundCheck.IsCheckedChanged += (_, _) =>
            Preview.ShowGameBackground = BackgroundCheck.IsChecked == true;

        // These three change the image itself, so the window is drawn again.
        SampleDataCheck.IsCheckedChanged += (_, _) =>
        {
            _options.ShowSampleData = SampleDataCheck.IsChecked == true;
            RenderCurrent();
        };
        MissingCheck.IsCheckedChanged += (_, _) =>
        {
            _options.MarkMissing = MissingCheck.IsChecked == true;
            RenderCurrent();
        };
        ZonesCheck.IsCheckedChanged += (_, _) =>
        {
            _options.ShowZones = ZonesCheck.IsChecked == true;
            RenderCurrent();
        };
        StateBox.SelectionChanged += (_, _) =>
        {
            int i = Math.Max(0, StateBox.SelectedIndex);
            _options.SimulatedState = States[i].Value;
            RenderCurrent();
        };

        Preview.SelectionChanged += (_, el) => ShowElement(el);

        // Opening from the constructor would be too early: setting
        // ListBox.SelectedIndex before the control is attached to the visual
        // tree does not survive the first layout pass, and the window that got
        // picked afterwards was whichever one the list happened to land on.
        if (initialPackage is not null)
            Opened += (_, _) => OpenPath(initialPackage);
    }

    /// <summary>Open a folder or a ZIP, whichever the path points at.</summary>
    private void OpenPath(string path)
    {
        if (Directory.Exists(path))
            LoadPackage(() => PackageLoader.LoadFromDirectory(path), path);
        else if (File.Exists(path))
            LoadPackage(() => PackageLoader.LoadFromZip(path), path);
        else
            StatusText.Text = "Not found: " + path;
    }

    // -----------------------------------------------------------------
    // Loading
    // -----------------------------------------------------------------

    private async void OnOpenFolder(object? sender, RoutedEventArgs e)
    {
        var folders = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
        {
            Title = "Choose a UI package folder",
            AllowMultiple = false,
        });
        if (folders.FirstOrDefault()?.TryGetLocalPath() is not string path) return;

        LoadPackage(() => PackageLoader.LoadFromDirectory(path), path);
    }

    private async void OnOpenZip(object? sender, RoutedEventArgs e)
    {
        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Choose a UI package (ZIP)",
            AllowMultiple = false,
            FileTypeFilter = new[]
            {
                new FilePickerFileType("ZIP archive") { Patterns = new[] { "*.zip" } },
            },
        });
        if (files.FirstOrDefault()?.TryGetLocalPath() is not string path) return;

        LoadPackage(() => PackageLoader.LoadFromZip(path), path);
    }

    private void LoadPackage(Func<Package> loader, string source)
    {
        try
        {
            var pkg = loader();

            _rendered?.Dispose();
            _rendered = null;
            _context?.Dispose();

            _package = pkg;
            _context = new RenderContext(pkg, _options);
            _current = null;
            _lastFilter = null;          // a new package always rebuilds the list
            WindowList.ItemsSource = null;
            Preview.Show(null);
            ShowElement(null);

            FillWindowList();

            // Show something straight away — the original also jumps to
            // windows[0] once a package is in.
            int wanted = _wantedWindow is null ? 0 : IndexOfWindow(_wantedWindow);
            _wantedWindow = null;
            if (WindowList.ItemCount > 0)
                WindowList.SelectedIndex = Math.Max(0, wanted);

            StatusText.Text =
                $"{pkg.Windows.Count} windows · {pkg.ByNameLc.Count} templates · " +
                $"{pkg.Textures.Count} textures · {pkg.Fonts.Count} fonts — " +
                $"{System.IO.Path.GetFileName(source.TrimEnd('/', '\\'))}";
        }
        catch (Exception ex)
        {
            StatusText.Text = "Could not load package: " + ex.Message;
        }
    }

    /// <summary>
    /// Fill the window list, honouring the filter.
    ///
    /// <para>Two things matter here. Replacing <c>ItemsSource</c> loses the
    /// selection, so the selected window is remembered and restored by name.
    /// And the filter text is compared against the last one, because
    /// <c>TextChanged</c> also fires while the TextBox template is being
    /// applied — refilling then threw the initial selection away and whichever
    /// window the list happened to settle on came up instead of the one that
    /// was asked for.</para>
    /// </summary>
    private void FillWindowList()
    {
        if (_package is null) return;

        string filter = FilterBox.Text ?? "";
        if (WindowList.ItemsSource is not null && filter == _lastFilter) return;
        _lastFilter = filter;

        string? keep = WindowList.SelectedItem as string ?? _current?.Id;

        var ids = _package.Windows
            .Select(w => w.Id)
            .Where(id => filter.Length == 0
                         || id.Contains(filter, StringComparison.OrdinalIgnoreCase))
            .ToList();

        WindowList.ItemsSource = ids;

        if (keep is not null)
        {
            int back = IndexOfWindow(keep);
            if (back >= 0) WindowList.SelectedIndex = back;
        }
    }

    /// <summary>Position of a window in the list, or -1.</summary>
    private int IndexOfWindow(string id)
    {
        if (WindowList.ItemsSource is not IEnumerable<string> ids) return -1;
        int i = 0;
        foreach (string candidate in ids)
        {
            if (string.Equals(candidate, id, StringComparison.OrdinalIgnoreCase)) return i;
            i++;
        }
        return -1;
    }

    // -----------------------------------------------------------------
    // Drawing
    // -----------------------------------------------------------------

    private void OnWindowSelected(object? sender, SelectionChangedEventArgs e)
    {
        if (_package is null || WindowList.SelectedItem is not string id) return;

        _current = _package.Windows.FirstOrDefault(w => w.Id == id);

        // A new window means the stored tab no longer applies — the original
        // resets activeTab on every window switch for the same reason.
        _options.ActiveTab = null;

        RenderCurrent();
    }

    private void RenderCurrent()
    {
        if (_context is null || _current is null) return;

        var previous = _rendered;
        _rendered = WindowRenderer.Render(_context, _current);

        Preview.Show(_rendered);
        // The preview copied the pixels, so the old image can go.
        previous?.Dispose();

        ShowElement(null);
        BuildTabStrip(_rendered);
        StatePanel.IsVisible = _rendered.HasEffects;
        DimsText.Text = Describe(_current, _rendered);
    }

    /// <summary>
    /// The status line of the original (<c>#dims</c>): declared size, grown
    /// content size, and how many elements are missing their template.
    /// </summary>
    private static string Describe(WindowDef win, RenderedWindow r)
    {
        var sb = new StringBuilder();
        sb.Append($"{win.Id} — {r.DeclaredWidth:0} × {r.DeclaredHeight:0} px");

        if (r.Grows)
            sb.Append($"  ·  content {r.ContentWidth:0} × {r.ContentHeight:0} px (grows)");

        if (r.Bitmap.Width > r.DeclaredWidth || r.Bitmap.Height > r.DeclaredHeight)
            sb.Append($"  ·  image {r.Bitmap.Width} × {r.Bitmap.Height} px");

        sb.Append($"  ·  {r.Elements.Count} of {r.DefCount} elements drawn");

        if (r.MissingTemplateCount > 0)
            sb.Append($"  ·  {r.MissingTemplateCount} without template");

        if (r.Failures.Count > 0)
            sb.Append($"  ·  {r.Failures.Count} failed");

        return sb.ToString();
    }

    /// <summary>Tab row above the preview (<c>drawTabBar</c> in the original).</summary>
    private void BuildTabStrip(RenderedWindow r)
    {
        TabStrip.Children.Clear();
        TabRow.IsVisible = r.Tabs.Count > 0;
        if (r.Tabs.Count == 0) return;

        foreach (var tab in r.Tabs)
        {
            var button = new ToggleButton
            {
                Content = tab.Name,
                IsChecked = tab.Id == r.ActiveTab,
                Tag = tab.Id,
            };
            button.Classes.Add("tab");
            button.Click += (_, _) =>
            {
                _options.ActiveTab = tab.Id;
                RenderCurrent();
            };
            TabStrip.Children.Add(button);
        }
    }

    // -----------------------------------------------------------------
    // Selection
    // -----------------------------------------------------------------

    /// <summary>
    /// Report what was clicked. This is the stand-in for the inspector: the
    /// same fields the property editor will make editable, read-only for now.
    /// </summary>
    private void ShowElement(RenderedElement? el)
    {
        if (el is null)
        {
            ElementInfo.Text = _rendered is null
                ? "Pick a window on the left, then click an element in the preview."
                : "Click an element in the preview.";
            return;
        }

        var d = el.Def;
        var sb = new StringBuilder();
        sb.AppendLine(el.Tag);

        void Line(string label, string value)
        {
            if (value.Length > 0) sb.AppendLine($"{label,-14}{value}");
        }

        Line("Name", Xml.NameOf(d));
        Line("Template", Xml.Tx(d, "TemplateName"));
        Line("Position", Describe(Xml.Sub(d, "Position")));
        Line("Size", $"{Xml.Tx(d, "Width")} × {Xml.Tx(d, "Height")}".Trim(' ', '×'));
        Line("Text", Xml.TxDisplay(d, "Data") + Xml.TxDisplay(d, "Label")
                                              + Xml.TxDisplay(d, "Text"));
        Line("Font", Xml.Tx(d, "FontName"));
        Line("Adapter", Xml.Tx(d, "ScalarAdapter") + Xml.Tx(d, "TextAdapter"));
        Line("ColorAdapter", Xml.Tx(d, "ColorAdapter"));
        Line("ControlId", Xml.Tx(d, "ControlId"));

        var alignment = Xml.Sub(d, "Alignment");
        if (alignment is not null)
        {
            var flags = alignment.Elements()
                .Where(a => (a.Value ?? "").Trim() == "true")
                .Select(a => a.Name.LocalName);
            Line("Alignment", string.Join(", ", flags));
        }

        sb.AppendLine();
        Line("In image", $"x {el.Bounds.Left:0}, y {el.Bounds.Top:0}, " +
                         $"{el.Bounds.Width:0} × {el.Bounds.Height:0} px");

        if (el.MissingTemplate is not null)
            Line("Missing", $"template “{el.MissingTemplate}” is not in the package");

        if (el.MissingTextures.Count > 0)
            Line("Outside", string.Join(", ", el.MissingTextures) +
                            " — declared, but not in the package (game folder?)");

        ElementInfo.Text = sb.ToString();
    }

    private static string Describe(XElement? point) =>
        point is null ? "" : $"x {Xml.Tx(point, "X")}, y {Xml.Tx(point, "Y")}";
}
