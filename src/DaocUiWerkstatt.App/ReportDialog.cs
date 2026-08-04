using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using DaocUiWerkstatt.Core.Inspection;
using static DaocUiWerkstatt.Core.Localization.Strings;

namespace DaocUiWerkstatt.App;

/// <summary>
/// The inspection report on screen. Counterpart of <c>#bReport</c> in the HTML
/// original (line 3078), which downloads <c>pruefbericht.txt</c> and puts a
/// summary in a toast.
///
/// <para><b>Shown rather than downloaded.</b> In the browser there was no other
/// way — a file was the only place to put a long text. On the desktop, having
/// to open a download to find out what is wrong with the package in front of
/// you is a detour. The text is on screen and can still be saved.</para>
/// </summary>
public sealed class ReportDialog : Window
{
    private readonly InspectionReport _report;

    private ReportDialog(InspectionReport report)
    {
        _report = report;

        Title = T("Inspection report");
        Width = 720;
        Height = 620;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = Brush.Parse("#1b1713");

        var summary = new TextBlock
        {
            Text = report.Summary,
            Foreground = Brush.Parse(report.IsClean ? "#8fbf6f" : "#c8a04a"),
            Margin = new Avalonia.Thickness(0, 0, 0, 8),
            TextWrapping = TextWrapping.Wrap,
        };

        // Read-only rather than a TextBlock, so the text can be selected and
        // copied — half the use of a report is pasting a line of it somewhere.
        //
        // The TextBox brings its own ScrollViewer, which is why the scrollbars
        // are set on it through the attached properties. Putting it inside a
        // ScrollViewer of its own would nest two scrolling mechanisms: the
        // inner one would be given infinite height and never scroll.
        var text = new TextBox
        {
            Text = report.ToText(),
            IsReadOnly = true,
            AcceptsReturn = true,
            TextWrapping = TextWrapping.NoWrap,
            FontFamily = new FontFamily("monospace"),
            FontSize = 12,
            Background = Brush.Parse("#141110"),
            BorderThickness = new Avalonia.Thickness(1),
        };
        ScrollViewer.SetHorizontalScrollBarVisibility(text, ScrollBarVisibility.Auto);
        ScrollViewer.SetVerticalScrollBarVisibility(text, ScrollBarVisibility.Auto);

        var save = new Button { Content = T("Save as text…"), Margin = new Avalonia.Thickness(0, 0, 6, 0) };
        save.Click += async (_, _) => await SaveAsync();

        var close = new Button { Content = T("Close") };
        close.Click += (_, _) => Close();

        var foot = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Avalonia.Thickness(0, 8, 0, 0),
            Children = { save, close },
        };

        var root = new DockPanel { Margin = new Avalonia.Thickness(10) };
        DockPanel.SetDock(summary, Dock.Top);
        DockPanel.SetDock(foot, Dock.Bottom);
        root.Children.Add(summary);
        root.Children.Add(foot);
        root.Children.Add(text);
        Content = root;
    }

    private async Task SaveAsync()
    {
        var target = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = T("Save the report"),
            SuggestedFileName = "inspection-report.txt",
            DefaultExtension = "txt",
            FileTypeChoices = new[]
            {
                new FilePickerFileType(T("Text file")) { Patterns = new[] { "*.txt" } },
            },
        });
        if (target?.TryGetLocalPath() is not string path) return;

        try
        {
            await File.WriteAllTextAsync(path, _report.ToText());
            Title = T("Inspection report — saved to ") + System.IO.Path.GetFileName(path);
        }
        catch (Exception ex)
        {
            Title = T("Inspection report — could not save: ") + ex.Message;
        }
    }

    public static Task ShowAsync(Window owner, InspectionReport report) =>
        new ReportDialog(report).ShowDialog(owner);
}
