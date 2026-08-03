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
using DaocUiWerkstatt.Core.Editing;
using DaocUiWerkstatt.Core.Ingest;
using DaocUiWerkstatt.Core.Inspection;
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

    /// <summary>Which of the three lists on the left is showing (<c>panelMode</c>).</summary>
    private enum ListPane
    {
        Windows,
        Templates,
        Textures,
    }

    /// <summary>
    /// Which panel takes the "Properties" side on the right. A template and a
    /// texture are inspected in the same place an element is — the original
    /// writes all three into <c>#insp</c>.
    /// </summary>
    private enum Inspector
    {
        Element,
        Template,
        Texture,
    }

    private ListPane _listPane = ListPane.Windows;
    private Inspector _inspector = Inspector.Element;

    /// <summary>The template the editor on the right is showing, if any.</summary>
    private TemplateEntry? _currentTemplate;

    /// <summary>Which window to select once a package is loaded, if any.</summary>
    private string? _wantedWindow;

    /// <summary>Which template or texture to show instead (command line).</summary>
    private string? _wantedTemplate;

    private string? _wantedTexture;

    /// <summary>The filter the list was last built with (see FillWindowList).</summary>
    private string? _lastFilter;

    /// <summary>What the editor remembers between runs (DAoCEd's Settings).</summary>
    private Core.Settings.AppSettings _settings = new();

    /// <summary>
    /// The XML files the client's include chain reaches. A window whose file is
    /// not in here is in this editor and never in the game, and the list says
    /// so on the row (<see cref="IncludeChain"/>).
    /// </summary>
    private HashSet<string> _reachable = new(StringComparer.Ordinal);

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
    /// <param name="initialTemplate">
    /// Template to show instead, on the template pane. The same idea as
    /// <paramref name="initialWindow"/>, one list further along.
    /// </param>
    /// <param name="initialTexture">Texture to show, on the texture pane.</param>
    public MainWindow(string? initialPackage, string? initialWindow = null,
        string? initialTemplate = null, string? initialTexture = null)
    {
        _wantedWindow = initialWindow;
        _wantedTemplate = initialTemplate;
        _wantedTexture = initialTexture;

        InitializeComponent();

        _settings = Core.Settings.AppSettings.Load();

        StateBox.ItemsSource = States.Select(s => s.Label).ToList();

        // The dirty mark of the original (.winitem.dirty .dot): a window with
        // unsaved changes is worth seeing without opening it.
        WindowList.ItemTemplate = new FuncDataTemplate<WindowDef>((w, _) => WindowRow(w), true);
        TemplateList.ItemTemplate = new FuncDataTemplate<TemplateEntry>((t, _) => TemplateRow(t), true);
        TextureList.ItemTemplate = new FuncDataTemplate<TextureEntry>((t, _) => TextureRow(t), true);

        OpenFolderButton.Click += OnOpenFolder;
        OpenZipButton.Click += OnOpenZip;

        SaveWindowButton.Click += OnSaveWindow;
        SaveChangedButton.Click += OnSaveChanged;
        ExportZipButton.Click += OnExportZip;
        ReportButton.Click += OnReport;
        SettingsButton.Click += OnSettings;
        TestValueButton.Click += OnTestValues;

        NewWindowButton.Click += OnNewWindow;
        NewTemplateButton.Click += OnNewTemplate;
        NewTextureButton.Click += OnNewTexture;

        FilterBox.TextChanged += (_, _) => FillCurrentList();
        WindowList.SelectionChanged += OnWindowSelected;
        TemplateList.SelectionChanged += OnTemplateSelected;
        TextureList.SelectionChanged += OnTextureSelected;

        WindowsTab.Click += (_, _) => ShowList(ListPane.Windows);
        TemplatesTab.Click += (_, _) => ShowList(ListPane.Templates);
        TexturesTab.Click += (_, _) => ShowList(ListPane.Textures);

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

        // The right mouse button, on the two places an element is visible.
        // DAoCEd puts its control actions here (fillPreviewPopup); the HTML
        // original has no context menu at all.
        Preview.ContextRequested += (_, e) => OpenElementMenu(Preview, Preview.Selected?.Def, e);
        ElementTree.ContextRequested += (_, e) =>
            OpenElementMenu(ElementTree, ElementTree.SelectedNode as XElement, e);

        PropertiesTab.Click += (_, _) => ShowPane(properties: true);
        TreeTab.Click += (_, _) => ShowPane(properties: false);
        ElementTree.ElementPicked += (_, def) => SelectElement(def, fromPreview: false);
        ElementTree.NodePicked += (_, _) => UpdateControlButtons();

        AddControlButton.Click += OnAddControl;
        AddCommentButton.Click += OnAddComment;
        EditControlButton.Click += OnEditControl;
        DeleteControlButton.Click += OnDeleteControl;

        Properties.Confirm = ConfirmDeleteAsync;
        Properties.Changed += OnEdited;

        TemplateInspector.Confirm = ConfirmDeleteAsync;
        TemplateInspector.Changed += OnTemplateEdited;
        TemplateInspector.WindowRequested += (_, win) => GoToWindow(win);
        TextureInspector.TemplateRequested += (_, name) => GoToTemplate(name);
        TextureInspector.EditRequested += async (_, t) => await EditTextureAsync(t);
        TextureInspector.DeleteRequested += async (_, t) => await DeleteTextureAsync(t);

        ApplySettings();

        // The stage bar is the settings, so it writes back to them. Attached
        // after ApplySettings, or setting the boxes would count as an edit.
        ZoomSlider.ValueChanged += (_, _) => _settings.Zoom = (int)ZoomSlider.Value;
        GridCheck.IsCheckedChanged += (_, _) => _settings.ShowGrid = GridCheck.IsChecked == true;
        BackgroundCheck.IsCheckedChanged += (_, _) =>
            _settings.ShowBackdrop = BackgroundCheck.IsChecked == true;
        SampleDataCheck.IsCheckedChanged += (_, _) =>
            _settings.ShowSampleData = SampleDataCheck.IsChecked == true;
        MissingCheck.IsCheckedChanged += (_, _) =>
            _settings.MarkMissing = MissingCheck.IsChecked == true;
        ZonesCheck.IsCheckedChanged += (_, _) => _settings.ShowZones = ZonesCheck.IsChecked == true;

        // The pane widths are read back rather than watched: a GridSplitter
        // writes straight into the column and raises nothing worth subscribing
        // to, and only the width the window closes with is of interest.
        Closed += (_, _) =>
        {
            _settings.ListPaneWidth = (int)Panes.ColumnDefinitions[0].ActualWidth;
            _settings.InspectorPaneWidth = (int)Panes.ColumnDefinitions[4].ActualWidth;
            _settings.Save();
        };

        // Opening from the constructor would be too early: setting
        // ListBox.SelectedIndex before the control is attached to the visual
        // tree does not survive the first layout pass, and the window that got
        // picked afterwards was whichever one the list happened to land on.
        //
        // The command line wins over the remembered package: it is what a file
        // manager's "open with" hands over, and it was asked for just now.
        string? start = initialPackage
                        ?? (_settings.ReopenLastPackage ? _settings.LastPackage : null);
        if (start is not null) Opened += (_, _) => OpenPath(start);
    }

    // -----------------------------------------------------------------
    // Settings (DAoCEd's SettingsAction)
    // -----------------------------------------------------------------

    /// <summary>
    /// Put the settings onto the controls. This deliberately runs before the
    /// handlers that write the stage bar back are attached — otherwise
    /// restoring a value would count as the user changing it. The handlers that
    /// only act on it (redraw, zoom) are attached earlier and are meant to
    /// fire here.
    /// </summary>
    private void ApplySettings()
    {
        ZoomSlider.Value = Math.Clamp(_settings.Zoom, ZoomSlider.Minimum, ZoomSlider.Maximum);
        GridCheck.IsChecked = _settings.ShowGrid;
        BackgroundCheck.IsChecked = _settings.ShowBackdrop;
        SampleDataCheck.IsChecked = _settings.ShowSampleData;
        MissingCheck.IsChecked = _settings.MarkMissing;
        ZonesCheck.IsChecked = _settings.ShowZones;

        // Clamped rather than trusted: the file can be edited by hand, and a
        // pane wider than the window would leave no stage at all.
        Panes.ColumnDefinitions[0].Width =
            new GridLength(Math.Clamp(_settings.ListPaneWidth, 170, 600));
        Panes.ColumnDefinitions[4].Width =
            new GridLength(Math.Clamp(_settings.InspectorPaneWidth, 200, 700));

        ApplyLook();
    }

    /// <summary>The colours and the backdrop picture — what the dialog changes.</summary>
    private void ApplyLook()
    {
        Preview.StageOverride = _settings.StageColor is null ? null
            : new SolidColorBrush(ToAvalonia(SettingsDialog.Parse(_settings.StageColor, default)));

        Preview.SelectionColor = ToAvalonia(SettingsDialog.Parse(
            _settings.SelectionColor, new SkiaSharp.SKColor(255, 80, 60)));

        Preview.Backdrop = LoadBackdrop(_settings.BackdropImage);
    }

    private static Color ToAvalonia(SkiaSharp.SKColor c) => Color.FromRgb(c.Red, c.Green, c.Blue);

    /// <summary>
    /// The backdrop picture, or null. A path that leads nowhere or to something
    /// Avalonia cannot decode falls back to the painted stand-in rather than
    /// taking the window down — it is decoration.
    /// </summary>
    private IImage? LoadBackdrop(string? path)
    {
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path)) return null;
        try
        {
            return new Avalonia.Media.Imaging.Bitmap(path);
        }
        catch (Exception)
        {
            StatusText.Text = "Could not read the backdrop image: " + path;
            return null;
        }
    }

    private async void OnSettings(object? sender, RoutedEventArgs e)
    {
        if (await SettingsDialog.EditAsync(this, _settings) is not Core.Settings.AppSettings edited)
            return;

        _settings = edited;
        ApplyLook();

        StatusText.Text = _settings.Save()
            ? "Settings saved."
            : $"Settings could not be written to {Core.Settings.AppSettings.DefaultPath}.";
    }

    /// <summary>
    /// What an adapter reports while the preview draws (DAoCEd's
    /// <c>AdapterEditDialog</c>). They belong to the session, not to the
    /// package: a value typed to try a bar out is not a property of the UI.
    /// </summary>
    private readonly Core.Reference.TestValues _testValues = new();

    /// <summary>
    /// Open the test value editor. It stays open and redraws on every change —
    /// a bar is judged by watching it move, not by closing a dialog first.
    /// </summary>
    private async void OnTestValues(object? sender, RoutedEventArgs e)
    {
        if (_context is null) return;

        await TestValueDialog.ShowAsync(this, Core.Reference.ReferenceData.Default, _testValues,
            () =>
            {
                _context.Reference = _testValues.Apply(Core.Reference.ReferenceData.Default);
                RenderCurrent(Preview.Selected?.Def);
            });

        StatusText.Text = _testValues.IsEmpty
            ? "No test values set — the preview is back on the reference data."
            : $"{_testValues.Count} adapters carry a test value.";
    }

    /// <summary>
    /// The question in front of a deletion, which DAoCEd lets you turn off
    /// ("Warn before deleting nodes"). The guard against losing unsaved changes
    /// is deliberately not covered by it: that one is about work already done.
    /// </summary>
    private Task<bool> ConfirmDeleteAsync(string question) =>
        _settings.WarnBeforeDeleting ? AskAsync(question) : Task.FromResult(true);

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
        if (!await ConfirmDiscardAsync()) return;

        var folders = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
        {
            Title = "Choose a UI package folder",
            AllowMultiple = false,
            SuggestedStartLocation = await StartFolderAsync(),
        });
        if (folders.FirstOrDefault()?.TryGetLocalPath() is not string path) return;

        LoadPackage(() => PackageLoader.LoadFromDirectory(path), path);
    }

    private async void OnOpenZip(object? sender, RoutedEventArgs e)
    {
        if (!await ConfirmDiscardAsync()) return;

        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Choose a UI package (ZIP)",
            AllowMultiple = false,
            SuggestedStartLocation = await StartFolderAsync(),
            FileTypeFilter = new[]
            {
                new FilePickerFileType("ZIP archive") { Patterns = new[] { "*.zip" } },
            },
        });
        if (files.FirstOrDefault()?.TryGetLocalPath() is not string path) return;

        LoadPackage(() => PackageLoader.LoadFromZip(path), path);
    }

    /// <summary>
    /// Where a picker opens: the package folder from the settings (DAoCEd's
    /// <c>CustomDir</c>), or wherever the platform would have started.
    /// </summary>
    private async Task<IStorageFolder?> StartFolderAsync()
    {
        if (string.IsNullOrWhiteSpace(_settings.PackageFolder)) return null;
        if (!Directory.Exists(_settings.PackageFolder)) return null;
        return await StorageProvider.TryGetFolderFromPathAsync(_settings.PackageFolder);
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
            _reachable = IncludeChain.Reachable(pkg);

            // The test values belong to the session, not to the package: the
            // adapters are the game's and are the same in every package.
            _context = new RenderContext(pkg, _options,
                _testValues.Apply(Core.Reference.ReferenceData.Default));
            _current = null;
            _currentTemplate = null;
            _lastFilter = null;          // a new package always rebuilds the list
            WindowList.ItemsSource = null;
            TemplateList.ItemsSource = null;
            TextureList.ItemsSource = null;
            Preview.Show(null);
            ElementTree.Fill(null, null);
            Properties.Show(null, null, null);
            TemplateInspector.Show(null, null);
            TextureInspector.Show(null, null);

            _inspector = Inspector.Element;
            ShowList(ListPane.Windows);

            // Show something straight away — the original also jumps to
            // windows[0] once a package is in.
            int wanted = _wantedWindow is null ? 0 : IndexOfWindow(_wantedWindow);
            _wantedWindow = null;
            if (WindowList.ItemCount > 0)
                WindowList.SelectedIndex = Math.Max(0, wanted);

            // …unless the command line asked for one of the other two panes.
            if (_wantedTemplate is not null) GoToTemplate(_wantedTemplate);
            else if (_wantedTexture is not null) GoToTexture(_wantedTexture);
            _wantedTemplate = _wantedTexture = null;

            StatusText.Text =
                $"{pkg.Windows.Count} windows · {pkg.ByNameLc.Count} templates · " +
                $"{pkg.Textures.Count} textures · {pkg.Fonts.Count} fonts — " +
                $"{System.IO.Path.GetFileName(source.TrimEnd('/', '\\'))}";

            // Only a package that really loaded is worth reopening next time.
            _settings.LastPackage = source;
        }
        catch (Exception ex)
        {
            StatusText.Text = "Could not load package: " + ex.Message;
        }

        UpdateSaveButtons();
    }

    // -----------------------------------------------------------------
    // Saving and export
    // -----------------------------------------------------------------

    /// <summary>
    /// Which buttons make sense right now. The original disables <c>#bSave</c>
    /// and <c>#bZip</c> until something is dirty; the export stays available,
    /// because turning a folder package into a ZIP is worth doing without an
    /// edit in it.
    /// </summary>
    private void UpdateSaveButtons()
    {
        bool loaded = _package is not null;
        bool changed = loaded && PackageWriter.ChangedFiles(_package!).Count > 0;

        SaveWindowButton.IsEnabled = loaded && _current is not null;
        SaveChangedButton.IsEnabled = changed;
        ExportZipButton.IsEnabled = loaded;
        ReportButton.IsEnabled = loaded && !_reportRunning;
        TestValueButton.IsEnabled = loaded;

        // Creating needs a file to create in. The original asks whether any
        // window is loaded, which is not the same question — a package whose
        // XML failed to parse has no document to write into either.
        bool writable = loaded && _package!.Docs.Count > 0;
        NewTemplateButton.IsEnabled = writable;
        NewTextureButton.IsEnabled = writable;

        // The client knows twenty custom windows by name and no more. Once they
        // are all in the package there is nothing to offer, so the reason goes
        // on the button rather than into a message box after the click (which
        // is what DAoCEd does).
        int free = writable ? PackageEditor.FreeCustomNames(_package!).Count : 0;
        NewWindowButton.IsEnabled = writable && free > 0;
        ToolTip.SetTip(NewWindowButton, writable && free == 0
            ? $"All {PackageEditor.MaxCustomWindows} custom windows the client knows are in this package."
            : "Create a custom window in a file of its own");
    }

    // -----------------------------------------------------------------
    // Creating a template and binding a texture
    // -----------------------------------------------------------------

    /// <summary>
    /// Which file a created template or texture goes into: the one the current
    /// window lives in, else the first the package has. The original does the
    /// same (<c>cur||windows[0]</c>) — and it is the right guess, because the
    /// file you are looking at is the one you are working in.
    /// </summary>
    private XDocument? TargetDoc()
    {
        if (_package is null) return null;
        if (_current is not null) return _current.Doc;
        return _package.Docs.Values.FirstOrDefault();
    }

    /// <summary>
    /// Create a window (DAoCEd's <c>AddWindowAction</c>). The HTML original has
    /// nothing of the kind — a browser cannot put a new file into a package.
    ///
    /// <para>The file is announced in the package's include list along the way;
    /// without that the window would be in the editor and never in the game.
    /// When there is no list to write into it is said, not refused — DAoCEd
    /// throws the whole window away instead.</para>
    /// </summary>
    private async void OnNewWindow(object? sender, RoutedEventArgs e)
    {
        if (_package is null || _package.Docs.Count == 0) return;
        var pkg = _package;

        if (await NewWindowDialog.AskAsync(this, pkg) is not NewWindowAnswer answer) return;

        try
        {
            var made = PackageEditor.CreateWindow(
                pkg, answer.Name, answer.Width, answer.Height, answer.Background,
                _settings.TagLine);

            // The create announces the file in the include list, so the
            // "not included" marks are out of date.
            _reachable = IncludeChain.Reachable(pkg);

            FillWindowList(force: true);
            GoToWindow(made);
            UpdateSaveButtons();

            string host = PackageEditor.IncludeHost(pkg) is string h
                ? $"announced in {System.IO.Path.GetFileName(pkg.PathOf(h))}"
                : "NOT announced anywhere — the package has no include list, so the game will not load it";
            StatusText.Text =
                $"Created “{made.Id}” in {pkg.PathOf(made.File)}, {host} — not saved yet.";
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            StatusText.Text = ex.Message;
        }
    }

    /// <summary>
    /// Create a template (<c>#bNewTpl</c>, DAoCEd's <c>AddTemplateAction</c>):
    /// pick the type, name it, and go to it on the template pane.
    ///
    /// <para>The type comes from the package rather than from a list of the
    /// forty-odd types — see <see cref="ChoiceList.TemplateTypes"/>.</para>
    /// </summary>
    private async void OnNewTemplate(object? sender, RoutedEventArgs e)
    {
        if (_package is null || TargetDoc() is not XDocument doc) return;
        var pkg = _package;

        string? type = await PickerDialog.PickAsync(
            this, "What kind of template?", ChoiceList.TemplateTypes(pkg), null);
        if (type is null) return;

        string shortType = type.EndsWith("Template", StringComparison.Ordinal)
            ? type[..^"Template".Length]
            : type;

        string? name = await PromptDialog.AskAsync(
            this,
            "New template",
            $"Name for the new {shortType} template. It is what the XML will refer to it by.",
            "my_" + shortType.ToLowerInvariant(),
            v => TemplateCatalog.NameTaken(pkg, v)
                ? "A template of that name is already in the package."
                : null);
        if (name is null) return;

        try
        {
            var made = TemplateCatalog.Create(pkg, doc, type, name);

            GoToTemplate(made.Name);
            UpdateSaveButtons();
            StatusText.Text =
                $"Created “{made.Name}” ({made.ShortType}) in " +
                $"{System.IO.Path.GetFileName(pkg.PathOf(PackageEditor.FileOf(pkg, made.Node) ?? ""))} " +
                "— not saved yet.";
        }
        catch (ArgumentException ex)
        {
            StatusText.Text = ex.Message;
        }
    }

    /// <summary>
    /// Declare a texture (<c>#mAsset</c>, DAoCEd's <c>AddAssetAction</c>): a
    /// name and the file it stands for, so the XML can refer to it.
    ///
    /// <para>Whether that file is really in the package is checked and said,
    /// not enforced: a texture may point into the game folder (SKILL §4), and a
    /// binding may be written before the file is copied in. The original takes
    /// any string at all and says nothing, and the element then stays empty in
    /// the game.</para>
    /// </summary>
    private async void OnNewTexture(object? sender, RoutedEventArgs e)
    {
        if (_package is null || TargetDoc() is not XDocument doc) return;
        var pkg = _package;

        // One dialog for the name and the file, with a real file picker behind
        // the "…" — DAoCEd's Ressourcen dialog. The original asks for both with
        // a prompt(), because a browser cannot look at the disk.
        var answer = await TextureFileDialog.AskAsync(
            this, pkg, null, "my_texture", SuggestedTexturePath(pkg, "my_texture"), PackageRoot());
        if (answer is null) return;

        try
        {
            var made = TextureCatalog.Create(pkg, doc, answer.Name, answer.File);

            GoToTexture(made.Name);
            UpdateSaveButtons();
            StatusText.Text = TextureCatalog.FileInPackage(pkg, made.Path)
                ? $"Bound “{made.Name}” to {made.Path} — not saved yet."
                : $"Bound “{made.Name}” to {made.Path}, but no such file is in the package — " +
                  "the element will stay empty in the game unless it comes from the game folder.";
        }
        catch (ArgumentException ex)
        {
            StatusText.Text = ex.Message;
        }
    }

    /// <summary>
    /// The folder the package was loaded from, or null for a ZIP. It is what a
    /// chosen file path is made relative to, and where the picker starts.
    /// </summary>
    private string? PackageRoot() =>
        _settings.LastPackage is string p && Directory.Exists(p) ? p : null;

    /// <summary>
    /// Change a texture's name or the file behind it (DAoCEd's "Ressourcen ·
    /// Ändern"). A rename carries every &lt;TextureName&gt; in the package with
    /// it, and the count is said — renaming the declaration alone would leave
    /// every template that named it drawing nothing.
    /// </summary>
    private async Task EditTextureAsync(TextureEntry? entry)
    {
        if (_package is null || entry is null) return;
        var pkg = _package;

        var answer = await TextureFileDialog.AskAsync(
            this, pkg, entry.Name, entry.Name, entry.Path, PackageRoot());
        if (answer is null) return;

        try
        {
            var (now, renamed) = TextureCatalog.Edit(pkg, entry.Name, answer.Name, answer.File);

            FillTextureList();
            GoToTexture(now.Name);
            RenderCurrent(Preview.Selected?.Def);
            UpdateSaveButtons();

            StatusText.Text = renamed > 0
                ? $"“{entry.Name}” is now “{now.Name}” — {renamed} references followed it."
                : $"“{now.Name}” now points at {now.Path}.";
        }
        catch (ArgumentException ex)
        {
            StatusText.Text = ex.Message;
        }
    }

    /// <summary>
    /// Remove a texture declaration. The references are left alone on purpose
    /// (see <see cref="TextureCatalog.Delete"/>) and how many now dangle is
    /// said, because that is what the inspection report will report.
    /// </summary>
    private async Task DeleteTextureAsync(TextureEntry? entry)
    {
        if (_package is null || entry is null) return;
        var pkg = _package;

        string what = entry.Uses > 0
            ? $"Delete the texture “{entry.Name}”? {entry.Uses} references name it, and they "
              + "will stay behind pointing at nothing."
            : $"Delete the texture “{entry.Name}”?";
        if (!await ConfirmDeleteAsync(what)) return;

        try
        {
            int dangling = TextureCatalog.Delete(pkg, entry.Name);

            TextureInspector.Show(_context, null);
            FillTextureList();
            RenderCurrent(Preview.Selected?.Def);
            UpdateSaveButtons();

            StatusText.Text = dangling > 0
                ? $"Deleted “{entry.Name}”. {dangling} references now name an undeclared texture."
                : $"Deleted “{entry.Name}”.";
        }
        catch (ArgumentException ex)
        {
            StatusText.Text = ex.Message;
        }
    }

    /// <summary>
    /// Where a texture of this package is likely to live: the folder its other
    /// textures are in. The original suggests a fixed
    /// <c>custom/Assets/Textures/</c>, which is right for the package it was
    /// written against and wrong for the next one.
    /// </summary>
    private static string SuggestedTexturePath(Package pkg, string name)
    {
        string folder = pkg.Textures.Values
            .Select(p => p.Replace('\\', '/'))
            .Select(p => p.LastIndexOf('/') is var i && i > 0 ? p[..(i + 1)] : "")
            .FirstOrDefault(p => p.Length > 0) ?? "custom/Assets/Textures/";

        return folder + (name.Length > 0 ? name : "my_texture") + ".tga";
    }

    /// <summary>The report draws the whole package; a second run in parallel
    /// would use the same caches from two threads.</summary>
    private bool _reportRunning;

    /// <summary>
    /// The inspection report (<c>#bReport</c>). It draws every window, because
    /// the missing textures are only known once something has tried to load
    /// them — which is why the original's report knows only about the windows
    /// somebody opened.
    ///
    /// <para>That takes a few seconds on a real package, so it runs off the UI
    /// thread. It builds a render context of its own and touches nothing the
    /// preview is using.</para>
    /// </summary>
    private async void OnReport(object? sender, RoutedEventArgs e)
    {
        if (_package is null || _reportRunning) return;

        var pkg = _package;
        _reportRunning = true;
        UpdateSaveButtons();
        StatusText.Text = "Inspecting the package…";

        try
        {
            var report = await Task.Run(() => InspectionReport.Build(pkg));

            // The package may have been swapped while it ran.
            if (!ReferenceEquals(pkg, _package)) return;

            StatusText.Text = report.Summary;
            await ReportDialog.ShowAsync(this, report);
        }
        catch (Exception ex)
        {
            StatusText.Text = "Could not build the report: " + ex.Message;
        }
        finally
        {
            _reportRunning = false;
            UpdateSaveButtons();
        }
    }

    /// <summary>
    /// Ask before throwing unsaved changes away — the guard the original puts
    /// in front of reloading and of a new project (lines 3264, 3283).
    /// </summary>
    /// <returns>Whether to carry on.</returns>
    private async Task<bool> ConfirmDiscardAsync()
    {
        if (_package is null) return true;

        int files = PackageWriter.ChangedFiles(_package).Count;
        if (files == 0) return true;

        return await AskAsync(
            $"{files} changed {(files == 1 ? "file has" : "files have")} not been saved. " +
            "Loading another package throws those changes away. Continue?");
    }

    /// <summary>
    /// Write the file the selected window lives in. A file usually holds
    /// several windows, so the message says how many went with it — the
    /// original hands the file over silently and its name alone does not tell
    /// you that the neighbours were written too.
    /// </summary>
    private async void OnSaveWindow(object? sender, RoutedEventArgs e)
    {
        if (_package is null || _current is null) return;

        string suggested = System.IO.Path.GetFileName(_package.PathOf(_current.File));
        var target = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Save the file of this window",
            SuggestedFileName = suggested,
            DefaultExtension = "xml",
            FileTypeChoices = new[]
            {
                new FilePickerFileType("XML file") { Patterns = new[] { "*.xml" } },
            },
        });
        if (target?.TryGetLocalPath() is not string path) return;

        string file = _current.File;
        int windows = _package.Windows.Count(w => w.File == file);

        Save(() =>
        {
            PackageWriter.SaveFileAs(_package, file, path);
            return $"Saved: {System.IO.Path.GetFileName(path)} " +
                   $"({windows} {(windows == 1 ? "window" : "windows")})";
        });
    }

    /// <summary>
    /// Write every changed file into a folder, keeping the package's structure.
    /// Choosing the package's own folder overwrites the originals, which is
    /// what "save my edits" means.
    /// </summary>
    private async void OnSaveChanged(object? sender, RoutedEventArgs e)
    {
        if (_package is null) return;

        var folders = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
        {
            Title = "Where should the changed files go?",
            AllowMultiple = false,
        });
        if (folders.FirstOrDefault()?.TryGetLocalPath() is not string dir) return;

        Save(() =>
        {
            var written = PackageWriter.SaveChanged(_package, dir);
            return written.Count switch
            {
                0 => "Nothing to save.",
                1 => $"Saved: {written[0]}",
                _ => $"Saved {written.Count} files into {System.IO.Path.GetFileName(dir)}",
            };
        });
    }

    /// <summary>
    /// The whole package as a ZIP — what a player installs, and the one thing
    /// the browser version could not do: without a ZIP library it downloads the
    /// changed files one at a time (<c>#bZip</c>).
    /// </summary>
    private async void OnExportZip(object? sender, RoutedEventArgs e)
    {
        if (_package is null) return;

        var target = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Export the package",
            SuggestedFileName = "ui-package.zip",
            DefaultExtension = "zip",
            FileTypeChoices = new[]
            {
                new FilePickerFileType("ZIP archive") { Patterns = new[] { "*.zip" } },
            },
        });
        if (target?.TryGetLocalPath() is not string path) return;

        Save(() =>
        {
            PackageWriter.SaveZip(_package, path);
            return $"Exported: {System.IO.Path.GetFileName(path)} " +
                   $"({_package.Files.Count} files)";
        });
    }

    /// <summary>
    /// Run a save, report it, and put the window list and the buttons back in
    /// step — the dirty dots are cleared by the writer, and nothing else
    /// notices that on its own.
    /// </summary>
    private void Save(Func<string> action)
    {
        try
        {
            StatusText.Text = action();
        }
        catch (Exception ex)
        {
            // A full disk, a read-only folder, a path that vanished. Losing the
            // dirty marks over it would be the worse outcome, and the writer
            // only clears them once it is through.
            StatusText.Text = "Could not save: " + ex.Message;
        }

        FillWindowList(force: true);
        UpdateSaveButtons();
    }

    /// <summary>One row of the window list: the name, its file, a dot when it is dirty.</summary>
    private Control WindowRow(WindowDef w)
    {
        // A DockPanel, not a row of boxes: the file name is the part that may
        // give way when the pane is narrow, and the two marks must not.
        var panel = new DockPanel();

        var dot = new TextBlock
        {
            Text = w.Dirty ? "•" : "",
            Foreground = Brush.Parse("#c8a04a"),
            Width = 10,
            VerticalAlignment = VerticalAlignment.Center,
        };
        DockPanel.SetDock(dot, Dock.Left);
        panel.Children.Add(dot);

        var id = new TextBlock
        {
            Text = w.Id,
            Margin = new Thickness(0, 0, 6, 0),
            VerticalAlignment = VerticalAlignment.Center,
        };
        DockPanel.SetDock(id, Dock.Left);
        panel.Children.Add(id);

        /* The window is in this editor and not in the game: no <Include>
           names its file, so the client never opens it (SKILL §4). DAoCEd
           builds its list from the chain and therefore does not show these at
           all — which is exactly the question base.xml raised. */
        if (!IncludeChain.Reaches(_reachable, w))
        {
            var mark = new TextBlock
            {
                Text = "not included",
                Foreground = Brush.Parse("#a8823c"),
                FontSize = 10.5,
                Margin = new Thickness(6, 0, 0, 0),
                VerticalAlignment = VerticalAlignment.Center,
            };
            ToolTip.SetTip(mark, $"No <Include> names {System.IO.Path.GetFileName(w.File)}, " +
                                 "so the game never loads this window.");
            DockPanel.SetDock(mark, Dock.Right);
            panel.Children.Add(mark);
        }

        panel.Children.Add(new TextBlock
        {
            Text = System.IO.Path.GetFileName(w.File),
            Foreground = Brush.Parse("#6d6355"),
            FontSize = 10.5,
            TextTrimming = TextTrimming.CharacterEllipsis,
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
        SetCount(rows.Count, _package.Windows.Count, "windows");

        if (keep is not null)
        {
            int back = rows.FindIndex(w => ReferenceEquals(w, keep));
            if (back >= 0) WindowList.SelectedIndex = back;
        }
    }

    // -----------------------------------------------------------------
    // The three lists on the left
    // -----------------------------------------------------------------

    /// <summary>
    /// Switch the left-hand list (<c>switchPanel</c> in the original). The
    /// filter box is shared by all three, which is why its watermark says which
    /// list it is filtering.
    /// </summary>
    private void ShowList(ListPane pane)
    {
        _listPane = pane;

        WindowsTab.IsChecked = pane == ListPane.Windows;
        TemplatesTab.IsChecked = pane == ListPane.Templates;
        TexturesTab.IsChecked = pane == ListPane.Textures;

        WindowList.IsVisible = pane == ListPane.Windows;
        TemplateList.IsVisible = pane == ListPane.Templates;
        TextureList.IsVisible = pane == ListPane.Textures;

        FilterBox.Watermark = pane switch
        {
            ListPane.Templates => "Filter templates…",
            ListPane.Textures => "Filter textures…",
            _ => "Filter windows…",
        };

        FillCurrentList();
    }

    private void FillCurrentList()
    {
        switch (_listPane)
        {
            case ListPane.Templates: FillTemplateList(); break;
            case ListPane.Textures: FillTextureList(); break;
            default: FillWindowList(); break;
        }
    }

    /// <summary>"shown / all", the count of the original (<c>#wcount</c>).</summary>
    private void SetCount(int shown, int all, string what) =>
        ListCount.Text = shown == all ? $"{all} {what}" : $"{shown} / {all} {what}";

    /// <summary>One row of the template list: the name, and its type beside it.</summary>
    private static Control TemplateRow(TemplateEntry t) => Row(t.Name, t.ShortType);

    /// <summary>
    /// One row of the texture list: the name, and how often it is used. The
    /// original writes a dash for "never" — worth keeping, because an unused
    /// texture is usually a leftover.
    /// </summary>
    private static Control TextureRow(TextureEntry t) => Row(t.Name, t.Uses > 0 ? $"{t.Uses}×" : "—");

    private static Control Row(string text, string note)
    {
        var panel = new DockPanel();

        var hint = new TextBlock
        {
            Text = note,
            Foreground = Brush.Parse("#6d6355"),
            FontSize = 10.5,
            Margin = new Thickness(8, 0, 0, 0),
            VerticalAlignment = VerticalAlignment.Center,
        };
        DockPanel.SetDock(hint, Dock.Right);

        panel.Children.Add(hint);
        panel.Children.Add(new TextBlock
        {
            Text = text,
            TextTrimming = TextTrimming.CharacterEllipsis,
            VerticalAlignment = VerticalAlignment.Center,
        });
        return panel;
    }

    /// <summary>
    /// The template list (<c>drawTplList</c>), sorted by type and then by name.
    ///
    /// <para>The original puts a sticky heading in front of each type; here the
    /// type stands on the row itself. It survives a filter that mixes types —
    /// which is exactly when knowing the type matters — and a row stays one
    /// item, so the list can virtualise a thousand of them.</para>
    /// </summary>
    private void FillTemplateList()
    {
        if (_package is null) return;

        var keep = TemplateList.SelectedItem as TemplateEntry;

        var all = TemplateCatalog.All(_package);
        var rows = TemplateCatalog.Filter(all, FilterBox.Text).ToList();

        TemplateList.ItemsSource = rows;
        SetCount(rows.Count, all.Count, "templates");

        if (keep is null) return;
        int back = rows.FindIndex(t => ReferenceEquals(t.Node, keep.Node));
        if (back >= 0) TemplateList.SelectedIndex = back;
    }

    /// <summary>The texture list (<c>drawTexList</c>).</summary>
    private void FillTextureList()
    {
        if (_package is null) return;

        var keep = TextureList.SelectedItem as TextureEntry;

        var all = TextureCatalog.All(_package);
        var rows = TextureCatalog.Filter(all, FilterBox.Text).ToList();

        TextureList.ItemsSource = rows;
        SetCount(rows.Count, all.Count, "textures");

        if (keep is null) return;
        int back = rows.FindIndex(t => t.Name == keep.Name);
        if (back >= 0) TextureList.SelectedIndex = back;
    }

    private void OnTemplateSelected(object? sender, SelectionChangedEventArgs e)
    {
        if (_package is null || TemplateList.SelectedItem is not TemplateEntry t) return;
        if (ReferenceEquals(t, _currentTemplate)) return;

        _currentTemplate = t;
        _inspector = Inspector.Template;
        TemplateInspector.Show(_context, t);
        ShowPane(properties: true);
    }

    private void OnTextureSelected(object? sender, SelectionChangedEventArgs e)
    {
        if (_context is null || TextureList.SelectedItem is not TextureEntry t) return;

        _inspector = Inspector.Texture;
        TextureInspector.Show(_context, t);
        ShowPane(properties: true);
    }

    /// <summary>
    /// Go to a window from elsewhere — the "used in" buttons of the template
    /// editor. The original does the same (line 3012).
    /// </summary>
    private void GoToWindow(WindowDef win)
    {
        ShowList(ListPane.Windows);

        // The filter may be hiding it: it is shared with the list that was
        // just showing, and a template query rarely matches a window name.
        if (WindowList.ItemsSource is not IEnumerable<WindowDef> rows
            || !rows.Contains(win))
        {
            FilterBox.Text = "";
            FillWindowList(force: true);
        }

        WindowList.SelectedItem = win;
        _inspector = Inspector.Element;
        Properties.Show(_context, win, null);
        ShowPane(properties: true);
    }

    /// <summary>
    /// Go to a template by name — a frame on the texture preview was clicked.
    /// </summary>
    private void GoToTemplate(string name)
    {
        if (_package is null) return;

        ShowList(ListPane.Templates);

        if (TemplateList.ItemsSource is not IEnumerable<TemplateEntry> rows
            || !rows.Any(t => t.Name == name))
        {
            FilterBox.Text = "";
            FillTemplateList();
            rows = TemplateList.ItemsSource as IEnumerable<TemplateEntry> ?? Array.Empty<TemplateEntry>();
        }

        var hit = rows.FirstOrDefault(t => t.Name == name);
        if (hit is not null) TemplateList.SelectedItem = hit;
    }

    /// <summary>Go to a texture by name.</summary>
    private void GoToTexture(string name)
    {
        if (_package is null) return;

        ShowList(ListPane.Textures);

        if (TextureList.ItemsSource is not IEnumerable<TextureEntry> rows
            || !rows.Any(t => string.Equals(t.Name, name, StringComparison.OrdinalIgnoreCase)))
        {
            FilterBox.Text = "";
            FillTextureList();
            rows = TextureList.ItemsSource as IEnumerable<TextureEntry> ?? Array.Empty<TextureEntry>();
        }

        var hit = rows.FirstOrDefault(t => string.Equals(t.Name, name, StringComparison.OrdinalIgnoreCase));
        if (hit is not null) TextureList.SelectedItem = hit;
    }

    /// <summary>
    /// A template was edited. The current window is drawn again — it may well
    /// be using this very template — and the file is already marked, so the
    /// save buttons have to be asked again.
    /// </summary>
    private void OnTemplateEdited(object? sender, TemplateEditEventArgs e)
    {
        _currentTemplate = e.Entry;

        if (e.ListChanged)
        {
            FillTemplateList();
            if (e.Entry is not null) TemplateList.SelectedItem =
                (TemplateList.ItemsSource as IEnumerable<TemplateEntry>)
                ?.FirstOrDefault(t => ReferenceEquals(t.Node, e.Entry.Node));
        }

        RenderCurrent(Preview.Selected?.Def);
        UpdateSaveButtons();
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

        // A template or a texture may have been under inspection; the window
        // that was just picked is what the right-hand side is about now.
        _inspector = Inspector.Element;
        if (PropertiesTab.IsChecked == true) ShowPane(properties: true);

        UpdateSaveButtons();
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
        UpdateControlButtons();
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

    /// <summary>
    /// Switch the right-hand side between the inspector and the element tree
    /// (<c>switchInsp</c>). Which inspector that is depends on what was picked
    /// last — an element, a template or a texture.
    /// </summary>
    private void ShowPane(bool properties)
    {
        PropertiesTab.IsChecked = properties;
        TreeTab.IsChecked = !properties;
        ElementTree.IsVisible = !properties;
        ControlsBar.IsVisible = !properties;

        Properties.IsVisible = properties && _inspector == Inspector.Element;
        TemplateInspector.IsVisible = properties && _inspector == Inspector.Template;
        TextureInspector.IsVisible = properties && _inspector == Inspector.Texture;

        UpdateControlButtons();
    }

    /// <summary>
    /// Put the selection on one element, wherever it came from. The preview,
    /// the tree and the editor always show the same node — the original does
    /// the same when a tree row is clicked.
    /// </summary>
    private void SelectElement(XElement? def, bool fromPreview)
    {
        // Whatever inspector was showing, an element was just picked. The
        // element tree stays if it was up: clicking in the preview does not
        // switch panes in the original either — it only refills the inspector
        // behind it.
        _inspector = Inspector.Element;
        if (PropertiesTab.IsChecked == true) ShowPane(properties: true);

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

    // -----------------------------------------------------------------
    // The Controls toolbar (DAoCEd: Add / Edit / Delete / Comment)
    // -----------------------------------------------------------------

    /// <summary>
    /// The right-click menu, built for whatever is under the pointer. Built
    /// fresh every time rather than kept on the control: half its entries
    /// depend on the element (Show against Hide, Paste against nothing in the
    /// clipboard), and a stale menu is worse than no menu.
    /// </summary>
    private void OpenElementMenu(Control owner, XElement? def, ContextRequestedEventArgs e)
    {
        if (_current is null) return;

        var host = new ElementMenu.Host(
            Redraw: node =>
            {
                _current.Dirty = true;
                RenderCurrent(node as XElement);
                ElementTree.SelectNode(node);
                Properties.Show(_context, _current, node as XElement);
                FillWindowList(force: true);
                UpdateSaveButtons();
            },
            Rebuild: picked =>
            {
                SelectElement(picked, fromPreview: false);
                ShowPane(properties: true);
            },
            AddControl: () => OnAddControl(this, new RoutedEventArgs()),
            AddComment: () => OnAddComment(this, new RoutedEventArgs()),
            Settings: () => OnSettings(this, new RoutedEventArgs()),
            ConfirmDelete: ConfirmDeleteAsync);

        var menu = ElementMenu.Build(def, Properties, host);
        menu.Open(owner);
        e.Handled = true;
    }

    private void UpdateControlButtons()
    {
        bool window = _current is not null;
        bool picked = window && ElementTree.SelectedNode is not null;

        AddControlButton.IsEnabled = window;
        AddCommentButton.IsEnabled = window;
        EditControlButton.IsEnabled = picked;
        DeleteControlButton.IsEnabled = picked;
    }

    private async void OnAddControl(object? sender, RoutedEventArgs e)
    {
        if (_current is null) return;

        var types = ControlSchema.Types
            .Select(t => new Choice(t.Name, t.Tag, t.Tag))
            .ToList();

        string? type = await PickerDialog.PickAsync(this, "What kind of control?", types, null);
        if (string.IsNullOrEmpty(type)) return;

        var def = ElementEditor.Create(_current.Node, type, ElementTree.SelectedNode);
        AfterControlEdit(def);

        SelectElement(def, fromPreview: false);
        ShowPane(properties: true);
        StatusText.Text = $"Added a {ControlSchema.NameOf(type)}. It has no size yet, " +
                          "so it stays out of the preview until you give it one.";
    }

    private async void OnAddComment(object? sender, RoutedEventArgs e)
    {
        if (_current is null) return;

        string? text = await PromptDialog.AskAsync(
            this, "Add a comment", "Text of the comment.", "");
        if (text is null) return;

        AfterControlEdit(ElementEditor.CreateComment(_current.Node, text, ElementTree.SelectedNode));
    }

    private async void OnEditControl(object? sender, RoutedEventArgs e)
    {
        switch (ElementTree.SelectedNode)
        {
            case XElement def:
                SelectElement(def, fromPreview: false);
                ShowPane(properties: true);
                break;

            case XComment comment:
                string? text = await PromptDialog.AskAsync(
                    this, "Edit the comment", "Text of the comment.",
                    ElementEditor.CommentText(comment));
                if (text is null) return;

                ElementEditor.SetComment(comment, text);
                AfterControlEdit(comment);
                break;
        }
    }

    private async void OnDeleteControl(object? sender, RoutedEventArgs e)
    {
        if (_current is null || ElementTree.SelectedNode is not XNode node) return;

        string what = node is XComment comment
            ? $"the comment \"{ElementEditor.CommentText(comment)}\""
            : $"this {ControlSchema.NameOf(((XElement)node).Name.LocalName)}";

        if (!await ConfirmDeleteAsync($"Delete {what}?")) return;

        XmlEdit.RemoveWithIndent(node);
        _current.Dirty = true;
        RenderCurrent();
        Properties.Show(_context, _current, null);
        FillWindowList(force: true);
        UpdateSaveButtons();
    }

    /// <summary>Redraw, put the selection back on the node, refresh the marks.</summary>
    private void AfterControlEdit(XNode node)
    {
        if (_current is null) return;

        _current.Dirty = true;
        RenderCurrent(node as XElement ?? Preview.Selected?.Def);
        ElementTree.SelectNode(node);
        FillWindowList(force: true);
        UpdateSaveButtons();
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
            UpdateSaveButtons();
            return;
        }

        RenderCurrent(e.Select);

        // Only the structural actions rebuild the panel. Doing it on every
        // keystroke would take the focus out of the field mid-word.
        if (e.Structure) Properties.Show(_context, _current, e.Select);

        if (e.WindowList) FillWindowList(force: true);

        // Every edit can be the first one — that is when "Save changes"
        // becomes reachable.
        UpdateSaveButtons();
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
