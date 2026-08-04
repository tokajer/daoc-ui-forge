using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using DaocUiWerkstatt.Core.Diagnostics;
using static DaocUiWerkstatt.Core.Localization.Strings;

namespace DaocUiWerkstatt.App;

/// <summary>
/// The log on screen — DAoCEd's <c>ShowLogAction</c> and its <c>LogDialog</c>.
/// Until now a loading warning went to the status line, where the next message
/// overwrote it: a package with three broken files said so three times in a row
/// and left nothing behind but the last of them.
///
/// <para><b>Live.</b> The window stays open and follows the sink, so the entries
/// a redraw or an inspection run makes appear while they are being made. The
/// sink is written from the report thread as well, hence the hop onto the UI
/// thread.</para>
///
/// <para><b>One window, not one per click.</b> A second copy would show the same
/// entries beside the first, so the open one is raised instead.</para>
/// </summary>
public sealed class LogDialog : Window
{
    private static LogDialog? _open;

    private readonly Log _log;
    private readonly ListBox _list;
    private readonly TextBlock _count;
    private readonly CheckBox _follow;
    private readonly ComboBox _level;

    /// <summary>The levels the filter offers, least severe first.</summary>
    private static readonly LogLevel[] Levels =
        { LogLevel.Debug, LogLevel.Info, LogLevel.Warning, LogLevel.Error };

    private LogDialog(Log log)
    {
        _log = log;

        Title = T("Log");
        Width = 760;
        Height = 480;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = Brush.Parse("#1b1713");

        _level = new ComboBox
        {
            ItemsSource = new[] { T("Everything"), T("Info and worse"), T("Warnings and errors"), T("Errors only") },
            SelectedIndex = 1,
            Width = 190,
            Margin = new Avalonia.Thickness(0, 0, 8, 0),
        };
        _level.SelectionChanged += (_, _) => Fill();

        _follow = new CheckBox
        {
            Content = T("Follow"),
            IsChecked = true,
            FontSize = 12,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Avalonia.Thickness(0, 0, 8, 0),
        };

        _count = new TextBlock
        {
            Foreground = FieldControls.Dim,
            FontSize = 11.5,
            VerticalAlignment = VerticalAlignment.Center,
        };

        _list = new ListBox
        {
            ItemTemplate = new FuncDataTemplate<LogEntry>((e, _) => Row(e), true),
            Background = Brush.Parse("#141110"),
        };
        ScrollViewer.SetHorizontalScrollBarVisibility(_list, ScrollBarVisibility.Auto);

        var head = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Margin = new Avalonia.Thickness(0, 0, 0, 6),
            Children = { _level, _follow, _count },
        };

        var save = new Button { Content = T("Save as text…"), Margin = new Avalonia.Thickness(0, 0, 6, 0) };
        save.Click += async (_, _) => await SaveAsync();

        var clear = new Button { Content = T("Clear"), Margin = new Avalonia.Thickness(0, 0, 6, 0) };
        clear.Click += (_, _) => _log.Clear();

        var close = new Button { Content = T("Close") };
        close.Click += (_, _) => Close();

        var foot = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Avalonia.Thickness(0, 8, 0, 0),
            Children = { save, clear, close },
        };

        var root = new DockPanel { Margin = new Avalonia.Thickness(10) };
        DockPanel.SetDock(head, Dock.Top);
        DockPanel.SetDock(foot, Dock.Bottom);
        root.Children.Add(head);
        root.Children.Add(foot);
        root.Children.Add(_list);
        Content = root;

        _log.Changed += OnLogChanged;
        Closed += (_, _) =>
        {
            _log.Changed -= OnLogChanged;
            if (ReferenceEquals(_open, this)) _open = null;
        };

        Fill();
    }

    /// <summary>
    /// The sink is written from the inspection thread too, so the refill has to
    /// hop over. Posted rather than awaited: a drawing pass that logs a hundred
    /// warnings must not wait for the list to rebuild a hundred times.
    /// </summary>
    private void OnLogChanged(object? sender, EventArgs e) =>
        Dispatcher.UIThread.Post(Fill, DispatcherPriority.Background);

    private LogLevel Floor => _level.SelectedIndex switch
    {
        0 => LogLevel.Debug,
        2 => LogLevel.Warning,
        3 => LogLevel.Error,
        _ => LogLevel.Info,
    };

    private void Fill()
    {
        var all = _log.Entries();
        var rows = all.Where(e => e.Level >= Floor).ToList();

        _list.ItemsSource = rows;

        var counts = _log.Counts();
        string tally = T("{0} errors · {1} warnings", counts[LogLevel.Error], counts[LogLevel.Warning]);
        _count.Text = rows.Count == all.Count
            ? T("{0} entries  ·  {1}", all.Count, tally)
            : T("{0} / {1} entries  ·  {2}", rows.Count, all.Count, tally);

        if (_log.Dropped > 0) _count.Text += T("  ·  {0} older dropped", _log.Dropped);

        // The last line is the one that matters while something is running.
        if (_follow.IsChecked == true && rows.Count > 0)
            _list.ScrollIntoView(rows.Count - 1);
    }

    private static Control Row(LogEntry e)
    {
        var panel = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 8,
        };

        panel.Children.Add(new TextBlock
        {
            Text = e.Time.ToString("HH:mm:ss"),
            Foreground = FieldControls.Faint,
            FontFamily = new FontFamily("monospace"),
            FontSize = 11.5,
            VerticalAlignment = VerticalAlignment.Center,
        });

        panel.Children.Add(new TextBlock
        {
            Text = Log.Tag(e.Level),
            Foreground = Colour(e.Level),
            FontSize = 11.5,
            Width = 52,
            VerticalAlignment = VerticalAlignment.Center,
        });

        panel.Children.Add(new TextBlock
        {
            Text = e.Source,
            Foreground = FieldControls.Dim,
            FontSize = 11.5,
            Width = 62,
            VerticalAlignment = VerticalAlignment.Center,
        });

        panel.Children.Add(new TextBlock
        {
            Text = e.Message,
            FontSize = 12,
            VerticalAlignment = VerticalAlignment.Center,
        });

        return panel;
    }

    private static IBrush Colour(LogLevel level) => level switch
    {
        LogLevel.Error => FieldControls.DangerBrush,
        LogLevel.Warning => FieldControls.Warn,
        LogLevel.Debug => FieldControls.Faint,
        _ => FieldControls.Good,
    };

    private async Task SaveAsync()
    {
        var target = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = T("Save the log"),
            SuggestedFileName = "daoc-ui-forge-log.txt",
            DefaultExtension = "txt",
            FileTypeChoices = new[]
            {
                new FilePickerFileType(T("Text file")) { Patterns = new[] { "*.txt" } },
            },
        });
        if (target?.TryGetLocalPath() is not string path) return;

        try
        {
            await File.WriteAllTextAsync(path, _log.ToText());
            Title = T("Log — saved to ") + System.IO.Path.GetFileName(path);
        }
        catch (Exception ex)
        {
            Title = T("Log — could not save: ") + ex.Message;
        }
    }

    /// <summary>
    /// Open the log, or raise the one that is already open. Not modal: the
    /// point is to watch it while working, which is also why it is a window of
    /// its own rather than a pane.
    ///
    /// <para>Named <c>Open</c> rather than <c>Show</c>, which
    /// <see cref="Window"/> already has with the same parameter.</para>
    /// </summary>
    public static void Open(Window owner, Log? log = null)
    {
        if (_open is not null)
        {
            _open.Activate();
            return;
        }

        _open = new LogDialog(log ?? Log.Default);
        _open.Show(owner);
    }
}
