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
            // Command line: <package> [window]. A package path is opened right
            // away — handy during development, and it is what a file manager's
            // "open with" would hand us. The optional window name jumps
            // straight to one window, which is how a preview gets checked
            // without clicking through the list.
            var positional = (desktop.Args ?? Array.Empty<string>())
                .Where(a => !a.StartsWith('-')).ToArray();
            desktop.MainWindow = new MainWindow(
                positional.ElementAtOrDefault(0),
                positional.ElementAtOrDefault(1));

            // Check for updates in the background, without delaying startup.
            _ = UpdateService.CheckForUpdatesAsync();
        }

        base.OnFrameworkInitializationCompleted();
    }
}
