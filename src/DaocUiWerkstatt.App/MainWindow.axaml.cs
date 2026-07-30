using System.Text;
using System.Xml.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using DaocUiWerkstatt.Core.Ingest;
using DaocUiWerkstatt.Core.Model;
using DaocUiWerkstatt.Core.Render;

namespace DaocUiWerkstatt.App;

/// <summary>
/// The single window of the application: package list on the left, preview in
/// the middle, property editor on the right. Corresponds to the three columns
/// of the HTML original (<c>aside.left</c>, <c>.stage-wrap</c>,
/// <c>aside.right</c>).
///
/// <para>Still plain code-behind, no view models. There is one screen, and the
/// state worth sharing is the package and the render context — both of which
/// are passed straight to the two controls that need them.</para>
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

    // Qualified: Avalonia.Media has a RenderOptions of its own, and the
    // preview control uses that one.
    private readonly Core.Render.RenderOptions _options = new();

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

        // The dirty mark of the original (.winitem.dirty .dot): a window with
        // unsaved changes is worth seeing without opening it.
        WindowList.ItemTemplate = new FuncDataTemplate<WindowDef>((w, _) => WindowRow(w), true);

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
        // The selection survives it — losing it on a view switch would mean
        // finding the element again by hand.
        SampleDataCheck.IsCheckedChanged += (_, _) =>
        {
            _options.ShowSampleData = SampleDataCheck.IsChecked == true;
            RenderCurrent(Preview.Selected?.Def);
        };
        MissingCheck.IsCheckedChanged += (_, _) =>
        {
            _options.MarkMissing = MissingCheck.IsChecked == true;
            RenderCurrent(Preview.Selected?.Def);
        };
        ZonesCheck.IsCheckedChanged += (_, _) =>
        {
            _options.ShowZones = ZonesCheck.IsChecked == true;
            RenderCurrent(Preview.Selected?.Def);
        };
        StateBox.SelectionChanged += (_, _) =>
        {
            int i = Math.Max(0, StateBox.SelectedIndex);
            _options.SimulatedState = States[i].Value;
            RenderCurrent(Preview.Selected?.Def);
        };

        Preview.SelectionChanged += (_, el) => SelectElement(el?.Def, fromPreview: true);

        PropertiesTab.Click += (_, _) => ShowPane(properties: true);
        TreeTab.Click += (_, _) => ShowPane(properties: false);
        ElementTree.ElementPicked += (_, def) =>
        {
            SelectElement(def, fromPreview: false);
            ShowPane(properties: true);
        };

        Properties.Confirm = AskAsync;
        Properties.Changed += OnEdited;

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
            ElementTree.Fill(null, null);
            Properties.Show(null, null, null);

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

    /// <summary>One row of the window list: the name, its file, a dot when it is dirty.</summary>
    private static Control WindowRow(WindowDef w)
    {
        var panel = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };

        panel.Children.Add(new TextBlock
        {
            Text = w.Dirty ? "•" : "",
            Foreground = Brush.Parse("#c8a04a"),
            Width = 8,
            VerticalAlignment = VerticalAlignment.Center,
        });
        panel.Children.Add(new TextBlock
        {
            Text = w.Id,
            VerticalAlignment = VerticalAlignment.Center,
        });
        panel.Children.Add(new TextBlock
        {
            Text = System.IO.Path.GetFileName(w.File),
            Foreground = Brush.Parse("#6d6355"),
            FontSize = 10.5,
            VerticalAlignment = VerticalAlignment.Center,
        });

        return panel;
    }

    /// <summary>
    /// Fill the window list, honouring the filter.
    ///
    /// <para>Two things matter here. Replacing <c>ItemsSource</c> loses the
    /// selection, so the selected window is remembered and restored. And the
    /// filter text is compared against the last one, because
    /// <c>TextChanged</c> also fires while the TextBox template is being
    /// applied — refilling then threw the initial selection away and whichever
    /// window the list happened to settle on came up instead of the one that
    /// was asked for.</para>
    /// </summary>
    /// <param name="force">
    /// Rebuild even when the filter has not changed. Needed after an edit: the
    /// dirty mark and the name live in the rows.
    /// </param>
    private void FillWindowList(bool force = false)
    {
        if (_package is null) return;

        string filter = FilterBox.Text ?? "";
        if (!force && WindowList.ItemsSource is not null && filter == _lastFilter) return;
        _lastFilter = filter;

        var keep = WindowList.SelectedItem as WindowDef ?? _current;

        // Filtering on the file name too, as the original does — with a
        // hundred windows "which ones are in this file" is a real question.
        var rows = _package.Windows
            .Where(w => filter.Length == 0
                        || w.Id.Contains(filter, StringComparison.OrdinalIgnoreCase)
                        || w.File.Contains(filter, StringComparison.OrdinalIgnoreCase))
            .ToList();

        WindowList.ItemsSource = rows;

        if (keep is not null)
        {
            int back = rows.FindIndex(w => ReferenceEquals(w, keep));
            if (back >= 0) WindowList.SelectedIndex = back;
        }
    }

    /// <summary>Position of a window in the list, or -1.</summary>
    private int IndexOfWindow(string id)
    {
        if (WindowList.ItemsSource is not IEnumerable<WindowDef> rows) return -1;
        int i = 0;
        foreach (var w in rows)
        {
            if (string.Equals(w.Id, id, StringComparison.OrdinalIgnoreCase)) return i;
            i++;
        }
        return -1;
    }

    // -----------------------------------------------------------------
    // Drawing
    // -----------------------------------------------------------------

    private void OnWindowSelected(object? sender, SelectionChangedEventArgs e)
    {
        if (_package is null || WindowList.SelectedItem is not WindowDef win) return;

        // Refilling the list re-selects the same window. Without this the
        // active tab would be reset on every edit that touches the list.
        if (ReferenceEquals(win, _current)) return;

        _current = win;

        // A new window means the stored tab no longer applies — the original
        // resets activeTab on every window switch for the same reason.
        _options.ActiveTab = null;

        RenderCurrent();
        Properties.Show(_context, _current, null);
    }

    /// <summary>
    /// Draw the current window again.
    /// </summary>
    /// <param name="keep">
    /// The element to select afterwards. A drawing pass builds fresh
    /// <see cref="RenderedElement"/> objects around the very same XML nodes, so
    /// the selection is carried across by its <see cref="XElement"/> — which is
    /// what the original does through <c>_def</c> on the DOM node.
    /// </param>
    private void RenderCurrent(XElement? keep = null)
    {
        if (_context is null || _current is null) return;

        var previous = _rendered;
        _rendered = WindowRenderer.Render(_context, _current);

        Preview.Show(_rendered);
        // The preview copied the pixels, so the old image can go.
        previous?.Dispose();

        Preview.Select(keep is null
            ? null
            : _rendered.Elements.FirstOrDefault(el => ReferenceEquals(el.Def, keep)));

        BuildTabStrip(_rendered);
        ElementTree.Fill(_current, _rendered);
        ElementTree.SelectNode(keep);
        ElementCount.Text = $"{_rendered.DefCount} elements";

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
                RenderCurrent(Preview.Selected?.Def);
            };
            TabStrip.Children.Add(button);
        }
    }

    // -----------------------------------------------------------------
    // Selection and editing
    // -----------------------------------------------------------------

    private void ShowPane(bool properties)
    {
        PropertiesTab.IsChecked = properties;
        TreeTab.IsChecked = !properties;
        Properties.IsVisible = properties;
        ElementTree.IsVisible = !properties;
    }

    /// <summary>
    /// Put the selection on one element, wherever it came from. The preview,
    /// the tree and the editor always show the same node — the original does
    /// the same when a tree row is clicked.
    /// </summary>
    private void SelectElement(XElement? def, bool fromPreview)
    {
        if (!fromPreview)
        {
            Preview.Select(def is null || _rendered is null
                ? null
                : _rendered.Elements.FirstOrDefault(el => ReferenceEquals(el.Def, def)));
        }
        else
        {
            ElementTree.SelectNode(def);
        }

        Properties.Show(_context, _current, def);
    }

    /// <summary>Something in the property editor changed.</summary>
    private void OnEdited(object? sender, EditEventArgs e)
    {
        if (e.WindowDeleted)
        {
            _rendered?.Dispose();
            _rendered = null;
            _current = null;
            Preview.Show(null);
            ElementTree.Fill(null, null);
            Properties.Show(_context, null, null);

            FillWindowList(force: true);
            if (WindowList.ItemCount > 0) WindowList.SelectedIndex = 0;
            else DimsText.Text = "";
            return;
        }

        RenderCurrent(e.Select);

        // Only the structural actions rebuild the panel. Doing it on every
        // keystroke would take the focus out of the field mid-word.
        if (e.Structure) Properties.Show(_context, _current, e.Select);

        if (e.WindowList) FillWindowList(force: true);
    }

    /// <summary>
    /// A yes/no question, for the steps that throw work away. Avalonia brings
    /// no message box of its own, so this is a small modal window.
    /// </summary>
    private async Task<bool> AskAsync(string question)
    {
        bool answer = false;

        var yes = new Button { Content = "Yes", Margin = new Thickness(0, 0, 6, 0) };
        var no = new Button { Content = "Cancel" };

        var dialog = new Window
        {
            Title = "DAoC UI Forge",
            Width = 380,
            SizeToContent = SizeToContent.Height,
            CanResize = false,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Background = Brush.Parse("#1b1713"),
        };

        yes.Click += (_, _) => { answer = true; dialog.Close(); };
        no.Click += (_, _) => dialog.Close();

        dialog.Content = new StackPanel
        {
            Margin = new Thickness(16),
            Spacing = 14,
            Children =
            {
                new TextBlock { Text = question, TextWrapping = TextWrapping.Wrap },
                new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    HorizontalAlignment = HorizontalAlignment.Right,
                    Children = { yes, no },
                },
            },
        };

        await dialog.ShowDialog(this);
        return answer;
    }
}
