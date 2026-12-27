using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;

namespace DaocUiForge.App;

public partial class App : Application
{
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
        Palette.Apply(Resources);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            // Command line: <package> [window]
            //   [--template=x] [--texture=y] [--font=z] [--file=p].
            // A package path is opened right away — handy during development,
            // and it is what a file manager's "open with" would hand us. The
            // optional window name jumps straight to one window, which is how a
            // preview gets checked without clicking through the list; the four
            // switches do the same for the other panes.
            var args = desktop.Args ?? Array.Empty<string>();
            var positional = args.Where(a => !a.StartsWith('-')).ToArray();

            string? Option(string name) => args
                .FirstOrDefault(a => a.StartsWith($"--{name}=", StringComparison.Ordinal))
                ?[(name.Length + 3)..];

            desktop.MainWindow = new MainWindow(
                positional.ElementAtOrDefault(0),
                positional.ElementAtOrDefault(1),
                Option("template"),
                Option("texture"),
                Option("font"),
                Option("file"));

            // Check for updates in the background, without delaying startup.
            _ = UpdateService.CheckForUpdatesAsync();
        }

        base.OnFrameworkInitializationCompleted();
    }
}
