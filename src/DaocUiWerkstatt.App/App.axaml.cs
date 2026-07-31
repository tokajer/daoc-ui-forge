using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;

namespace DaocUiWerkstatt.App;

public partial class App : Application
{
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            // Command line: <package> [window] [--template=x] [--texture=y].
            // A package path is opened right away — handy during development,
            // and it is what a file manager's "open with" would hand us. The
            // optional window name jumps straight to one window, which is how a
            // preview gets checked without clicking through the list; the two
            // switches do the same for the template and the texture pane.
            var args = desktop.Args ?? Array.Empty<string>();
            var positional = args.Where(a => !a.StartsWith('-')).ToArray();

            string? Option(string name) => args
                .FirstOrDefault(a => a.StartsWith($"--{name}=", StringComparison.Ordinal))
                ?[(name.Length + 3)..];

            desktop.MainWindow = new MainWindow(
                positional.ElementAtOrDefault(0),
                positional.ElementAtOrDefault(1),
                Option("template"),
                Option("texture"));

            // Check for updates in the background, without delaying startup.
            _ = UpdateService.CheckForUpdatesAsync();
        }

        base.OnFrameworkInitializationCompleted();
    }
}
