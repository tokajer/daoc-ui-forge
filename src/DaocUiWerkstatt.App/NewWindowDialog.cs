using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using DaocUiWerkstatt.Core.Editing;
using DaocUiWerkstatt.Core.Model;

namespace DaocUiWerkstatt.App;

/// <summary>What the dialog was answered with.</summary>
/// <param name="Background">A FullResizeImageTemplate name, or null for an empty window.</param>
public readonly record struct NewWindowAnswer(string Name, int Width, int Height, string? Background);

/// <summary>
/// The dialog behind "+ Window" — DAoCEd's <c>AddWindowWizard</c>. The HTML
/// original has no counterpart: a browser cannot create a file.
///
/// <para><b>One page, not two.</b> DAoCEd asks the name on the first page and
/// the size and background on the second, with Back and Next between them. Four
/// fields do not need paging, and a wizard that cannot be seen whole hides the
/// fact that every one of them can still be changed afterwards.</para>
///
/// <para>The names come from <see cref="PackageEditor.FreeCustomNames"/> — the
/// client accepts exactly <c>custom0_window</c> through <c>custom19_window</c>,
/// so the free ones are a list to pick from rather than something to type and
/// have refused.</para>
/// </summary>
public sealed class NewWindowDialog : Window
{
    /// <summary>DAoCEd's defaults (<c>SetupPage</c>): 184 × 100.</summary>
    private const int DefaultWidth = 184;
    private const int DefaultHeight = 100;

    private NewWindowAnswer? _result;

    private NewWindowDialog(IReadOnlyList<string> names, IReadOnlyList<Choice> backgrounds)
    {
        Title = "Add window";
        Width = 460;
        SizeToContent = SizeToContent.Height;
        CanResize = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = Brush.Parse("#1b1713");

        var name = new ComboBox
        {
            ItemsSource = names,
            SelectedIndex = 0,
            HorizontalAlignment = HorizontalAlignment.Stretch,
        };

        var width = new TextBox { Text = DefaultWidth.ToString() };
        var height = new TextBox { Text = DefaultHeight.ToString() };

        // Label and value are kept apart: the list holds an empty value for
        // "no background", and that is not the same as the text beside it.
        var background = new ComboBox
        {
            ItemsSource = backgrounds.Select(b => b.Label).ToList(),
            SelectedIndex = 0,
            HorizontalAlignment = HorizontalAlignment.Stretch,
        };

        var problem = new TextBlock
        {
            Foreground = FieldControls.Warn,
            FontSize = 11.5,
            TextWrapping = TextWrapping.Wrap,
            IsVisible = false,
        };

        var ok = new Button { Content = "Create", Margin = new Avalonia.Thickness(0, 0, 6, 0) };
        var cancel = new Button { Content = "Cancel" };

        void Judge()
        {
            string? said =
                !Size(width.Text, out _) ? "The width has to be a whole number of pixels."
                : !Size(height.Text, out _) ? "The height has to be a whole number of pixels."
                : null;

            problem.Text = said ?? "";
            problem.IsVisible = said is not null;
            ok.IsEnabled = said is null && name.SelectedItem is string;
        }

        void Accept()
        {
            if (!ok.IsEnabled) return;
            if (name.SelectedItem is not string picked) return;
            Size(width.Text, out int w);
            Size(height.Text, out int h);

            int bg = background.SelectedIndex;
            string? tpl = bg >= 0 && backgrounds[bg].Value.Length > 0 ? backgrounds[bg].Value : null;

            _result = new NewWindowAnswer(picked, w, h, tpl);
            Close();
        }

        width.TextChanged += (_, _) => Judge();
        height.TextChanged += (_, _) => Judge();

        KeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter) Accept();
            else if (e.Key == Key.Escape) Close();
        };

        ok.Click += (_, _) => Accept();
        cancel.Click += (_, _) => Close();

        Judge();

        var rows = FieldControls.NewRows();
        FieldControls.Row(rows, "Name", name);
        FieldControls.Row(rows, "Width", width);
        FieldControls.Row(rows, "Height", height);
        FieldControls.Row(rows, "Background", background);

        Content = new StackPanel
        {
            Margin = new Avalonia.Thickness(16),
            Spacing = 8,
            Children =
            {
                new TextBlock
                {
                    Text = "A new window goes into a file of its own and is announced in the " +
                           "package's include list. The client knows " +
                           $"{PackageEditor.MaxCustomWindows} custom windows by name, so the " +
                           "name is picked from the ones still free.",
                    Foreground = FieldControls.Dim,
                    FontSize = 11.5,
                    TextWrapping = TextWrapping.Wrap,
                },
                rows,
                problem,
                new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    HorizontalAlignment = HorizontalAlignment.Right,
                    Margin = new Avalonia.Thickness(0, 4, 0, 0),
                    Children = { ok, cancel },
                },
            },
        };
    }

    /// <summary>A size field: a whole number of pixels, never negative.</summary>
    private static bool Size(string? text, out int value) =>
        int.TryParse((text ?? "").Trim(), out value) && value >= 0;

    /// <summary>Ask for a new window. Returns null when the user cancelled.</summary>
    public static async Task<NewWindowAnswer?> AskAsync(Window owner, Package pkg)
    {
        var names = PackageEditor.FreeCustomNames(pkg);
        if (names.Count == 0) return null;

        var dlg = new NewWindowDialog(names, ChoiceList.Backgrounds(pkg));
        await dlg.ShowDialog(owner);
        return dlg._result;
    }
}
