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
            desktop.MainWindow = new MainWindow();

            // Updateprüfung im Hintergrund, ohne den Start zu blockieren.
            _ = UpdateService.CheckForUpdatesAsync();
        }

        base.OnFrameworkInitializationCompleted();
    }
}
