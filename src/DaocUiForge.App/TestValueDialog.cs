using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using DaocUiForge.Core.Reference;
using DaocUiForge.Core.Render;
using static DaocUiForge.Core.Localization.Strings;

namespace DaocUiForge.App;

/// <summary>
/// Set what an adapter reports while the preview draws — DAoCEd's
/// <c>AdapterEditDialog</c> ("Testwerte ändern"). Without it a health bar is
/// always at whatever the reference data says, and the empty and the full state
/// of a bar being built can never be seen.
///
/// <para><b>The XML is never touched.</b> A test value is a question about the
/// preview, exactly like the sample data it replaces.</para>
///
/// <para><b>No category filter.</b> DAoCEd offers "All / Player / Group / Pet /
/// Misc" because a Swing list has no other way to cut 500 entries down. This
/// has the filter box the rest of the app uses, which does the same job for any
/// question, not only the five that were thought of — and the categories are not
/// in the reference data anyway (they are the file the value came out of in
/// DAoCEd's own <c>data/adapters/</c>).</para>
///
/// <para><b>Live.</b> Every change redraws the window behind the dialog, which
/// is the point: a bar is judged by looking at it. The dialog therefore does not
/// block with OK and Cancel but stays open with a Close.</para>
/// </summary>
public sealed class TestValueDialog : Window
{
    /// <summary>One row: the adapter, what it reports, and whether that was set by hand.</summary>
    private sealed record Row(string Name, string Shown, bool Overridden, bool IsText);

    private readonly ReferenceData _baseline;
    private readonly TestValues _values;
    private readonly Action _changed;

    private readonly TextBox _filter;
    private readonly ListBox _list;
    private readonly TextBox _value;
    private readonly TextBox _maximum;
    private readonly TextBlock _what;
    private readonly TextBlock _count;
    private readonly Button _set;
    private readonly Button _reset;

