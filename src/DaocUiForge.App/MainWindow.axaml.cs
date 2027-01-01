using System.Text;
using System.Xml.Linq;
using System.Reflection;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using DaocUiForge.Core.Editing;
using DaocUiForge.Core.Ingest;
using DaocUiForge.Core.Inspection;
using DaocUiForge.Core.Model;
using DaocUiForge.Core.Render;
using DaocUiForge.Core.Settings;
using static DaocUiForge.Core.Localization.Strings;

namespace DaocUiForge.App;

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
    /// <summary>
    /// Simulated status effects, in the order of the drop-down. Built rather
    /// than stored in a field: a static one would freeze the labels in whatever
    /// language was current when the class was first touched.
    /// </summary>
    private static (string Label, int Value)[] States() => new[]
    {
        (T("healthy"), 0),
        (T("mesmerized (mez)"), 1),
        (T("diseased (diz)"), 2),
        (T("poisoned"), 3),
        (T("nearsighted"), 4),
        (T("stunned"), 7),
        (T("rooted"), 8),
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

    /// <summary>Which of the lists on the left is showing (<c>panelMode</c>).</summary>
    private enum ListPane
    {
        Windows,
        Templates,
        Textures,
        Fonts,
        Files,
    }

    /// <summary>
    /// Which panel takes the "Properties" side on the right. A template, a
    /// texture, a font and a file are inspected in the same place an element is
    /// — the original writes all of them into <c>#insp</c>.
    /// </summary>
    private enum Inspector
    {
        Element,
        Template,
        Texture,
        Font,
        File,
    }

    private ListPane _listPane = ListPane.Windows;
    private Inspector _inspector = Inspector.Element;

    /// <summary>The template the editor on the right is showing, if any.</summary>
    private TemplateEntry? _currentTemplate;

    /// <summary>The font the panel on the right is showing, if any.</summary>
    private FontEntry? _currentFont;

    /// <summary>The package file the panel on the right is showing, if any.</summary>
    private PackageFile? _currentFile;

    /// <summary>
    /// Which windows are open on the full-screen stage and where — DAoCEd's
    /// <c>WindowStack</c>. Kept here rather than in the preview window, so
    /// leaving it and coming back finds the same arrangement.
    /// </summary>
    private readonly WindowStack _stack = new();

    /// <summary>Which window to select once a package is loaded, if any.</summary>
    private string? _wantedWindow;

    /// <summary>Which template or texture to show instead (command line).</summary>
    private string? _wantedTemplate;

    private string? _wantedTexture;

    private string? _wantedFont;

    private string? _wantedFile;

    /// <summary>The filter the list was last built with (see FillWindowList).</summary>
    private string? _lastFilter;

    /// <summary>
    /// Undo and redo over the package. Neither the original nor DAoCEd has any:
    /// both write straight onto the tree, and until this existed the only way
    /// back was to load the package again and lose the session.
    /// </summary>
    private readonly Core.Editing.UndoStack _undo = new();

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
    /// <param name="initialFont">Font to show, on the font pane.</param>
    /// <param name="initialFile">File to show, on the file pane.</param>
    public MainWindow(string? initialPackage, string? initialWindow = null,
        string? initialTemplate = null, string? initialTexture = null,
        string? initialFont = null, string? initialFile = null)
    {
        _wantedWindow = initialWindow;
        _wantedTemplate = initialTemplate;
        _wantedTexture = initialTexture;
        _wantedFont = initialFont;
        _wantedFile = initialFile;

        InitializeComponent();

        // Behind the plus is the commit the SDK appends.
        VersionText.Text = "v" + typeof(MainWindow).Assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()!.InformationalVersion.Split('+')[0];

        _settings = Core.Settings.AppSettings.Load();
        PackageLoader.CleanCache();

        // Before anything builds a label. Everything below this line asks the
        // catalogue, and everything declared in the XAML is set by
        // ApplyLanguage further down.
        Core.Localization.Strings.Use(_settings.Language);

        StateBox.ItemsSource = States().Select(s => s.Label).ToList();

        // The dirty mark of the original (.winitem.dirty .dot): a window with
        // unsaved changes is worth seeing without opening it.
        WindowList.ItemTemplate = new FuncDataTemplate<WindowDef>((w, _) => WindowRow(w), true);
        TemplateList.ItemTemplate = new FuncDataTemplate<TemplateEntry>((t, _) => TemplateRow(t), true);
        TextureList.ItemTemplate = new FuncDataTemplate<TextureEntry>((t, _) => TextureRow(t), true);
        FontList.ItemTemplate = new FuncDataTemplate<FontEntry>((f, _) => FontRow(f), true);
        FileList.ItemTemplate = new FuncDataTemplate<PackageFile>((f, _) => FileRow(f), true);

        OpenFolderButton.Click += OnOpenFolder;
        OpenArchiveButton.Click += OnOpenArchive;
        ReloadButton.Click += OnReload;

        SaveWindowButton.Click += OnSaveWindow;
        SaveChangedButton.Click += OnSaveChanged;
        ExportZipButton.Click += OnExportZip;
        ReportButton.Click += OnReport;
        SettingsButton.Click += OnSettings;
        TestValueButton.Click += OnTestValues;
        LogButton.Click += (_, _) => LogDialog.Open(this);
        FullScreenButton.Click += async (_, _) => await OpenFullScreenAsync();

        UndoButton.Click += (_, _) => Step(_undo.Undo());
        RedoButton.Click += (_, _) => Step(_undo.Redo());

        NewWindowButton.Click += OnNewWindow;
        NewTemplateButton.Click += OnNewTemplate;
        NewTextureButton.Click += OnNewTexture;
        NewFontButton.Click += OnNewFont;
        ImportFileButton.Click += OnImportFile;

        FilterBox.TextChanged += (_, _) => FillCurrentList();
        WindowList.SelectionChanged += OnWindowSelected;
        TemplateList.SelectionChanged += OnTemplateSelected;
        TextureList.SelectionChanged += OnTextureSelected;
        FontList.SelectionChanged += OnFontSelected;
        FileList.SelectionChanged += OnFileSelected;

        WindowsTab.Click += (_, _) => ShowList(ListPane.Windows);
        TemplatesTab.Click += (_, _) => ShowList(ListPane.Templates);
        TexturesTab.Click += (_, _) => ShowList(ListPane.Textures);
        FontsTab.Click += (_, _) => ShowList(ListPane.Fonts);
        FilesTab.Click += (_, _) => ShowList(ListPane.Files);

        ZoomSlider.ValueChanged += (_, _) =>
        {
            Preview.Zoom = ZoomSlider.Value / 100.0;
            ZoomText.Text = $"{ZoomSlider.Value:0}%";
        };

        // Grid and backdrop are pure preview decoration — no redraw needed.
        GridCheck.IsCheckedChanged += (_, _) => Preview.ShowGrid = GridCheck.IsChecked == true;
        MoveCheck.IsCheckedChanged += (_, _) => Preview.MovesElements = MoveCheck.IsChecked == true;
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
        HintsCheck.IsCheckedChanged += (_, _) =>
        {
            _options.ShowEditorHints = HintsCheck.IsChecked == true;
            RenderCurrent(Preview.Selected?.Def);
        };
        StateBox.SelectionChanged += (_, _) =>
        {
            int i = Math.Max(0, StateBox.SelectedIndex);
            _options.SimulatedState = States()[i].Value;
            RenderCurrent(Preview.Selected?.Def);
        };

        Preview.SelectionChanged += (_, el) => SelectElement(el?.Def, fromPreview: true);

        Preview.Dragging += (_, d) => DragElement(d);
        Preview.Dragged += (_, _) => FinishDrag(T("Move or resize with the mouse"));
        Preview.KeyDown += OnStageKey;
        Preview.KeyUp += (_, _) => { if (_nudged) FinishDrag(T("Move with the arrow keys")); };
        Preview.LostFocus += (_, _) => { if (_nudged) FinishDrag(T("Move with the arrow keys")); };
        Preview.HoverChanged += (_, el) =>
        {
            if (_current is null || _rendered is null) return;
            DimsText.Text = el is null ? Describe(_current, _rendered) : Describe(el);
        };
        Preview.TabPicked += (_, tab) =>
        {
            if (_rendered?.ActiveTab == tab) return;
            _options.ActiveTab = tab;
            RenderCurrent(Preview.Selected?.Def);
        };
        Preview.Followed += (_, el) =>
        {
            if (_package is not null && WindowEvents.Target(_package, el.Def) is { } target) GoToWindow(target);
        };
        Preview.ZoomRequested += (_, z) => ZoomAt(z.Step, z.At);

        // The right mouse button, on the two places an element is visible.
        // DAoCEd puts its control actions here (fillPreviewPopup); the HTML
        // original has no context menu at all.
        Preview.ContextRequested += (_, e) => OpenElementMenu(Preview, Preview.Selected?.Def, e);
        ElementTree.ContextRequested += (_, e) =>
            OpenElementMenu(ElementTree, ElementTree.SelectedNode as XElement, e);

        EditWindowButton.Click += (_, _) => { ShowInspector(true); SelectElement(null, fromPreview: false); };
        HideInspectorButton.Click += (_, _) => ShowInspector(false);
        ShowInspectorButton.Click += (_, _) => ShowInspector(true);
        DeleteWindowButton.Click += async (_, _) => await Properties.DeleteWindowAsync();
        ElementTree.ElementPicked += (_, def) => SelectElement(def, fromPreview: false);
        ElementTree.NodePicked += (_, _) => UpdateControlButtons();

        AddControlButton.Click += OnAddControl;
        AddCommentButton.Click += OnAddComment;
        EditControlButton.Click += (_, _) => ShowInspector(true);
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

        FontInspector.EditRequested += async (_, f) => await EditFontAsync(f);
        FontInspector.DeleteRequested += async (_, f) => await DeleteFontAsync(f);
        FontInspector.SampleRequested += (_, name) => GoToFontUser(name);

        FileInspector.ReplaceRequested += async (_, f) => await ReplaceFileAsync(f);
        FileInspector.ExportRequested += async (_, f) => await ExportFileAsync(f);
        FileInspector.TextureRequested += (_, name) => GoToTexture(name);

        // F11 is what a full-screen preview is reached by everywhere else, and
        // Ctrl+Z / Ctrl+Y what undo is reached by. Both on KeyDown rather than
        // as a KeyBinding, because a KeyBinding on the window is swallowed by
        // whichever TextBox has the focus — which is exactly where Ctrl+Z is
        // pressed after typing in a field.
        KeyDown += async (_, e) =>
        {
            bool ctrl = e.KeyModifiers.HasFlag(Avalonia.Input.KeyModifiers.Control);
            bool shift = e.KeyModifiers.HasFlag(Avalonia.Input.KeyModifiers.Shift);

            switch (e.Key)
            {
                case Avalonia.Input.Key.F11:
                    e.Handled = true;
                    await OpenFullScreenAsync();
                    return;

                case Avalonia.Input.Key.F4:
                    e.Handled = true;
                    ShowInspector(!_settings.ShowInspector);
                    return;

                case Avalonia.Input.Key.S when ctrl:
                    e.Handled = true;
                    if (SaveChangedButton.IsEnabled) OnSaveChanged(this, new RoutedEventArgs());
                    return;

                case Avalonia.Input.Key.Z when ctrl && !shift:
                    e.Handled = true;
                    Step(_undo.Undo());
                    return;

                // Ctrl+Y is what Windows uses, Ctrl+Shift+Z what the rest does.
                case Avalonia.Input.Key.Y when ctrl:
                case Avalonia.Input.Key.Z when ctrl && shift:
                    e.Handled = true;
                    Step(_undo.Redo());
                    return;
            }
        };

        ApplySettings();
        ApplyLanguage();

        // The stage bar is the settings, so it writes back to them. Attached
        // after ApplySettings, or setting the boxes would count as an edit.
        ZoomSlider.ValueChanged += (_, _) => _settings.Zoom = (int)ZoomSlider.Value;
        GridCheck.IsCheckedChanged += (_, _) => _settings.ShowGrid = GridCheck.IsChecked == true;
        MoveCheck.IsCheckedChanged += (_, _) => _settings.MoveElements = MoveCheck.IsChecked == true;
        BackgroundCheck.IsCheckedChanged += (_, _) =>
            _settings.ShowBackdrop = BackgroundCheck.IsChecked == true;
        SampleDataCheck.IsCheckedChanged += (_, _) =>
            _settings.ShowSampleData = SampleDataCheck.IsChecked == true;
        MissingCheck.IsCheckedChanged += (_, _) =>
            _settings.MarkMissing = MissingCheck.IsChecked == true;
        ZonesCheck.IsCheckedChanged += (_, _) => _settings.ShowZones = ZonesCheck.IsChecked == true;
        HintsCheck.IsCheckedChanged += (_, _) =>
            _settings.ShowEditorHints = HintsCheck.IsChecked == true;

        // The pane widths are read back rather than watched: a GridSplitter
        // writes straight into the column and raises nothing worth subscribing
        // to, and only the width the window closes with is of interest.
        Closed += (_, _) =>
        {
            _settings.ListPaneWidth = (int)Panes.ColumnDefinitions[0].ActualWidth;
            if (_settings.ShowInspector) _settings.InspectorPaneWidth = (int)Panes.ColumnDefinitions[4].ActualWidth;
            _settings.Save();
            _package?.Dispose();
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

        UpdateButton.Click += OnUpdate;
        UpdateHideButton.Click += (_, _) => UpdateBar.IsVisible = false;
        Opened += async (_, _) => await CheckForUpdateAsync();
    }

    // -----------------------------------------------------------------
    // Updates
    // -----------------------------------------------------------------

    private string? _newVersion;

    // Kept as a function so that a language change can ask for it again.
    private Func<string> _updateText = () => "";

    private async Task CheckForUpdateAsync()
    {
        // Not while an update is being downloaded or waits to be installed.
        if (!UpdateButton.IsEnabled || UpdateService.Downloaded) return;

        UpdateBar.IsVisible = false;
        _newVersion = await UpdateService.CheckAsync(_settings.IncludeBetas);
        if (_newVersion is null) return;
        SayUpdate(() => T("Version {0} is available.", _newVersion));
        UpdateBar.IsVisible = true;
    }

    private static string UpdateLabel() =>
        UpdateService.Downloaded ? T("Restart now")
        : UpdateService.CanInstall ? T("Update")
        : T("Open download page");

    private void SayUpdate(Func<string> text)
    {
        _updateText = text;
        UpdateText.Text = text();
    }

    private async void OnUpdate(object? sender, RoutedEventArgs e)
    {
        if (!UpdateService.CanInstall)
        {
            await Launcher.LaunchUriAsync(UpdateService.PageOf(_newVersion!));
            return;
        }

        if (UpdateService.Downloaded)
        {
            if (!await ConfirmDiscardAsync()) return;
            UpdateService.RestartAfterExit = true;
            Close();
            return;
        }

        UpdateButton.IsEnabled = false;
        SayUpdate(() => T("Downloading version {0}…", _newVersion));
        try
        {
            await UpdateService.DownloadAsync(percent => Dispatcher.UIThread.Post(() =>
            {
                if (!UpdateService.Downloaded)
                    SayUpdate(() => T("Downloading version {0}… {1}%", _newVersion, percent));
            }));
            UpdateButton.Content = UpdateLabel();
            UpdateButton.IsEnabled = true;
            SayUpdate(() => T("Version {0} will be installed when you close the program.", _newVersion));
        }
        catch (Exception ex)
        {
            UpdateButton.IsEnabled = true;
            SayUpdate(() => T("Could not download the update: ") + ex.Message);
        }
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
        MoveCheck.IsChecked = _settings.MoveElements;
        BackgroundCheck.IsChecked = _settings.ShowBackdrop;
        SampleDataCheck.IsChecked = _settings.ShowSampleData;
        MissingCheck.IsChecked = _settings.MarkMissing;
        ZonesCheck.IsChecked = _settings.ShowZones;
        HintsCheck.IsChecked = _options.ShowEditorHints = _settings.ShowEditorHints;

        // Clamped rather than trusted: AppSettings.Validate repairs the file on
        // load, but a pane wider than the window would leave no stage at all and
        // the settings object also reaches here straight out of the dialog.
        Panes.ColumnDefinitions[0].Width = new GridLength(Math.Clamp(
            _settings.ListPaneWidth,
            AppSettings.MinListPaneWidth, AppSettings.MaxListPaneWidth));
        LayOutInspector();

        ApplyLook();
    }

    /// <summary>Show the pane on the right, or fold it to a strip with the button that brings it back.</summary>
    private void ShowInspector(bool show)
    {
        if (show == _settings.ShowInspector) return;
        if (!show) _settings.InspectorPaneWidth = (int)Panes.ColumnDefinitions[4].ActualWidth;
        _settings.ShowInspector = show;
        LayOutInspector();
    }

    private void LayOutInspector()
    {
        bool show = _settings.ShowInspector;
        InspectorPane.IsVisible = InspectorSplitter.IsVisible = show;
        ShowInspectorButton.IsVisible = !show;
        var column = Panes.ColumnDefinitions[4];
        column.MinWidth = show ? AppSettings.MinInspectorPaneWidth : 0;
        column.Width = new GridLength(show ? Math.Clamp(_settings.InspectorPaneWidth,
            AppSettings.MinInspectorPaneWidth, AppSettings.MaxInspectorPaneWidth) : 36);
    }

    /// <summary>
    /// Put the current language onto everything declared in the XAML.
    ///
    /// <para>The panels built in code ask the catalogue as they build, so they
    /// follow by themselves on the next rebuild. These do not: a
    /// <c>Content="Open folder…"</c> in the markup is set once. Rather than move
    /// forty labels into code, they are named and written here — which also puts
    /// the whole toolbar's wording in one readable place.</para>
    /// </summary>
    private void ApplyLanguage()
    {
        Title = T("TokaZerk DAoC UI Forge");

        OpenFolderButton.Content = T("Open folder…");
        OpenArchiveButton.Content = T("Open archive…");
        ReloadButton.Content = T("Reload");
        ToolTip.SetTip(ReloadButton, T("Read the package last opened from the disk again"));

        SaveWindowButton.Content = T("Save window…");
        ToolTip.SetTip(SaveWindowButton, T("Write the file this window lives in"));
        SaveChangedButton.Content = T("Save changes…");
        ToolTip.SetTip(SaveChangedButton, T("Write every changed file into a folder"));
        ExportZipButton.Content = T("Export ZIP…");
        ToolTip.SetTip(ExportZipButton, T("Write the complete package as a ZIP archive"));

        UndoButton.Content = T("Undo");
        RedoButton.Content = T("Redo");
        // Their tooltips name the step they would take back, so they are
        // written where that is known.
        UpdateSaveButtons();

        NewWindowButton.Content = T("Add");
        EditWindowButton.Content = T("Edit");
        ToolTip.SetTip(EditWindowButton, T("Show the properties of the window"));
        DeleteWindowButton.Content = T("Delete");
        ToolTip.SetTip(DeleteWindowButton, T("Remove the window from the package"));
        NewTemplateButton.Content = T("+ Template");
        ToolTip.SetTip(NewTemplateButton, T("Create a template in the current file"));
        NewTextureButton.Content = T("+ Texture…");
        ToolTip.SetTip(NewTextureButton, T("Declare a texture so the XML can refer to it by name"));
        NewFontButton.Content = T("+ Font…");
        ToolTip.SetTip(NewFontButton, T("Declare a TTF font so the XML can refer to it by name"));
        ImportFileButton.Content = T("+ File…");
        ToolTip.SetTip(ImportFileButton, T("Copy a texture or a font into the package"));

        ReportButton.Content = T("Report…");
        ToolTip.SetTip(ReportButton,
            T("Look for missing templates, unloadable textures and faults"));
        LogButton.Content = T("Log…");
        ToolTip.SetTip(LogButton,
            T("Loading warnings, unreadable files, everything the status line lost"));
        FullScreenButton.Content = T("Game view");
        ToolTip.SetTip(FullScreenButton,
            T("Use the interface as in game: open, drag and close its windows (F11)"));
        TestValueButton.Content = T("Test values…");
        ToolTip.SetTip(TestValueButton,
            T("Set what an adapter reports, to try a bar out at any level"));
        SettingsButton.Content = T("Settings…");
        ToolTip.SetTip(SettingsButton,
            T("Folders, the game installation, preview colours, the language"));

        WindowsTab.Content = T("Windows");
        TemplatesTab.Content = T("Templates");
        TexturesTab.Content = T("Textures");
        FontsTab.Content = T("Fonts");
        FilesTab.Content = T("Files");

        ZoomLabel.Text = T("Zoom");
        MoveCheck.Content = T("Move elements");
        ToolTip.SetTip(MoveCheck, T("A drag moves the element under the mouse. Otherwise it moves the window, and Ctrl + drag the element."));
        GridCheck.Content = T("Grid");
        BackgroundCheck.Content = T("Game backdrop");
        SampleDataCheck.Content = T("Sample data");
        MissingCheck.Content = T("Mark missing");
        ZonesCheck.Content = T("Drag zone");
        HintsCheck.Content = T("Editor hints");
        ToolTip.SetTip(HintsCheck, T("Show click areas and the icons only the game fills in"));
        StateLabel.Text = T("State");

        ControlsTitle.Text = T("Controls");
        InspectorTitle.Text = T("Properties");
        ToolTip.SetTip(HideInspectorButton, T("Hide the properties (F4)"));
        ToolTip.SetTip(ShowInspectorButton, T("Show the properties (F4)"));
        AddControlButton.Content = T("Add");
        ToolTip.SetTip(AddControlButton, T("Add a control to this window"));
        EditControlButton.Content = T("Edit");
        ToolTip.SetTip(EditControlButton, T("Edit the selected entry"));
        AddCommentButton.Content = T("Comment");
        ToolTip.SetTip(AddCommentButton, T("Add a comment between the controls"));
        DeleteControlButton.Content = T("Delete");
        ToolTip.SetTip(DeleteControlButton, T("Remove the selected entry"));

        // The watermark says which of the five lists is being filtered, and the
        // "+ Window" tooltip depends on how many names are free.
        ShowList(_listPane);
        UpdateSaveButtons();

        UpdateText.Text = _updateText();
        UpdateButton.Content = UpdateLabel();
        UpdateHideButton.Content = T("Hide");

        if (_package is null) StatusText.Text = T("No package loaded.");
    }

    /// <summary>
    /// Build the panels on the right again. They ask the catalogue while they
    /// build, so this is all a language change needs from them — and it is also
    /// what keeps the selection, since every <c>Show</c> takes the node it was
    /// showing.
    /// </summary>
    private void RebuildPanels()
    {
        Properties.Show(_context, _current, Preview.Selected?.Def);
        TemplateInspector.Show(_context, _currentTemplate);
        TextureInspector.Show(_context, TextureList.SelectedItem as TextureEntry);
        FontInspector.Show(_context, _currentFont);
        FileInspector.Show(_context, _currentFile);
        ElementTree.Fill(_current, _rendered);
        FillCurrentList();
        if (_rendered is not null) DimsText.Text = Describe(_current!, _rendered);
    }

    /// <summary>The colours and the backdrop picture — what the dialog changes.</summary>
    private void ApplyLook()
    {
        Preview.StageOverride = _settings.StageColor is null ? null
            : new SolidColorBrush(ToAvalonia(SettingsDialog.Parse(_settings.StageColor, default)));

        Preview.SelectionColor = ToAvalonia(SettingsDialog.Parse(
            _settings.SelectionColor, new SkiaSharp.SKColor(255, 80, 60)));

        Preview.Backdrop = LoadBackdrop();
        FillScenes(SceneBox);
    }

    /// <summary>The scenes on offer, screenshots of the game without its interface.</summary>
    private static readonly string[] Scenes = { "midgard", "albion", "hibernia" };

    private const string NoScene = "none";

    /// <summary>Fill a list with the backdrops and let it choose among them.</summary>
    private void FillScenes(ComboBox box)
    {
        var choices = new List<(string? Id, string Name)>
        {
            ("midgard", T("Midgard, snow")),
            ("albion", T("Albion, hills")),
            ("hibernia", T("Hibernia, meadows")),
            (NoScene, T("No picture")),
        };
        if (_settings.BackdropImage is not null) choices.Insert(0, (null, T("Own picture")));

        box.SelectionChanged -= OnScene;
        box.ItemsSource = choices.Select(c => c.Name).ToList();
        box.SelectedIndex = Math.Max(0, choices.FindIndex(c => c.Id == _settings.Backdrop));
        box.Tag = choices;
        box.SelectionChanged += OnScene;
    }

    private void OnScene(object? sender, SelectionChangedEventArgs e)
    {
        if (sender is not ComboBox { SelectedIndex: >= 0 and var i, Tag: List<(string? Id, string Name)> choices }) return;
        _settings.Backdrop = choices[i].Id;
        Preview.Backdrop = LoadBackdrop();
    }

    private static Color ToAvalonia(SkiaSharp.SKColor c) => Color.FromRgb(c.Red, c.Green, c.Blue);

    /// <summary>
    /// The backdrop picture, or null. A path that leads nowhere or to something
    /// Avalonia cannot decode falls back to the painted stand-in rather than
    /// taking the window down — it is decoration.
    /// </summary>
    private IImage? LoadBackdrop()
    {
        string? path = _settings.BackdropImage;
        // The map window lists the zones of the realm on screen.
        _options.MapRegion = _settings.Backdrop switch { "midgard" => 100, "hibernia" => 200, _ => 1 };
        if (_settings.Backdrop == NoScene) return null;
        if (_settings.Backdrop is not null || path is null)
        {
            string scene = Scenes.Contains(_settings.Backdrop) ? _settings.Backdrop! : Scenes[0];
            return new Avalonia.Media.Imaging.Bitmap(Avalonia.Platform.AssetLoader.Open(
                new Uri($"avares://DaocUiForge/Assets/{scene}.jpg")));
        }

        if (!File.Exists(path)) return null;
        try
        {
            return new Avalonia.Media.Imaging.Bitmap(path);
        }
        catch (Exception)
        {
            StatusText.Text = T("Could not read the backdrop image: ") + path;
            return null;
        }
    }

    private async void OnSettings(object? sender, RoutedEventArgs e)
    {
        string? gameWas = _settings.GameFolder, pictureWas = _settings.BackdropImage;
        string languageWas = Core.Localization.Strings.Current;
        bool? betasWas = _settings.IncludeBetas;

        if (await SettingsDialog.EditAsync(this, _settings) is not Core.Settings.AppSettings edited)
            return;

        _settings = edited;
        if (pictureWas != _settings.BackdropImage) _settings.Backdrop = null;
        ApplyLook();

        // The whole interface, not only the toolbar: the panels build their
        // labels as they build, so they follow once they are rebuilt.
        if (Core.Localization.Strings.Use(_settings.Language) != languageWas)
        {
            StateBox.ItemsSource = States().Select(s => s.Label).ToList();
            ApplyLanguage();
            RebuildPanels();
        }

        // Only when it really changed: re-indexing an installation walks tens of
        // thousands of files, and throwing the texture cache away with it makes
        // the next redraw decode everything again.
        if (!string.Equals(gameWas, _settings.GameFolder, StringComparison.Ordinal))
            RemountGameFolder();

        StatusText.Text = _settings.Save()
            ? T("Settings saved.")
            : T("Settings could not be written to {0}.", Core.Settings.AppSettings.DefaultPath);

        if (betasWas != _settings.IncludeBetas) await CheckForUpdateAsync();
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
            ? T("No test values set — the preview is back on the reference data.")
            : T("{0} adapters carry a test value.", _testValues.Count);
    }

    /// <summary>
    /// The question in front of a deletion, which DAoCEd lets you turn off
    /// ("Warn before deleting nodes"). The guard against losing unsaved changes
    /// is deliberately not covered by it: that one is about work already done.
    /// </summary>
    private Task<bool> ConfirmDeleteAsync(string question) =>
        _settings.WarnBeforeDeleting ? AskAsync(question) : Task.FromResult(true);

    /// <summary>Open a folder or an archive, whichever the path points at.</summary>
    private void OpenPath(string path)
    {
        if (Directory.Exists(path))
            LoadPackage(() => PackageLoader.LoadFromDirectory(path, _settings.SkipFolders), path);
        else if (File.Exists(path))
            LoadPackage(() => PackageLoader.LoadFromArchive(path, _settings.SkipFolders), path);
        else
            StatusText.Text = T("Not found: ") + path;
    }

    // -----------------------------------------------------------------
    // Loading
    // -----------------------------------------------------------------

    private async void OnOpenFolder(object? sender, RoutedEventArgs e)
    {
        if (!await ConfirmDiscardAsync()) return;

        var folders = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
        {
            Title = T("Choose a UI package folder"),
            AllowMultiple = false,
            SuggestedStartLocation = await StartFolderAsync(),
        });
        if (folders.FirstOrDefault()?.TryGetLocalPath() is not string path) return;

        LoadPackage(() => PackageLoader.LoadFromDirectory(path, _settings.SkipFolders), path);
    }

    private async void OnOpenArchive(object? sender, RoutedEventArgs e)
    {
        if (!await ConfirmDiscardAsync()) return;

        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = T("Choose a UI package (ZIP or 7z)"),
            AllowMultiple = false,
            SuggestedStartLocation = await StartFolderAsync(),
            FileTypeFilter = new[]
            {
                new FilePickerFileType(T("ZIP or 7z archive")) { Patterns = new[] { "*.zip", "*.7z" } },
            },
        });
        if (files.FirstOrDefault()?.TryGetLocalPath() is not string path) return;

        LoadPackage(() => PackageLoader.LoadFromArchive(path, _settings.SkipFolders), path);
    }

    /// <summary>Read the package last opened again and come back to the same window.</summary>
    private async void OnReload(object? sender, RoutedEventArgs e)
    {
        if (_settings.LastPackage is not string path) return;
        if (!await ConfirmDiscardAsync()) return;

        _wantedWindow = _current?.Id;
        OpenPath(path);
        _wantedWindow = null;       // still set when the load failed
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

            // Only now, so that a package that will not load leaves the open one
            // usable. Deletes the cache of an archive.
            _package?.Dispose();
            _package = pkg;
            _undo.Watch(pkg);
            _reachable = IncludeChain.Reachable(pkg);

            // A DAoC package always lives at "…/ui/<name>", the game's own
            // interface (atlantis, …) right beside it as a sibling folder —
            // this repository's own ui-files/custom and ui-files/atlantis are
            // exactly that pair. So on a fresh install, with no game folder
            // set yet, the parent of whatever folder was just opened is
            // almost always the right guess; a user who wants none can still
            // clear it in the settings. Never overrides a folder the user (or
            // a previous guess) already set.
            if (string.IsNullOrWhiteSpace(_settings.GameFolder) && Directory.Exists(source))
            {
                string? guess = Path.GetDirectoryName(source.TrimEnd('/', '\\'));
                if (guess is not null && Directory.Exists(guess))
                    _settings.GameFolder = guess;
            }

            // Before the render context: the caches resolve through the
            // package, and a texture asked for before the folder is indexed
            // would be cached as missing.
            MountGameFolder(pkg, source);

            // The test values belong to the session, not to the package: the
            // adapters are the game's and are the same in every package.
            _context = new RenderContext(pkg, _options,
                _testValues.Apply(Core.Reference.ReferenceData.Default));
            _current = null;
            _currentTemplate = null;
            _currentFont = null;
            _currentFile = null;
            _stack.Prune(pkg);
            _lastFilter = null;          // a new package always rebuilds the list
            WindowList.ItemsSource = null;
            TemplateList.ItemsSource = null;
            TextureList.ItemsSource = null;
            FontList.ItemsSource = null;
            FileList.ItemsSource = null;
            Preview.Show(null);
            ElementTree.Fill(null, null);
            Properties.Show(null, null, null);
            TemplateInspector.Show(null, null);
            TextureInspector.Show(null, null);
            FontInspector.Show(null, null);
            FileInspector.Show(null, null);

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
            else if (_wantedFont is not null) GoToFont(_wantedFont);
            else if (_wantedFile is not null) GoToFile(_wantedFile);
            _wantedTemplate = _wantedTexture = _wantedFont = _wantedFile = null;

            StatusText.Text =
                T("{0} windows · {1} templates · {2} textures · {3} fonts — {4}", pkg.Windows.Count, pkg.ByNameLc.Count, pkg.Textures.Count, pkg.Fonts.Count, System.IO.Path.GetFileName(source.TrimEnd('/', '\\')));

            Core.Diagnostics.Log.Default.Info("Package",
                T("Loaded {0}: {1} windows, {2} XML files, {3} files.", source, pkg.Windows.Count, pkg.Docs.Count, pkg.Files.Count));

            // Only a package that really loaded is worth reopening next time.
            _settings.LastPackage = source;
        }
        catch (Exception ex)
        {
            StatusText.Text = T("Could not load package: ") + ex.Message;
            Core.Diagnostics.Log.Default.Error("Package", T("{0} would not load: {1}", source, ex.Message));
        }

        UpdateSaveButtons();
    }

    // -----------------------------------------------------------------
    // Undo and redo
    // -----------------------------------------------------------------

    /// <summary>
    /// What an undo or a redo leaves behind. Restoring a document replaces the
    /// tree (<see cref="Core.Editing.UndoStack"/>), so every
    /// <see cref="WindowDef"/> and every <see cref="XElement"/> this window
    /// holds points at something that is no longer part of the package. That is
    /// the position a fresh load leaves it in, and this is the same repair:
    /// drop the references, rebuild the lists, and find the entries again by
    /// name.
    ///
    /// <para>The render context stays. Its caches are keyed by file path and by
    /// font name, neither of which an undo changes, and rebuilding them would
    /// decode every texture of the window again for nothing.</para>
    /// </summary>
    private void Step(bool moved)
    {
        if (!moved || _package is null) return;
        var pkg = _package;

        // Which entry each pane was showing, before the objects behind them go.
        var inspector = _inspector;
        string? window = _current?.Id;
        string? template = _currentTemplate?.Name;
        string? texture = (TextureList.SelectedItem as TextureEntry)?.Name;
        string? font = _currentFont?.Name;
        string? file = _currentFile?.Path;
        // The nodes are replaced as well, so the selection comes back by its place.
        int selected = _current is null || Preview.Selected is null ? -1
            : ElementEditor.ElementsOf(_current.Node).ToList().IndexOf(Preview.Selected.Def);
        string? tab = _options.ActiveTab;

        _rendered?.Dispose();
        _rendered = null;
        _current = null;
        _currentTemplate = null;
        _currentFont = null;
        _currentFile = null;

        _reachable = IncludeChain.Reachable(pkg);
        _stack.Prune(pkg);

        // What a drawing pass noted about the package, not what the caches
        // hold: a template that was missing before the undo need not be now.
        pkg.MissingTemplates.Clear();
        pkg.MissingTextures.Clear();

        Preview.Show(null);
        ElementTree.Fill(null, null);
        Properties.Show(_context, null, null);
        TemplateInspector.Show(null, null);
        TextureInspector.Show(null, null);
        FontInspector.Show(null, null);
        FileInspector.Show(null, null);

        _lastFilter = null;
        FillWindowList(force: true);
        FillCurrentList();

        // Selecting draws, through OnWindowSelected.
        int back = window is null ? -1 : IndexOfWindow(window);
        if (back >= 0)
        {
            WindowList.SelectedIndex = back;
            _options.ActiveTab = tab;
            var def = _current is null || selected < 0 ? null
                : ElementEditor.ElementsOf(_current.Node).ElementAtOrDefault(selected);
            RenderCurrent(def);
            if (def is not null) Properties.Show(_context, _current, def);
        }
        else if (WindowList.ItemCount > 0) WindowList.SelectedIndex = 0;

        // …and the pane that was showing something else keeps it. Selecting a
        // window above has just put the inspector back on the element side.
        switch (inspector)
        {
            case Inspector.Template when template is not null: GoToTemplate(template); break;
            case Inspector.Texture when texture is not null: GoToTexture(texture); break;
            case Inspector.Font when font is not null: GoToFont(font); break;
            case Inspector.File when file is not null: GoToFile(file); break;
        }

        UpdateSaveButtons();
    }

    // -----------------------------------------------------------------
    // The game folder (DAoCEd's GameDir)
    // -----------------------------------------------------------------

    /// <summary>
    /// Index the game installation, when one is set. That is what makes the
    /// textures a package points at but does not contain — <c>atlantis/…</c>,
    /// which are correct references (SKILL §4) — actually draw.
    ///
    /// <para>The folder is never part of the package: it is indexed, the bytes
    /// are read on demand, and <see cref="PackageWriter"/> does not look at it.
    /// That was the condition for having the setting at all.</para>
    ///
    /// <para>When the folder of the settings is gone, the one beside the package
    /// (<paramref name="source"/>) stands in. The setting stays: the drive may come back.</para>
    /// </summary>
    private void MountGameFolder(Package pkg, string? source)
    {
        if (string.IsNullOrWhiteSpace(_settings.GameFolder)) return;

        if (!Directory.Exists(_settings.GameFolder))
        {
            string? beside = Path.GetDirectoryName(source?.TrimEnd('/', '\\'));
            if (beside is not null && Directory.Exists(Path.Combine(beside, "atlantis")))
            {
                Core.Ingest.GameFolder.Mount(pkg, beside);
                return;
            }

            StatusText.Text = T("The game folder in the settings is not there: ") + _settings.GameFolder;
            return;
        }

        Core.Ingest.GameFolder.Mount(pkg, _settings.GameFolder);
    }

    /// <summary>
    /// The game folder changed while a package was open. Re-indexing alone is
    /// not enough: the texture cache remembers failures, so everything that was
    /// unloadable a moment ago would stay unloadable.
    /// </summary>
    private void RemountGameFolder()
    {
        if (_package is null) return;

        Core.Ingest.GameFolder.Unmount(_package);
        MountGameFolder(_package, _settings.LastPackage);

        // The whole cache rather than single entries: which paths failed
        // because of the folder is not something the cache is asked.
        _package.MissingTextures.Clear();
        _context?.Dispose();
        _context = new RenderContext(_package, _options,
            _testValues.Apply(Core.Reference.ReferenceData.Default));

        _rendered?.Dispose();
        _rendered = null;
        RenderCurrent(Preview.Selected?.Def);
        FillCurrentList();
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
        // Pending rather than changed: an imported file that never reaches the
        // disk is unsaved work too, and it has no document to be counted by.
        bool changed = loaded && PackageWriter.PendingFiles(_package!).Count > 0;

        ReloadButton.IsEnabled = _settings.LastPackage is not null;
        SaveWindowButton.IsEnabled = loaded && _current is not null;
        SaveChangedButton.IsEnabled = changed;

        UndoButton.IsEnabled = _undo.CanUndo;
        RedoButton.IsEnabled = _undo.CanRedo;
        ToolTip.SetTip(UndoButton, _undo.UndoLabel is string undo
            ? T("Take back: {0} (Ctrl+Z)", undo)
            : T("Nothing to take back (Ctrl+Z)"));
        ToolTip.SetTip(RedoButton, _undo.RedoLabel is string redo
            ? T("Put back: {0} (Ctrl+Y)", redo)
            : T("Nothing to put back (Ctrl+Y)"));
        ExportZipButton.IsEnabled = loaded;
        ReportButton.IsEnabled = loaded && !_reportRunning;
        TestValueButton.IsEnabled = loaded;
        FullScreenButton.IsEnabled = loaded && _package!.Windows.Count > 0;

        // Creating needs a file to create in. The original asks whether any
        // window is loaded, which is not the same question — a package whose
        // XML failed to parse has no document to write into either.
        bool writable = loaded && _package!.Docs.Count > 0;
        NewTemplateButton.IsEnabled = writable;
        NewTextureButton.IsEnabled = writable;
        NewFontButton.IsEnabled = writable;
        ImportFileButton.IsEnabled = loaded;

        // The client knows twenty custom windows by name and no more. Once they
        // are all in the package there is nothing to offer, so the reason goes
        // on the button rather than into a message box after the click (which
        // is what DAoCEd does).
        int free = writable ? PackageEditor.FreeCustomNames(_package!).Count : 0;
        NewWindowButton.IsEnabled = writable && free > 0;
        ToolTip.SetTip(NewWindowButton, writable && free == 0
            ? T("All {0} custom windows the client knows are in this package.", PackageEditor.MaxCustomWindows)
            : T("Create a custom window in a file of its own"));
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
            // Before the create, not after: the step has to note which
            // documents there were, and this action adds one (UndoStack).
            _undo.Begin(T("Create the window"));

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
                ? T("announced in {0}", System.IO.Path.GetFileName(pkg.PathOf(h)))
                : T("NOT announced anywhere — the package has no include list, so the game will not load it");
            StatusText.Text =
                T("Created “{0}” in {1}, {2} — not saved yet.", made.Id, pkg.PathOf(made.File), host);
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
            this, T("What kind of template?"), ChoiceList.TemplateTypes(pkg), null);
        if (type is null) return;

        string shortType = type.EndsWith("Template", StringComparison.Ordinal)
            ? type[..^"Template".Length]
            : type;

        string? name = await PromptDialog.AskAsync(
            this,
            T("New template"),
            T("Name for the new {0} template. It is what the XML will refer to it by.", shortType),
            "my_" + shortType.ToLowerInvariant(),
            v => TemplateCatalog.NameTaken(pkg, v)
                ? T("A template of that name is already in the package.")
                : null);
        if (name is null) return;

        try
        {
            var made = TemplateCatalog.Create(pkg, doc, type, name);
            _undo.Close(T("Create the template"));

            GoToTemplate(made.Name);
            UpdateSaveButtons();
            StatusText.Text =
                T("Created “{0}” ({1}) in {2} — not saved yet.", made.Name, made.ShortType, System.IO.Path.GetFileName(pkg.PathOf(PackageEditor.FileOf(pkg, made.Node) ?? "")));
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
            _undo.Close(T("Declare the texture"));

            GoToTexture(made.Name);
            UpdateSaveButtons();
            StatusText.Text = TextureCatalog.FileInPackage(pkg, made.Path)
                ? T("Bound “{0}” to {1} — not saved yet.", made.Name, made.Path)
                : T("Bound “{0}” to {1}, but no such file is in the package — the element will stay empty in the game unless it comes from the game folder.", made.Name, made.Path);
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

    // -----------------------------------------------------------------
    // Fonts (DAoCEd's CreateFontAction)
    // -----------------------------------------------------------------

    /// <summary>
    /// Declare a font. DAoCEd's own action opens a tool that renders a system
    /// font into <c>test.jpg</c> and has no route into the package at all; what
    /// the format wants is a &lt;TTFFont&gt; declaration, and the TTF itself can
    /// be copied in along the way (see <see cref="FontDialog"/>).
    /// </summary>
    private async void OnNewFont(object? sender, RoutedEventArgs e)
    {
        if (_package is null || TargetDoc() is not XDocument doc) return;
        var pkg = _package;

        var answer = await FontDialog.AskAsync(
            this, pkg, null, "my_font", "", 11, PackageRoot());
        if (answer is not { } picked) return;

        try
        {
            _undo.Begin(T("Declare the font"));
            if (picked.Binding.Import && picked.Source is not null)
            {
                _undo.Capture(ResourceImport.KeyFor(picked.Binding.File));
                ResourceImport.Add(pkg, picked.Source, picked.Binding.File, replace: true);
            }

            var made = FontCatalog.Create(
                pkg, doc, picked.Binding.Name, picked.Binding.File, picked.Binding.Height);
            _undo.Close(T("Declare the font"));

            GoToFont(made.Name);
            UpdateSaveButtons();
            StatusText.Text = made.Resolved
                ? T("Declared “{0}” — {1:0.#} px font size, {2:0.#} px line advance. Not saved yet.", made.Name, made.SizePx, made.LinePx)
                : T("Declared “{0}”, but its TTF is not reachable — text in it will be drawn with a system face at a guessed size.", made.Name);
        }
        catch (ArgumentException ex)
        {
            StatusText.Text = ex.Message;
        }
    }

    /// <summary>
    /// Change a font: its name, its file, or its font size. A rename carries
    /// every reference in the package with it (see <see cref="FontCatalog.Edit"/>).
    /// </summary>
    private async Task EditFontAsync(FontEntry? entry)
    {
        if (_package is null || entry is null) return;
        var pkg = _package;

        var answer = await FontDialog.AskAsync(
            this, pkg, entry.Name, entry.Name, entry.File, entry.Height, PackageRoot());
        if (answer is not { } picked) return;

        try
        {
            _undo.Begin(T("Change the font"));
            if (picked.Binding.Import && picked.Source is not null)
            {
                _undo.Capture(ResourceImport.KeyFor(picked.Binding.File));
                ResourceImport.Add(pkg, picked.Source, picked.Binding.File, replace: true);
            }

            var (now, renamed) = FontCatalog.Edit(
                pkg, entry.Name, picked.Binding.Name, picked.Binding.File, picked.Binding.Height);
            _undo.Close(T("Change the font"));

            FillFontList();
            GoToFont(now.Name);
            RenderCurrent(Preview.Selected?.Def);
            UpdateSaveButtons();

            StatusText.Text = renamed > 0
                ? T("“{0}” is now “{1}” — {2} references followed it.", entry.Name, now.Name, renamed)
                : T("“{0}”: {1:0.#} px font size, {2:0.#} px line advance.", now.Name, now.SizePx, now.LinePx);
        }
        catch (ArgumentException ex)
        {
            StatusText.Text = ex.Message;
        }
    }

    private async Task DeleteFontAsync(FontEntry? entry)
    {
        if (_package is null || entry is null) return;

        string what = entry.Uses > 0
            ? T("Delete the font “{0}”? {1} references name it, and they will fall back to a system face.", entry.Name, entry.Uses)
            : T("Delete the font “{0}”?", entry.Name);
        if (!await ConfirmDeleteAsync(what)) return;

        try
        {
            int dangling = FontCatalog.Delete(_package, entry.Name);
            _undo.Close(T("Delete the font"));

            _currentFont = null;
            FontInspector.Show(_context, null);
            FillFontList();
            RenderCurrent(Preview.Selected?.Def);
            UpdateSaveButtons();

            StatusText.Text = dangling > 0
                ? T("Deleted “{0}”. {1} references now name an undeclared font.", entry.Name, dangling)
                : T("Deleted “{0}”.", entry.Name);
        }
        catch (ArgumentException ex)
        {
            StatusText.Text = ex.Message;
        }
    }

    // -----------------------------------------------------------------
    // Importing files (DAoCEd's ImportFileAction)
    // -----------------------------------------------------------------

    /// <summary>
    /// Copy a file into the package — the other half of "bind a texture".
    /// <see cref="TextureCatalog.Create"/> writes the name and the path; until
    /// this existed the file itself still had to be put there by hand, and a
    /// package opened from a ZIP had nowhere to put it at all.
    /// </summary>
    private async void OnImportFile(object? sender, RoutedEventArgs e) =>
        await ImportAsync(null);

    private async Task ReplaceFileAsync(PackageFile file) => await ImportAsync(file);

    /// <param name="over">
    /// The file to overwrite, or null to bring a new one in. Replacing keeps the
    /// path, which is the point: every &lt;TextureName&gt; pointing at it keeps
    /// working.
    /// </param>
    private async Task ImportAsync(PackageFile? over)
    {
        if (_package is null) return;
        var pkg = _package;

        var start = PackageRoot() is string root && Directory.Exists(root)
            ? await StorageProvider.TryGetFolderFromPathAsync(root)
            : null;

        var picked = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = over is null ? T("Copy a file into the package") : T("Replace ") + over.Path,
            AllowMultiple = false,
            SuggestedStartLocation = start,
            FileTypeFilter = new[]
            {
                new FilePickerFileType(T("Textures and fonts"))
                {
                    Patterns = new[] { "*.tga", "*.dds", "*.bmp", "*.png", "*.jpg", "*.jpeg", "*.ttf" },
                },
                new FilePickerFileType(T("Every file")) { Patterns = new[] { "*" } },
            },
        });
        if (picked.FirstOrDefault()?.TryGetLocalPath() is not string source) return;

        // DAoCEd checks the same two things and then asks "Continue Importing?".
        // Both are worth saying and neither is worth refusing over.
        var warnings = ResourceImport.Inspect(source);
        if (warnings.FirstOrDefault(w => w.Blocking) is { Blocking: true } stop)
        {
            StatusText.Text = stop.Message;
            return;
        }

        if (warnings.Count > 0
            && !await AskAsync(string.Join("\n\n", warnings.Select(w => w.Message))
                               + T("\n\nImport it anyway?")))
            return;

        string target = over?.Path ?? await AskTargetAsync(pkg, source);
        if (target.Length == 0) return;

        try
        {
            bool replacing = over is not null || pkg.Files.ContainsKey(
                Core.Ingest.FileResolver.NormPath(target));

            if (replacing && over is null
                && !await AskAsync(T("The package already has a file at {0}. Overwrite it?", target)))
                return;

            // Raw bytes raise no event, so the file has to be named before it
            // is written over (UndoStack.Capture).
            _undo.Begin(over is null ? T("Import the file") : T("Replace the file"));
            _undo.Capture(ResourceImport.KeyFor(target));

            var added = ResourceImport.Add(pkg, source, target, replace: true);
            _undo.Close(over is null ? T("Import the file") : T("Replace the file"));

            // The cache remembers failures, so a texture that was missing a
            // moment ago would stay missing until the package was reloaded.
            _context?.Textures.Forget(added.Path);
            pkg.MissingTextures.Clear();

            FillFileList();
            GoToFile(added.Key);
            RenderCurrent(Preview.Selected?.Def);
            UpdateSaveButtons();

            StatusText.Text = added.Replaced
                ? T("Replaced {0} ({1}) — not saved yet.", added.Path, FileCatalog.Size(added.Bytes))
                : T("Copied {0} into the package ({1}) — not saved yet. Declare it as a texture to refer to it by name.", added.Path, FileCatalog.Size(added.Bytes));
        }
        catch (ArgumentException ex)
        {
            StatusText.Text = ex.Message;
        }
    }

    /// <summary>
    /// Where an imported file should go inside the package. Suggested from the
    /// folder the package already keeps its textures in — a fixed
    /// <c>custom/Assets/Textures/</c> is right for one package and wrong for the
    /// next one.
    /// </summary>
    private async Task<string> AskTargetAsync(Package pkg, string source)
    {
        string folder = pkg.Textures.Values
            .Select(p => p.Replace('\\', '/'))
            .Select(p => p.LastIndexOf('/') is var i && i > 0 ? p[..(i + 1)] : "")
            .FirstOrDefault(p => p.Length > 0) ?? "custom/Assets/Textures/";

        string suggestion = folder + System.IO.Path.GetFileName(source);

        return await PromptDialog.AskAsync(
            this,
            T("Copy into the package"),
            T("Where the file goes, relative to the package root. Everything under it is carried in a ZIP export."),
            suggestion) ?? "";
    }

    /// <summary>Write one file of the package out to disk.</summary>
    private async Task ExportFileAsync(PackageFile file)
    {
        if (_package is null) return;

        var target = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = T("Save a copy of ") + file.Path,
            SuggestedFileName = System.IO.Path.GetFileName(file.Path),
        });
        if (target?.TryGetLocalPath() is not string path) return;

        try
        {
            await File.WriteAllBytesAsync(path, _package.Files[file.Key]);
            StatusText.Text = T("Wrote {0}.", System.IO.Path.GetFileName(path));
        }
        catch (Exception ex)
        {
            StatusText.Text = T("Could not write the file: ") + ex.Message;
        }
    }

    // -----------------------------------------------------------------
    // The game view (DAoCEd's PreviewAction and WindowStack)
    // -----------------------------------------------------------------

    /// <summary>
    /// The screen at 1:1 with several windows on it. The editing preview
    /// answers "is this window right"; this answers "does the interface fit",
    /// which one window at a time cannot.
    /// </summary>
    private async Task OpenFullScreenAsync()
    {
        if (_context is null || _package is null || _package.Windows.Count == 0) return;

        var scenes = new ComboBox();
        FillScenes(scenes);
        var edit = await PreviewWindow.ShowAsync(this, _context, _stack, Preview, scenes, _testValues,
            _settings, Properties, GameViewHost());
        // Values may have been set there, and they apply here as well.
        _context.Reference = _testValues.Apply(Core.Reference.ReferenceData.Default);
        RenderCurrent(Preview.Selected?.Def);
        FillScenes(SceneBox);
        if (edit is null) return;

        GoToWindow(edit.Window);
        _options.ActiveTab = edit.Tab;
        RenderCurrent(edit.Element);
        SelectElement(edit.Element, fromPreview: false);
    }

    /// <summary>What the game view needs from here once something is edited in it.</summary>
    private PreviewWindow.Host GameViewHost() => new(
        e =>
        {
            _undo.Close(e.Structure ? T("Edit the element") : T("Edit a value"), FieldControls.Typing);
            if (e.WindowList) FillWindowList(force: true);
            UpdateSaveButtons();
        },
        redo =>
        {
            bool moved = redo ? _undo.Redo() : _undo.Undo();
            Step(moved);
            return moved;
        },
        (owner, question) => _settings.WarnBeforeDeleting ? AskAsync(question, owner) : Task.FromResult(true));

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
            _undo.Close(T("Change the texture"));

            FillTextureList();
            GoToTexture(now.Name);
            RenderCurrent(Preview.Selected?.Def);
            UpdateSaveButtons();

            StatusText.Text = renamed > 0
                ? T("“{0}” is now “{1}” — {2} references followed it.", entry.Name, now.Name, renamed)
                : T("“{0}” now points at {1}.", now.Name, now.Path);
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
            ? T("Delete the texture “{0}”? {1} references name it, and they will stay behind pointing at nothing.", entry.Name, entry.Uses)
            : T("Delete the texture “{0}”?", entry.Name);
        if (!await ConfirmDeleteAsync(what)) return;

        try
        {
            int dangling = TextureCatalog.Delete(pkg, entry.Name);
            _undo.Close(T("Delete the texture"));

            TextureInspector.Show(_context, null);
            FillTextureList();
            RenderCurrent(Preview.Selected?.Def);
            UpdateSaveButtons();

            StatusText.Text = dangling > 0
                ? T("Deleted “{0}”. {1} references now name an undeclared texture.", entry.Name, dangling)
                : T("Deleted “{0}”.", entry.Name);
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
        StatusText.Text = T("Inspecting the package…");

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
            StatusText.Text = T("Could not build the report: ") + ex.Message;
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

        int files = PackageWriter.PendingFiles(_package).Count;
        if (files == 0) return true;

        return await AskAsync(
            T("{0} changed {1} not been saved. Those changes will be lost. Continue?", files, (files == 1 ? "file has" : "files have")));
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
            Title = T("Save the file of this window"),
            SuggestedFileName = suggested,
            DefaultExtension = "xml",
            FileTypeChoices = new[]
            {
                new FilePickerFileType(T("XML file")) { Patterns = new[] { "*.xml" } },
            },
        });
        if (target?.TryGetLocalPath() is not string path) return;

        string file = _current.File;
        int windows = _package.Windows.Count(w => w.File == file);

        Save(() =>
        {
            PackageWriter.SaveFileAs(_package, file, path);
            return T("Saved: {0} ({1} {2})", System.IO.Path.GetFileName(path), windows, (windows == 1 ? "window" : "windows"));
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
            Title = T("Where should the changed files go?"),
            AllowMultiple = false,
        });
        if (folders.FirstOrDefault()?.TryGetLocalPath() is not string dir) return;

        Save(() =>
        {
            var written = PackageWriter.SaveChanged(_package, dir);
            return written.Count switch
            {
                0 => T("Nothing to save."),
                1 => T("Saved: {0}", written[0]),
                _ => T("Saved {0} files into {1}", written.Count, System.IO.Path.GetFileName(dir)),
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
            Title = T("Export the package"),
            SuggestedFileName = "ui-package.zip",
            DefaultExtension = "zip",
            FileTypeChoices = new[]
            {
                new FilePickerFileType(T("ZIP archive")) { Patterns = new[] { "*.zip" } },
            },
        });
        if (target?.TryGetLocalPath() is not string path) return;

        Save(() =>
        {
            PackageWriter.SaveZip(_package, path);
            return T("Exported: {0} ({1} files)", System.IO.Path.GetFileName(path), _package.Files.Count);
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
            var pending = PackageWriter.PendingFiles(_package!);
            StatusText.Text = action();
            _undo.Saved(pending.Except(PackageWriter.PendingFiles(_package!)).ToList());
        }
        catch (Exception ex)
        {
            // A full disk, a read-only folder, a path that vanished. Losing the
            // dirty marks over it would be the worse outcome, and the writer
            // only clears them once it is through.
            StatusText.Text = T("Could not save: ") + ex.Message;
            Core.Diagnostics.Log.Default.Error("Save", ex.Message);
        }

        FillWindowList(force: true);
        // The "new" marks on the file rows are cleared by the writer too.
        if (_listPane == ListPane.Files) FillFileList();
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
            Foreground = Palette.Gold,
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
        string? successor = WindowEvents.ReplacedBy(w.Id);
        if (successor is not null || !IncludeChain.Reaches(_reachable, w))
        {
            var mark = new TextBlock
            {
                Text = successor is null ? T("not included") : T("not used"),
                Foreground = Palette.Gold,
                FontSize = 10.5,
                Margin = new Thickness(6, 0, 0, 0),
                VerticalAlignment = VerticalAlignment.Center,
            };
            ToolTip.SetTip(mark, successor is null
                ? T("No <Include> names {0}, so the game never loads this window.", System.IO.Path.GetFileName(w.File))
                : T("The client never opens this window; it uses {0} instead.", successor));
            DockPanel.SetDock(mark, Dock.Right);
            panel.Children.Add(mark);
        }

        panel.Children.Add(new TextBlock
        {
            Text = System.IO.Path.GetFileName(w.File),
            Foreground = Palette.Faint,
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
        if (!force && WindowList.ItemsSource is not null && filter == _lastFilter)
        {
            SetCount(WindowList.ItemCount, _package.Windows.Count, T("windows"));
            return;
        }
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
        SetCount(rows.Count, _package.Windows.Count, T("windows"));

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
        FontsTab.IsChecked = pane == ListPane.Fonts;
        FilesTab.IsChecked = pane == ListPane.Files;

        WindowList.IsVisible = pane == ListPane.Windows;
        TemplateList.IsVisible = pane == ListPane.Templates;
        TextureList.IsVisible = pane == ListPane.Textures;
        FontList.IsVisible = pane == ListPane.Fonts;
        FileList.IsVisible = pane == ListPane.Files;

        bool windows = pane == ListPane.Windows;
        WindowsBar.IsVisible = ControlsPane.IsVisible = ControlsSplitter.IsVisible = windows;
        Grid.SetRowSpan(ListOf(pane), windows ? 1 : 3);
        NewTemplateButton.IsVisible = pane == ListPane.Templates;
        NewTextureButton.IsVisible = pane == ListPane.Textures;
        NewFontButton.IsVisible = pane == ListPane.Fonts;
        ImportFileButton.IsVisible = pane == ListPane.Files;

        FilterBox.Watermark = pane switch
        {
            ListPane.Templates => T("Filter templates…"),
            ListPane.Textures => T("Filter textures…"),
            ListPane.Fonts => T("Filter fonts…"),
            ListPane.Files => T("Filter files…"),
            _ => T("Filter windows…"),
        };

        FillCurrentList();
    }

    private ListBox ListOf(ListPane pane) => pane switch
    {
        ListPane.Templates => TemplateList,
        ListPane.Textures => TextureList,
        ListPane.Fonts => FontList,
        ListPane.Files => FileList,
        _ => WindowList,
    };

    private void FillCurrentList()
    {
        switch (_listPane)
        {
            case ListPane.Templates: FillTemplateList(); break;
            case ListPane.Textures: FillTextureList(); break;
            case ListPane.Fonts: FillFontList(); break;
            case ListPane.Files: FillFileList(); break;
            default: FillWindowList(); break;
        }
    }

    /// <summary>"shown / all", the count of the original (<c>#wcount</c>).</summary>
    private void SetCount(int shown, int all, string what) =>
        ListCount.Text = shown == all ? T("{0} {1}", all, what) : T("{0} / {1} {2}", shown, all, what);

    /// <summary>One row of the template list: the name, and its type beside it.</summary>
    private static Control TemplateRow(TemplateEntry t) => Row(t.Name, t.ShortType);

    /// <summary>
    /// One row of the texture list: the name, and how often it is used. The
    /// original writes a dash for "never" — worth keeping, because an unused
    /// texture is usually a leftover.
    /// </summary>
    private static Control TextureRow(TextureEntry t) => Row(t.Name, t.Uses > 0 ? $"{t.Uses}×" : "—");

    /// <summary>
    /// One row of the font list: the name, and the font size it declares. The
    /// size rather than the use count, because it is the field that gets
    /// misread (SKILL §4) and two fonts of one family differ by nothing else.
    /// </summary>
    private static Control FontRow(FontEntry f) => Row(f.Name, T("{0:0.#} px", f.Height));

    /// <summary>One row of the file list: the path, and how large it is.</summary>
    private static Control FileRow(PackageFile f) =>
        Row(f.Path, f.Added ? T("new · ") + FileCatalog.Size(f.Bytes) : FileCatalog.Size(f.Bytes));

    private static Control Row(string text, string note)
    {
        var panel = new DockPanel();

        var hint = new TextBlock
        {
            Text = note,
            Foreground = Palette.Faint,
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
        SetCount(rows.Count, all.Count, T("templates"));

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
        SetCount(rows.Count, all.Count, T("textures"));

        if (keep is null) return;
        int back = rows.FindIndex(t => t.Name == keep.Name);
        if (back >= 0) TextureList.SelectedIndex = back;
    }

    /// <summary>The font list — the same shape as the texture list.</summary>
    private void FillFontList()
    {
        if (_package is null) return;

        var keep = FontList.SelectedItem as FontEntry;

        var all = FontCatalog.All(_package);
        var rows = FontCatalog.Filter(all, FilterBox.Text).ToList();

        FontList.ItemsSource = rows;
        SetCount(rows.Count, all.Count, T("fonts"));

        if (keep is null) return;
        int back = rows.FindIndex(f => f.Name == keep.Name);
        if (back >= 0) FontList.SelectedIndex = back;
    }

    /// <summary>
    /// The file list — every file in the package, not only the declared
    /// textures. The difference between the two lists is where the leftovers of
    /// a package edited over years become visible.
    /// </summary>
    private void FillFileList()
    {
        if (_package is null) return;

        var keep = FileList.SelectedItem as PackageFile;

        var all = FileCatalog.All(_package);
        var rows = FileCatalog.Filter(all, FilterBox.Text).ToList();

        FileList.ItemsSource = rows;
        SetCount(rows.Count, all.Count, T("files"));

        if (keep is null) return;
        int back = rows.FindIndex(f => f.Key == keep.Key);
        if (back >= 0) FileList.SelectedIndex = back;
    }

    private void OnFontSelected(object? sender, SelectionChangedEventArgs e)
    {
        if (_context is null || FontList.SelectedItem is not FontEntry f) return;

        _currentFont = f;
        _inspector = Inspector.Font;
        FontInspector.Show(_context, f);
        ShowInspector();
    }

    private void OnFileSelected(object? sender, SelectionChangedEventArgs e)
    {
        if (_context is null || FileList.SelectedItem is not PackageFile f) return;

        _currentFile = f;
        _inspector = Inspector.File;
        FileInspector.Show(_context, f);
        ShowInspector();
    }

    /// <summary>Go to a font by name.</summary>
    private void GoToFont(string name)
    {
        if (_package is null) return;

        ShowList(ListPane.Fonts);

        if (FontList.ItemsSource is not IEnumerable<FontEntry> rows
            || !rows.Any(f => string.Equals(f.Name, name, StringComparison.OrdinalIgnoreCase)))
        {
            FilterBox.Text = "";
            FillFontList();
            rows = FontList.ItemsSource as IEnumerable<FontEntry> ?? Array.Empty<FontEntry>();
        }

        var hit = rows.FirstOrDefault(f => string.Equals(f.Name, name, StringComparison.OrdinalIgnoreCase));
        if (hit is not null) FontList.SelectedItem = hit;
    }

    /// <summary>
    /// Go to a file. The path is resolved the way the drawing layer resolves
    /// one (<see cref="FileResolver"/>) rather than matched exactly: a package
    /// refers to its own assets with and without a leading "custom/", and an
    /// exact match would find neither spelling reliably.
    /// </summary>
    private void GoToFile(string path)
    {
        if (_package is null) return;
        if (FileResolver.Find(_package.Files, path) is not string key) return;

        ShowList(ListPane.Files);

        if (FileList.ItemsSource is not IEnumerable<PackageFile> rows
            || !rows.Any(f => f.Key == key))
        {
            FilterBox.Text = "";
            FillFileList();
            rows = FileList.ItemsSource as IEnumerable<PackageFile> ?? Array.Empty<PackageFile>();
        }

        var hit = rows.FirstOrDefault(f => f.Key == key);
        if (hit is not null) FileList.SelectedItem = hit;
    }

    /// <summary>
    /// The first window that names this font — the "show a window using it"
    /// button on the font pane. Names in a package say nothing on their own;
    /// seeing the font in place is what answers the question.
    /// </summary>
    private void GoToFontUser(string font)
    {
        if (_package is null) return;

        foreach (var win in _package.Windows)
        {
            bool uses = win.Node.DescendantsAndSelf().Any(e =>
                (e.Name.LocalName is "FontName" or "Font")
                && string.Equals(
                    (e.HasElements ? Xml.Tx(e, "Name") : e.Value ?? "").Trim(),
                    font, StringComparison.OrdinalIgnoreCase));

            if (!uses) continue;

            GoToWindow(win);
            StatusText.Text = T("“{0}” names the font “{1}”.", win.Id, font);
            return;
        }

        StatusText.Text = T("No window names the font “{0}” directly — only templates do.", font);
    }

    private void OnTemplateSelected(object? sender, SelectionChangedEventArgs e)
    {
        if (_package is null || TemplateList.SelectedItem is not TemplateEntry t) return;
        if (ReferenceEquals(t, _currentTemplate)) return;

        _currentTemplate = t;
        _inspector = Inspector.Template;
        TemplateInspector.Show(_context, t);
        ShowInspector();
    }

    private void OnTextureSelected(object? sender, SelectionChangedEventArgs e)
    {
        if (_context is null || TextureList.SelectedItem is not TextureEntry t) return;

        _inspector = Inspector.Texture;
        TextureInspector.Show(_context, t);
        ShowInspector();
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
        ShowInspector();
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
        _undo.Close(e.ListChanged ? T("Edit the template list") : T("Edit the template"), FieldControls.Typing);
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
        ShowInspector();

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
        ElementCount.Text = T("{0} elements", _rendered.DefCount);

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
        sb.Append(T("{0} — {1:0} × {2:0} px", win.Id, r.DeclaredWidth, r.DeclaredHeight));

        if (r.Grows)
            sb.Append(T("  ·  content {0:0} × {1:0} px (grows)", r.ContentWidth, r.ContentHeight));

        if (r.Bitmap.Width > r.DeclaredWidth || r.Bitmap.Height > r.DeclaredHeight)
            sb.Append(T("  ·  image {0} × {1} px", r.Bitmap.Width, r.Bitmap.Height));

        sb.Append(T("  ·  {0} of {1} elements drawn", r.Elements.Count, r.DefCount));

        if (r.MissingTemplateCount > 0)
            sb.Append(T("  ·  {0} without template", r.MissingTemplateCount));

        if (r.Failures.Count > 0)
            sb.Append(T("  ·  {0} failed", r.Failures.Count));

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
    /// Show the editor for what was picked last: an element, a template, a
    /// texture, a font or a file.
    /// </summary>
    private void ShowInspector()
    {
        Properties.IsVisible = _inspector == Inspector.Element;
        TemplateInspector.IsVisible = _inspector == Inspector.Template;
        TextureInspector.IsVisible = _inspector == Inspector.Texture;
        FontInspector.IsVisible = _inspector == Inspector.Font;
        FileInspector.IsVisible = _inspector == Inspector.File;
    }

    /// <summary>
    /// Put the selection on one element, wherever it came from. The preview,
    /// the tree and the editor always show the same node — the original does
    /// the same when a tree row is clicked.
    /// </summary>
    private void SelectElement(XElement? def, bool fromPreview)
    {
        _inspector = Inspector.Element;
        ShowInspector();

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
        if (def is null) ElementTree.SelectNode(null);
        UpdateControlButtons();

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
            Redraw: node => AfterStageEdit(node, T("Element menu")),
            Rebuild: picked =>
            {
                SelectElement(picked, fromPreview: false);
                ShowInspector();
            },
            AddControl: () => OnAddControl(this, new RoutedEventArgs()),
            AddComment: () => OnAddComment(this, new RoutedEventArgs()),
            Settings: () => OnSettings(this, new RoutedEventArgs()),
            ConfirmDelete: ConfirmDeleteAsync);

        var menu = ElementMenu.Build(_current.Node, def, Properties, host);
        menu.Open(owner);
        e.Handled = true;
    }

    /// <summary>The element changed on the stage: draw, select, refresh everything around.</summary>
    private void AfterStageEdit(XNode? node, string label)
    {
        if (_current is null) return;

        _current.Dirty = true;
        _undo.Close(label);
        RenderCurrent(node as XElement);
        ElementTree.SelectNode(node);
        Properties.Show(_context, _current, node as XElement);
        FillWindowList(force: true);
        UpdateSaveButtons();
    }

    // -----------------------------------------------------------------
    // Editing on the stage
    // -----------------------------------------------------------------

    /// <summary>The place the element had when the drag or the key press began.</summary>
    private (XElement Def, Placement From)? _dragFrom;

    private bool _nudged;

    /// <summary>
    /// Follow the mouse. Only the picture is drawn along the way; lists, fields
    /// and the undo step wait for <see cref="FinishDrag"/>.
    /// </summary>
    private void DragElement(PreviewControl.EdgeDrag d)
    {
        var def = d.Element.Def;
        if (_dragFrom?.Def != def) _dragFrom = (def, ElementGeometry.Read(def));

        ElementGeometry.MoveEdges(def, _dragFrom.Value.From, d.Left, d.Top, d.Right, d.Bottom);
        RedrawStage(def);
    }

    private void RedrawStage(XElement def)
    {
        if (_context is null || _current is null) return;

        var previous = _rendered;
        _rendered = WindowRenderer.Render(_context, _current);
        Preview.Show(_rendered);
        previous?.Dispose();

        var el = _rendered.Elements.FirstOrDefault(r => ReferenceEquals(r.Def, def));
        Preview.Select(el);
        if (el is not null) DimsText.Text = Describe(el);
    }

    private void FinishDrag(string label)
    {
        _nudged = false;
        if (_dragFrom is not { } from) return;
        _dragFrom = null;

        // Brought back to where it was: nothing to save and nothing to undo.
        if (ElementGeometry.Read(from.Def) == from.From) return;
        AfterStageEdit(from.Def, label);
    }

    private async void OnStageKey(object? sender, Avalonia.Input.KeyEventArgs e)
    {
        if (_current is null) return;

        bool ctrl = e.KeyModifiers.HasFlag(Avalonia.Input.KeyModifiers.Control);
        int step = e.KeyModifiers.HasFlag(Avalonia.Input.KeyModifiers.Shift) ? 10 : 1;
        var def = Preview.Selected?.Def;

        switch (e.Key)
        {
            case Avalonia.Input.Key.Left when def is not null: Nudge(def, -step, 0); break;
            case Avalonia.Input.Key.Right when def is not null: Nudge(def, step, 0); break;
            case Avalonia.Input.Key.Up when def is not null: Nudge(def, 0, -step); break;
            case Avalonia.Input.Key.Down when def is not null: Nudge(def, 0, step); break;

            case Avalonia.Input.Key.C when ctrl && def is not null:
                Properties.Clipboard = ElementEditor.Copy(def);
                break;
            case Avalonia.Input.Key.X when ctrl && def is not null:
                Properties.Clipboard = ElementEditor.Cut(def);
                AfterStageEdit(null, T("Cut"));
                break;
            case Avalonia.Input.Key.V when ctrl && Properties.Clipboard is not null:
                AfterStageEdit(ElementEditor.PasteInto(_current.Node, def, Properties.Clipboard), T("Paste"));
                break;
            case Avalonia.Input.Key.D when ctrl && def is not null:
                AfterStageEdit(ElementEditor.Duplicate(def), T("Duplicate"));
                break;

            case Avalonia.Input.Key.Escape when def is not null:
                Preview.Select(null);
                SelectElement(null, fromPreview: true);
                break;

            case Avalonia.Input.Key.Delete when def is not null:
                e.Handled = true;
                if (!await ConfirmDeleteAsync(T("Delete this element?"))) return;
                ElementEditor.Delete(def);
                AfterStageEdit(null, T("Delete"));
                return;

            default: return;
        }
        e.Handled = true;
    }

    private void Nudge(XElement def, int dx, int dy)
    {
        if (_dragFrom?.Def != def) _dragFrom = (def, ElementGeometry.Read(def));
        _nudged = true;
        ElementGeometry.MoveEdges(def, ElementGeometry.Read(def), dx, dy, dx, dy);
        RedrawStage(def);
    }

    /// <summary>Zoom, and keep the pixel under the mouse where it is.</summary>
    private void ZoomAt(int step, Point at)
    {
        double was = Preview.Zoom;
        var inView = at - StageScroll.Offset;
        // Only the steps that make every pixel the same size.
        double[] stops = { 50, 100, 200, 300 };
        ZoomSlider.Value = step > 0
            ? stops.FirstOrDefault(z => z > ZoomSlider.Value, stops[^1])
            : stops.LastOrDefault(z => z < ZoomSlider.Value, stops[0]);
        if (Preview.Zoom == was) return;

        StageScroll.UpdateLayout();
        StageScroll.Offset = Preview.Rescale(at, was) - inView;
    }

    /// <summary>What the mouse is over, in the numbers the XML has.</summary>
    private static string Describe(RenderedElement el)
    {
        var p = ElementGeometry.Read(el.Def);
        string name = Xml.TxDisplay(el.Def, XmlEdit.TextKey(el.Def)).Trim();
        string what = ControlSchema.NameOf(el.Tag) + (name.Length > 0 ? $" \"{name.Split('\n')[0]}\"" : "");
        string text = T("{0}  ·  X {1:0}, Y {2:0}  ·  {3:0} × {4:0} px", what, p.X, p.Y,
            el.Bounds.Width, el.Bounds.Height);
        string ev = XmlEdit.EventOf(el.Def);
        return ev.Length > 0 ? $"{text}  ·  {ev}" : text;
    }

    private void UpdateControlButtons()
    {
        bool window = _current is not null;
        bool picked = window && ElementTree.SelectedNode is not null;

        EditWindowButton.IsEnabled = window;
        DeleteWindowButton.IsEnabled = window;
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

        string? type = await PickerDialog.PickAsync(this, T("What kind of control?"), types, null);
        if (string.IsNullOrEmpty(type)) return;

        var def = ElementEditor.Create(_current.Node, type, ElementTree.SelectedNode);
        AfterControlEdit(def);

        SelectElement(def, fromPreview: false);
        ShowInspector();
        StatusText.Text = T("Added a {0}. It has no size yet, so it stays out of the preview until you give it one.", ControlSchema.NameOf(type));
    }

    private async void OnAddComment(object? sender, RoutedEventArgs e)
    {
        if (_current is null) return;

        string? text = await PromptDialog.AskAsync(
            this, T("Add a comment"), T("Text of the comment."), "");
        if (text is null) return;

        AfterControlEdit(ElementEditor.CreateComment(_current.Node, text, ElementTree.SelectedNode));
    }

    private async void OnEditControl(object? sender, RoutedEventArgs e)
    {
        switch (ElementTree.SelectedNode)
        {
            case XElement def:
                SelectElement(def, fromPreview: false);
                ShowInspector();
                break;

            case XComment comment:
                string? text = await PromptDialog.AskAsync(
                    this, T("Edit the comment"), T("Text of the comment."),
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
            ? T("the comment \"{0}\"", ElementEditor.CommentText(comment))
            : T("this {0}", ControlSchema.NameOf(((XElement)node).Name.LocalName));

        if (!await ConfirmDeleteAsync(T("Delete {0}?", what))) return;

        XmlEdit.RemoveWithIndent(node);
        _current.Dirty = true;
        _undo.Close(T("Delete the control"));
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
        _undo.Close(T("Edit the controls"));
        RenderCurrent(node as XElement ?? Preview.Selected?.Def);
        ElementTree.SelectNode(node);
        FillWindowList(force: true);
        UpdateSaveButtons();
    }

    /// <summary>Something in the property editor changed.</summary>
    private void OnEdited(object? sender, EditEventArgs e)
    {
        // The property editor reports an edit once it has made it, so the step
        // is already open and only wants a name (UndoStack, "Use").
        _undo.Close(e.WindowDeleted ? T("Delete the window")
            : e.Structure ? T("Edit the element")
            : T("Edit a value"), FieldControls.Typing);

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
    private async Task<bool> AskAsync(string question, Window? owner = null)
    {
        bool answer = false;

        var yes = new Button { Classes = { "accent" }, Content = T("Yes"), Margin = new Thickness(0, 0, 6, 0) };
        var no = new Button { Content = T("Cancel"), IsCancel = true };

        var dialog = new Window
        {
            Title = T("TokaZerk DAoC UI Forge"),
            Width = 380,
            SizeToContent = SizeToContent.Height,
            CanResize = false,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
        };

        yes.Click += (_, _) => { answer = true; dialog.Close(); };
        no.Click += (_, _) => dialog.Close();
        // Otherwise the keys keep going to the element behind the question.
        dialog.Opened += (_, _) => no.Focus();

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

        await dialog.ShowDialog(owner ?? this);
        return answer;
    }
}
