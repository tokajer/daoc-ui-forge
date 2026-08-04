using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using static DaocUiWerkstatt.Core.Localization.Strings;

namespace DaocUiWerkstatt.App;

/// <summary>
/// One line of text with an OK and a Cancel — the counterpart of the browser's
/// <c>prompt()</c>, which the original uses for every name it asks for
/// (<c>#bNewTpl</c>, <c>#mAsset</c>, <c>#bNewWin</c>). Avalonia brings nothing
/// of the kind, so here it is.
///
/// <para><b>More than <c>prompt()</c> in one respect:</b> the caller may hand
/// over a check that runs while the text is typed. A browser prompt can only
/// take the answer and then complain, which is how the original finds out that
/// a name is taken — after the dialog has closed and the answer is gone. Saying
/// it under the field, and refusing OK while it holds, costs the same code and
/// asks once instead of twice.</para>
/// </summary>
public sealed class PromptDialog : Window
{
    private string? _result;

    private PromptDialog(string title, string label, string value, Func<string, string?>? check)
    {
        Title = title;
        Width = 420;
        SizeToContent = SizeToContent.Height;
        CanResize = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = Brush.Parse("#1b1713");

        var box = new TextBox { Text = value, Watermark = label };

        var problem = new TextBlock
        {
            Foreground = FieldControls.Warn,
            FontSize = 11.5,
            TextWrapping = TextWrapping.Wrap,
            IsVisible = false,
        };

        var ok = new Button { Content = T("OK"), Margin = new Avalonia.Thickness(0, 0, 6, 0) };
        var cancel = new Button { Content = T("Cancel") };

        void Judge()
        {
            string now = box.Text ?? "";
            string? said = now.Trim().Length == 0 ? null : check?.Invoke(now);

            problem.Text = said ?? "";
            problem.IsVisible = said is not null;
            ok.IsEnabled = now.Trim().Length > 0 && said is null;
        }

        void Accept()
        {
            if (!ok.IsEnabled) return;
            _result = box.Text;
            Close();
        }

        box.TextChanged += (_, _) => Judge();
        box.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter) Accept();
            else if (e.Key == Key.Escape) Close();
        };

        ok.Click += (_, _) => Accept();
        cancel.Click += (_, _) => Close();

        Judge();

        Content = new StackPanel
        {
            Margin = new Avalonia.Thickness(16),
            Spacing = 8,
            Children =
            {
                new TextBlock
                {
                    Text = label,
                    Foreground = FieldControls.Dim,
                    FontSize = 11.5,
                    TextWrapping = TextWrapping.Wrap,
                },
                box,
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

        // The whole point of the dialog is to type in it, and the suggested
        // value is a suggestion — selected, so the first keystroke replaces it.
        Opened += (_, _) =>
        {
            box.Focus();
            box.SelectAll();
        };
    }

    /// <summary>
    /// Ask for a line of text. Returns null when the user cancelled.
    /// </summary>
    /// <param name="check">
    /// Optional. Gets the text as it is typed and returns what is wrong with
    /// it, or null when nothing is. OK stays out of reach while it says
    /// something.
    /// </param>
    public static async Task<string?> AskAsync(
        Window owner, string title, string label, string value = "",
        Func<string, string?>? check = null)
    {
        var dlg = new PromptDialog(title, label, value, check);
        await dlg.ShowDialog(owner);
        return dlg._result;
    }
}