    private TestValueDialog(ReferenceData baseline, TestValues values, Action changed)
    {
        _baseline = baseline;
        _values = values;
        _changed = changed;

        Title = T("Test values");
        Width = 520;
        Height = 560;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;

        _filter = new TextBox { Watermark = T("Filter adapters…"), Margin = new Avalonia.Thickness(0, 0, 0, 4) };
        _filter.TextChanged += (_, _) => Fill();

        _count = new TextBlock
        {
            Foreground = Palette.Dim,
            FontSize = 11,
            Margin = new Avalonia.Thickness(2, 0, 0, 4),
        };

        _list = new ListBox { ItemTemplate = new FuncDataTemplate<Row>((r, _) => RowView(r), true) };
        _list.SelectionChanged += (_, _) => ShowSelected();

        _what = new TextBlock
        {
            Foreground = Palette.Dim,
            FontSize = 11.5,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Avalonia.Thickness(0, 6, 0, 4),
        };

        _value = new TextBox { Watermark = T("Value"), MaxHeight = 180 };
        _value.KeyDown += (_, e) => { if (e.Key == Key.Enter && !_value.AcceptsReturn) Apply(); };

        _maximum = new TextBox { Watermark = T("Maximum") };
        _maximum.KeyDown += (_, e) => { if (e.Key == Key.Enter) Apply(); };

        _set = new Button { Classes = { "accent" }, Content = T("Set"), Margin = new Avalonia.Thickness(0, 0, 6, 0) };
        _set.Click += (_, _) => Apply();

        _reset = new Button { Content = T("Back to normal"), Margin = new Avalonia.Thickness(0, 0, 6, 0) };
        _reset.Click += (_, _) =>
        {
            if (Selected is not Row row) return;
            _values.Clear(row.Name);
            After(row.Name);
        };

        var resetAll = new Button { Content = T("Clear all") };
        resetAll.Click += (_, _) =>
        {
            _values.ClearAll();
            After((Selected as Row)?.Name);
        };

        var close = new Button { Content = T("Close"), HorizontalAlignment = HorizontalAlignment.Right };
        close.Click += (_, _) => Close();

        var editor = new StackPanel { Spacing = 4 };
        editor.Children.Add(_what);
        editor.Children.Add(new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("*,8,*"),
            Children =
            {
                Cell(_value, 0),
                Cell(_maximum, 2),
            },
        });
        editor.Children.Add(new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Margin = new Avalonia.Thickness(0, 6, 0, 0),
            Children = { _set, _reset, resetAll },
        });

        var foot = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Avalonia.Thickness(0, 8, 0, 0),
            Children = { close },
        };

        var root = new DockPanel { Margin = new Avalonia.Thickness(10) };
        DockPanel.SetDock(_filter, Dock.Top);
        DockPanel.SetDock(_count, Dock.Top);
        DockPanel.SetDock(editor, Dock.Bottom);
        DockPanel.SetDock(foot, Dock.Bottom);
        root.Children.Add(_filter);
        root.Children.Add(_count);
        root.Children.Add(foot);
        root.Children.Add(editor);
        root.Children.Add(_list);
        Content = root;

        Fill();
        ShowSelected();
        Opened += (_, _) => _filter.Focus();
    }

    private static Control Cell(Control c, int column)
    {
        Grid.SetColumn(c, column);
        return c;
    }

    private object? Selected => _list.SelectedItem;

    /// <summary>The adapters, with what they currently report.</summary>
    private void Fill()
    {
        var live = _values.Apply(_baseline);
        string query = _filter.Text ?? "";

        var rows = new List<Row>();
        var seen = new HashSet<string>(StringComparer.Ordinal);

        void Add(string name, bool isText)
        {
            if (!seen.Add(name)) return;
            if (query.Length > 0 && !name.Contains(query, StringComparison.OrdinalIgnoreCase)) return;

            string shown = isText
                ? SampleData.Expand(live.Texts.GetValueOrDefault(name, ""), live)
                : live.Current.GetValueOrDefault(name, "")
                  + (live.Max.TryGetValue(name, out var m) ? " / " + m : "");

            rows.Add(new Row(name, shown, _values.Has(name), isText));
        }

        foreach (string name in _baseline.Current.Keys) Add(name, isText: false);
        foreach (string name in _baseline.Texts.Keys) Add(name, isText: true);

        rows.Sort(static (a, b) => string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase));

        string? keep = (Selected as Row)?.Name;
        _list.ItemsSource = rows;

        int back = keep is null ? -1 : rows.FindIndex(r => r.Name == keep);
        _list.SelectedIndex = back >= 0 ? back : (rows.Count > 0 ? 0 : -1);

        int all = _baseline.Current.Count + _baseline.Texts.Keys.Count(k => !_baseline.Current.ContainsKey(k));
        _count.Text = (rows.Count == all ? T("{0} adapters", all) : T("{0} / {1} adapters", rows.Count, all))
                      + (_values.Count > 0 ? T("  ·  {0} set by hand", _values.Count) : "");
    }

    private static Control RowView(Row r)
    {
        var panel = new DockPanel();

        var value = new TextBlock
        {
            Text = r.Shown.Split('\n')[0],
            MaxWidth = 260,
            TextTrimming = TextTrimming.CharacterEllipsis,
            Foreground = r.Overridden ? Palette.Gold : Palette.Faint,
            FontSize = 11,
            Margin = new Avalonia.Thickness(8, 0, 0, 0),
            VerticalAlignment = VerticalAlignment.Center,
        };
        DockPanel.SetDock(value, Dock.Right);
        panel.Children.Add(value);

        panel.Children.Add(new TextBlock
        {
            Text = r.Name,
            TextTrimming = TextTrimming.CharacterEllipsis,
            VerticalAlignment = VerticalAlignment.Center,
        });
        return panel;
    }

    /// <summary>Put the picked adapter into the two boxes.</summary>
    private void ShowSelected()
    {
        if (Selected is not Row row)
        {
            _what.Text = T("Pick an adapter.");
            _value.Text = _maximum.Text = "";
            _value.IsEnabled = _maximum.IsEnabled = _set.IsEnabled = _reset.IsEnabled = false;
            return;
        }

        var live = _values.Apply(_baseline);

        _value.IsEnabled = _set.IsEnabled = true;
        _reset.IsEnabled = row.Overridden;

        // A text adapter has no maximum, and a box that changes nothing is
        // worse than no box (the same call as the opacity fields in the
        // settings dialog).
        _maximum.IsEnabled = !row.IsText;

        _value.Text = row.IsText
            ? live.Texts.GetValueOrDefault(row.Name, "")
            : live.Current.GetValueOrDefault(row.Name, "");
        // A list is a text with a line per row and tabs between its columns.
        _value.AcceptsReturn = _value.AcceptsTab = _value.Text.Contains('\n');
        _maximum.Text = row.IsText ? "" : live.Max.GetValueOrDefault(row.Name, "");

        _what.Text = row.IsText
            ? T("{0} — text. The preview shows this wherever the adapter is named.", row.Name)
            : T("{0} — a number. With a maximum beside it a bar fills to value / maximum; without one a value between 0 and 100 counts as a percentage.", row.Name);
    }

    private void Apply()
    {
        if (Selected is not Row row) return;

        _values.Set(_baseline, row.Name, (_value.Text ?? "").TrimEnd(), (_maximum.Text ?? "").Trim());
        After(row.Name);
    }

    /// <summary>Rebuild the list, keep the row, and redraw what is behind us.</summary>
    private void After(string? keep)
    {
        _changed();
        Fill();

        if (keep is not null && _list.ItemsSource is IEnumerable<Row> rows)
        {
            var hit = rows.FirstOrDefault(r => r.Name == keep);
            if (hit is not null) _list.SelectedItem = hit;
        }

        ShowSelected();
    }

    /// <summary>
    /// The same beside a window that stays usable, for the game view.
    /// </summary>
    public static TestValueDialog Open(Window owner, ReferenceData baseline, TestValues values, Action changed)
    {
        // At the left edge: in the middle it would cover the bars it is about.
        var dialog = new TestValueDialog(baseline, values, changed)
        {
            WindowStartupLocation = WindowStartupLocation.Manual,
            Position = owner.Position + new Avalonia.PixelVector(16, 60),
            Width = 420,
        };
        dialog.Show(owner);
        return dialog;
    }

    /// <summary>Go to one adapter, ready to type its value.</summary>
    public void Pick(string adapter)
    {
        _filter.Text = "";
        Fill();
        if (_list.ItemsSource is not IEnumerable<Row> rows
            || rows.FirstOrDefault(r => r.Name.Equals(adapter, StringComparison.OrdinalIgnoreCase)) is not { } row) return;
        _list.SelectedItem = row;
        _list.ScrollIntoView(row);
        _value.Focus();
        _value.SelectAll();
    }

    /// <summary>
    /// Open the dialog. It edits <paramref name="values"/> in place and calls
    /// <paramref name="changed"/> after every change, so the window behind it
    /// is redrawn while values are typed.
    /// </summary>
    public static Task ShowAsync(Window owner, ReferenceData baseline, TestValues values,
        Action changed) =>
        new TestValueDialog(baseline, values, changed).ShowDialog(owner);
}
