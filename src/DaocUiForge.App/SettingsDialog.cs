using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using DaocUiForge.Core.Settings;
using SkiaSharp;
using static DaocUiForge.App.FieldControls;
using static DaocUiForge.Core.Localization.Strings;

namespace DaocUiForge.App;

/// <summary>
/// DAoCEd's <c>SettingsDialog</c>. The HTML original has none: a page opened
/// from a file has nowhere to keep anything.
///
/// <para><b>Three groups, not four tabs.</b> DAoCEd spreads eighteen settings
/// over Program, Preview, Saving and Misc; a good half of them describe how it
/// rewrites a file, and this port deliberately does not rewrite files — see
/// <see cref="AppSettings"/> for what was left out and why. What remains fits
/// on one page, and a settings dialog that can be read whole is worth more than
/// one that hides three of its four pages.</para>
///
/// <para>The dialog edits a copy, so Cancel really cancels
/// (<see cref="AppSettings.Copy"/>).</para>
/// </summary>
public sealed class SettingsDialog : Window
{
    private AppSettings? _result;

    private SettingsDialog(AppSettings settings)
    {
        var draft = settings.Copy();

        Title = T("Settings");
        Width = 560;
        SizeToContent = SizeToContent.Height;
        CanResize = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;

        var body = new StackPanel { Margin = new Avalonia.Thickness(16), Spacing = 10 };
        body.Children.Add(Group(T("Program"), ProgramRows(draft)));
        body.Children.Add(Group(T("Preview"), PreviewRows(draft)));
        body.Children.Add(Group(T("Files"), FileRows(draft)));

        var ok = new Button { Classes = { "accent" }, Content = T("Save"), Margin = new Avalonia.Thickness(0, 0, 6, 0) };
        var cancel = new Button { Content = T("Cancel") };

        ok.Click += (_, _) => { _result = draft; Close(); };
        cancel.Click += (_, _) => Close();

        KeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape) Close();
        };

        body.Children.Add(new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Children = { ok, cancel },
        });

        Content = new ScrollViewer { Content = body, MaxHeight = 720 };
    }

    // -----------------------------------------------------------------
    // The groups
    // -----------------------------------------------------------------

    private Grid ProgramRows(AppSettings s)
    {
        var g = NewRows();

        // English is the project's language and German the selectable second
        // one. "Whatever the system says" is the first entry rather than a
        // checkbox: it is a third answer, not a modifier on the other two.
        var languages = new List<string> { T("Use the system's language") };
        languages.AddRange(Core.Localization.Strings.Languages.Select(l => l.Name));

        var language = new ComboBox
        {
            ItemsSource = languages,
            SelectedIndex = s.Language is null
                ? 0
                : 1 + Math.Max(0, Core.Localization.Strings.Languages
                    .ToList().FindIndex(l => l.Code == s.Language)),
            HorizontalAlignment = HorizontalAlignment.Stretch,
        };
        language.SelectionChanged += (_, _) =>
            s.Language = language.SelectedIndex <= 0
                ? null
                : Core.Localization.Strings.Languages[language.SelectedIndex - 1].Code;

        Row(g, T("Language"), language);
        Note(g, T("English is the language this editor is written in; anything a translation does not cover falls back to it. Numbers stay as the XML writes them in either language."), Faint);

        Row(g, T("Package folder"), Browse(
            s.PackageFolder ?? "",
            v => s.PackageFolder = Blank(v),
            T("Choose the folder your UI packages live in")));
        Note(g, T("Where “Open folder…” and the save pickers start. In a game installation that is ui/custom."), Faint);

        // DAoCEd's GameDir. It stayed out of this dialog until the loading
        // existed, on the grounds that a setting which does nothing is worse
        // than no setting (see AppSettings.GameFolder).
        Row(g, T("Game folder"), Browse(
            s.GameFolder ?? "",
            v => s.GameFolder = Blank(v),
            T("Choose the DAoC installation")));
        Note(g, T("The installation itself, the folder holding atlantis/. A package may point at the game's own textures — atlantis/emoticons.tga is a correct reference — and without this they can only be hatched. The folder is read, never written, and never becomes part of your package."), Faint);

        var reopen = new CheckBox
        {
            Content = T("Reopen the last package at startup"),
            IsChecked = s.ReopenLastPackage,
            FontSize = 12,
        };
        reopen.IsCheckedChanged += (_, _) => s.ReopenLastPackage = reopen.IsChecked == true;
        Wide(g, reopen);

        var betas = new CheckBox
        {
            Content = T("Report beta versions too"),
            IsChecked = s.IncludeBetas ?? UpdateService.IsBeta,
            FontSize = 12,
        };
        betas.IsCheckedChanged += (_, _) => s.IncludeBetas = betas.IsChecked == true;
        Wide(g, betas);

        return g;
    }

    private Grid PreviewRows(AppSettings s)
    {
        var g = NewRows();

        // The stage colour is a colour or nothing at all, and "nothing" is the
        // preview's own gradient. A field showing the fallback would claim a
        // colour was set, so the choice is a box of its own and the colour row
        // greys out behind it.
        var picked = Parse(s.StageColor, new SKColor(15, 15, 15));
        var stage = ColorRow(() => picked, c => { picked = c; s.StageColor = Hex(c); }, alpha: false);
        stage.IsEnabled = s.StageColor is not null;

        var gradient = new CheckBox
        {
            Content = T("Use the preview's own gradient"),
            IsChecked = s.StageColor is null,
            FontSize = 12,
        };
        gradient.IsCheckedChanged += (_, _) =>
        {
            bool own = gradient.IsChecked == true;
            stage.IsEnabled = !own;
            s.StageColor = own ? null : Hex(picked);
        };

        Wide(g, gradient);
        Row(g, T("Stage colour"), stage);
        Note(g, T("Behind the window."), Faint);

        Row(g, T("Selection colour"), ColorRow(
            () => Parse(s.SelectionColor, new SKColor(255, 80, 60)),
            c => s.SelectionColor = Hex(c),
            alpha: false));

        Row(g, T("Backdrop image"), Browse(
            s.BackdropImage ?? "",
            v => s.BackdropImage = Blank(v),
            T("Choose a picture to put behind the window"),
            file: true));
        Note(g, T("Your own picture for “Game backdrop” and the game view. Scenes from the three realms are there without it."), Faint);

        return g;
    }

    private Grid FileRows(AppSettings s)
    {
        var g = NewRows();

        Row(g, T("Tag line"), Field(s.TagLine ?? "", v => s.TagLine = Blank(v)));
        Note(g, T("A comment put at the top of a file this editor creates — a new window, say. Files that were loaded keep their own bytes, so nothing is added to those."), Faint);

        var warn = new CheckBox
        {
            Content = T("Ask before deleting"),
            IsChecked = s.WarnBeforeDeleting,
            FontSize = 12,
        };
        warn.IsCheckedChanged += (_, _) => s.WarnBeforeDeleting = warn.IsChecked == true;
        Wide(g, warn);
        Note(g, T("There is no undo yet, so this stays on unless you mean it."), Warn);

        Row(g, T("Folders to leave out"), Field(
            string.Join(", ", s.SkipFolders),
            v => s.SkipFolders = v.Split(',')
                .Select(x => x.Trim()).Where(x => x.Length > 0).ToList()));
        Note(g, T("Folder names, separated by commas, that are not read when a package is loaded, and so are neither shown in the file pane nor written into a ZIP export. A package folder is often a working copy with a whole dependency tree in it, which can outweigh the package itself several times over. Takes effect the next time a package is loaded. Dot-prefixed folders (.git, .DS_Store) are left out anyway and are not a setting."), Faint);

        Note(g, T("Indentation, blank lines and the encoding are not settings here: a file keeps its own, and a created one is laid out like the file beside it."), Faint);

        return g;
    }

    // -----------------------------------------------------------------
    // Small pieces
    // -----------------------------------------------------------------

    /// <summary>A path field with a picker beside it.</summary>
    private Control Browse(string value, Action<string> set, string title, bool file = false)
    {
        var box = Field(value, set);

        var pick = Action("…", title, async () =>
        {
            string? path = file
                ? (await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
                {
                    Title = title,
                    AllowMultiple = false,
                })).FirstOrDefault()?.TryGetLocalPath()
                : (await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
                {
                    Title = title,
                    AllowMultiple = false,
                })).FirstOrDefault()?.TryGetLocalPath();

            // Through the box, so the field and the value cannot disagree.
            if (path is not null) box.Text = path;
        });
        pick.Margin = new Avalonia.Thickness(6, 0, 0, 0);

        var panel = new DockPanel();
        DockPanel.SetDock(pick, Dock.Right);
        panel.Children.Add(pick);
        panel.Children.Add(box);
        return panel;
    }

    private static string? Blank(string v) => string.IsNullOrWhiteSpace(v) ? null : v.Trim();

    /// <summary>
    /// A stored colour. Settings keep them as text, as DAoCEd's settings.ini
    /// does; what cannot be read falls back rather than throwing.
    /// </summary>
    public static SKColor Parse(string? text, SKColor fallback)
    {
        string v = (text ?? "").Trim().TrimStart('#');
        if (v.Length == 3) v = string.Concat(v.Select(c => $"{c}{c}"));
        if (v.Length != 6 || !v.All(Uri.IsHexDigit)) return fallback;

        return new SKColor(
            Convert.ToByte(v[..2], 16), Convert.ToByte(v.Substring(2, 2), 16),
            Convert.ToByte(v.Substring(4, 2), 16));
    }

    private static string Hex(SKColor c) => $"#{c.Red:x2}{c.Green:x2}{c.Blue:x2}";

    /// <summary>
    /// Show the dialog. Returns the edited settings, or null when cancelled —
    /// the caller saves them, because it is the one that knows where.
    /// </summary>
    public static async Task<AppSettings?> EditAsync(Window owner, AppSettings settings)
    {
        var dlg = new SettingsDialog(settings);
        await dlg.ShowDialog(owner);
        return dlg._result;
    }
}
