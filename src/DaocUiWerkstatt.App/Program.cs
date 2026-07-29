using Avalonia;
using Velopack;

namespace DaocUiWerkstatt.App;

internal static class Program
{
    // Avalonia requires STAThread and must not run any initialisation that
    // depends on a synchronisation context before AppMain.
    [STAThread]
    public static void Main(string[] args)
    {
        // IMPORTANT: Velopack first, before any Avalonia initialisation. This
        // call handles the update lifecycle hooks (first install, update,
        // uninstall). In those cases the process exits right here and the UI
        // never starts.
        VelopackApp.Build().Run();

        BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
    }

    // Used by the Avalonia design tools and by StartWithClassicDesktopLifetime.
    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .WithInterFont()
            .LogToTrace();
}
