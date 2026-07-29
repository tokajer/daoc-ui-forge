using Avalonia;
using Velopack;

namespace DaocUiWerkstatt.App;

internal static class Program
{
    // Avalonia benötigt STAThread und darf keine synchronisationsabhängige
    // Initialisierung vor AppMain aufrufen.
    [STAThread]
    public static void Main(string[] args)
    {
        // WICHTIG: Velopack zuerst, noch vor jeglicher Avalonia-Initialisierung.
        // Dieser Aufruf verarbeitet die Update-Lebenszyklus-Hooks (erste
        // Installation, Update, Deinstallation). In diesen Fällen beendet
        // sich der Prozess hier selbst und startet die UI gar nicht.
        VelopackApp.Build().Run();

        BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
    }

    // Von Avalonia-Designtools und StartWithClassicDesktopLifetime genutzt.
    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .WithInterFont()
            .LogToTrace();
}
