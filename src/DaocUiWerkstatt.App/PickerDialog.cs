using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Layout;
using Avalonia.Media;
using DaocUiWerkstatt.Core.Editing;

namespace DaocUiWerkstatt.App;

/// <summary>
/// The filterable list behind the "…" buttons of the property editor. Ported
/// from <c>pickFrom</c> of the HTML original (line 2187).
///
/// <para><b>Why a list and not a drop-down.</b> A real package brings around a
/// thousand templates and the reference data some five hundred adapters. A
/// combo box is unusable at that size; a filter box is not.</para>
///
/// <para>The original caps the display at 400 entries to keep the DOM small.
/// Avalonia's <see cref="ListBox"/> virtualises, so the cap is unnecessary
/// here — and a cap that silently hides matches is worse than a long list.</para>
/// </summary>
public sealed class PickerDialog : Window
{
    private readonly IReadOnlyList<Choice> _items;
    private readonly ListBox _list;
    private readonly TextBox _filter;

    /// <summary>The value that was picked, or null when cancelled.</summary>
    private string? _result;

    private PickerDialog(string title, IReadOnlyList<Choice> items, string? current)
    {
        _items = items;

        Title = title;
        Width = 460;
        Height = 560;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = Brush.Parse("#1b1713");

        _filter = new TextBox { Watermark = "Filter…", Margin = new Avalonia.Thickness(0, 0, 0, 6) };
        _filter.TextChanged += (_, _) => Fill();

        _list = new ListBox
        {
            ItemTemplate = new FuncDataTemplate<Choice>((c, _) => Row(c), true),
        };
        _list.DoubleTapped += (_, _) => Accept();

        var cancel = new Button { Content = "Cancel", HorizontalAlignment = HorizontalAlignment.Right };
        cancel.Click += (_, _) => Close();

        var ok = new Button { Content = "Choose", Margin = new Avalonia.Thickness(0, 0, 6, 0) };
        ok.Click += (_, _) => Accept();

        var foot = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Avalonia.Thickness(0, 6, 0, 0),
            Children = { ok, cancel },
        };

        var root = new DockPanel { Margin = new Avalonia.Thickness(10) };
        DockPanel.SetDock(_filter, Dock.Top);
        DockPanel.SetDock(foot, Dock.Bottom);
        root.Children.Add(_filter);
        root.Children.Add(foot);
        root.Children.Add(_list);
        Content = root;

        Fill();

        // Preselect what is set, so the list opens where the user already is.
        if (current is not null)
        {
            var hit = _list.ItemsSource?.Cast<Choice>()
                .FirstOrDefault(c => string.Equals(c.Value, current, StringComparison.OrdinalIgnoreCase));
            if (hit is { } h && h.Value.Length > 0) _list.SelectedItem = h;
        }

        Opened += (_, _) => _filter.Focus();
    }

    /// <summary>One row: the name, and the hint dimmed behind it.</summary>
    private static Control Row(Choice c) => new StackPanel
    {
        Orientation = Orientation.Horizontal,
        Spacing = 8,
        Children =
        {
            new TextBlock { Text = c.Label },
            new TextBlock
            {
                Text = c.Hint,
                Foreground = Brush.Parse("#7a7062"),
                FontSize = 11,
                VerticalAlignment = VerticalAlignment.Center,
            },
        },
    };

    private void Fill()
    {
        var shown = ChoiceList.Filter(_items, _filter.Text).ToList();
        _list.ItemsSource = shown;
        if (shown.Count > 0 && _list.SelectedItem is null) _list.SelectedIndex = 0;
    }

    private void Accept()
    {
        if (_list.SelectedItem is Choice c) _result = c.Value;
        Close();
    }

    /// <summary>
    /// Show the list and wait for a pick. Returns null when the user
    /// cancelled — which is not the same as picking the empty entry, and the
    /// caller has to tell those apart.
    /// </summary>
    public static async Task<string?> PickAsync(
        Window owner, string title, IReadOnlyList<Choice> items, string? current)
    {
        var dlg = new PickerDialog(title, items, current);
        await dlg.ShowDialog(owner);
        return dlg._result;
    }
}
