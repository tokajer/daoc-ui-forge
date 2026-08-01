using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using DaocUiWerkstatt.Core.Settings;
using SkiaSharp;
using static DaocUiWerkstatt.App.FieldControls;

namespace DaocUiWerkstatt.App;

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

        Title = "Settings";
        Width = 560;
        SizeToContent = SizeToContent.Height;
        CanResize = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = Brush.Parse("#1b1713");

        var body = new StackPanel { Margin = new Avalonia.Thickness(16), Spacing = 10 };
        body.Children.Add(Group("Program", ProgramRows(draft)));
        body.Children.Add(Group("Preview", PreviewRows(draft)));
        body.Children.Add(Group("Files", FileRows(draft)));

        var ok = new Button { Content = "Save", Margin = new Avalonia.Thickness(0, 0, 6, 0) };
        var cancel = new Button { Content = "Cancel" };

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

        Row(g, "Package folder", Browse(
            s.PackageFolder ?? "",
            v => s.PackageFolder = Blank(v),
            "Choose the folder your UI packages live in"));
        Note(g, "Where “Open folder…” and the save pickers start. In a game "
                + "installation that is ui/custom.", Faint);

        var reopen = new CheckBox
        {
            Content = "Reopen the last package at startup",
            IsChecked = s.ReopenLastPackage,
            FontSize = 12,
        };
        reopen.IsCheckedChanged += (_, _) => s.ReopenLastPackage = reopen.IsChecked == true;
        Wide(g, reopen);

        return g;
    }

    private Grid PreviewRows(AppSettings s)
    {
        var g = NewRows();

        // The stage colour is a colour or nothing at all, and "nothing" is the
        // preview's own gradient. A field showing the fallback would claim a
        // colour was set, so the choice is a box of its own and the colour row
        // greys out behind it.
        var picked = Parse(s.StageColor, new SKColor(10, 13, 16));
        var stage = ColorRow(() => picked, c => { picked = c; s.StageColor = Hex(c); }, alpha: false);
        stage.IsEnabled = s.StageColor is not null;

        var gradient = new CheckBox
        {
            Content = "Use the preview's own gradient",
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
        Row(g, "Stage colour", stage);
        Note(g, "Behind the window.", Faint);

        Row(g, "Selection colour", ColorRow(
            () => Parse(s.SelectionColor, new SKColor(255, 80, 60)),
            c => s.SelectionColor = Hex(c),
            alpha: false));

        Row(g, "Backdrop image", Browse(
            s.BackdropImage ?? "",
            v => s.BackdropImage = Blank(v),
            "Choose a picture to put behind the window",
            file: true));
        Note(g, "Shown when “Game backdrop” is ticked. Without one the backdrop is "
                + "the painted stand-in: sky, grass, ground and no more.", Faint);

        return g;
    }

    private Grid FileRows(AppSettings s)
    {
        var g = NewRows();

        Row(g, "Tag line", Field(s.TagLine ?? "", v => s.TagLine = Blank(v)));
        Note(g, "A comment put at the top of a file this editor creates — a new "
                + "window, say. Files that were loaded keep their own bytes, so "
                + "nothing is added to those.", Faint);

        var warn = new CheckBox
        {
            Content = "Ask before deleting",
            IsChecked = s.WarnBeforeDeleting,
            FontSize = 12,
        };
        warn.IsCheckedChanged += (_, _) => s.WarnBeforeDeleting = warn.IsChecked == true;
        Wide(g, warn);
        Note(g, "There is no undo yet, so this stays on unless you mean it.", Warn);

        Note(g, "Indentation, blank lines and the encoding are not settings here: a "
                + "file keeps its own, and a created one is laid out like the file "
                + "beside it.", Faint);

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
