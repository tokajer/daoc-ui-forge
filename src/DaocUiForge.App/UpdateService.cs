using DaocUiForge.Core.Diagnostics;
using Velopack;
using Velopack.Locators;
using Velopack.Sources;

namespace DaocUiForge.App;

/// <summary>
/// The update check against the GitHub releases, through Velopack.
///
/// <para>On Linux the AppImage can replace itself. Everywhere else the program
/// only says that there is a new version and opens its download page.</para>
/// </summary>
public static class UpdateService
{
    private const string RepoUrl = "https://github.com/tokajer/daoc-ui-forge";

    private static UpdateManager? _manager;
    private static UpdateInfo? _found;

    public static bool Downloaded { get; private set; }

    /// <summary>Whether the updater starts the program again.</summary>
    public static bool RestartAfterExit { get; set; }

    public static bool CanInstall => OperatingSystem.IsLinux();

    /// <summary>Whether the installed version is a beta itself.</summary>
    public static bool IsBeta =>
        VelopackLocator.GetDefault(null).CurrentlyInstalledVersion?.IsPrerelease == true;

    /// <summary>The page of a release. The tag is the one release.yml creates.</summary>
    public static Uri PageOf(string version) => new($"{RepoUrl}/releases/tag/v{version}");

    /// <summary>The newer version, or null when there is none or the check failed.</summary>
    /// <param name="betas">Betas too; null when the user never chose, see <see cref="IsBeta"/>.</param>
    public static async Task<string?> CheckAsync(bool? betas)
    {
        try
        {
            _manager = new UpdateManager(new GithubSource(RepoUrl, null, betas ?? IsBeta));

            // Not packed by Velopack, so a development build.
            if (!_manager.IsInstalled) return null;

            _found = await _manager.CheckForUpdatesAsync();
            return _found?.TargetFullRelease.Version.ToString();
        }
        catch (Exception ex)
        {
            // Being offline must not bother anybody at startup.
            Log.Default.Info("Update", ex.Message);
            return null;
        }
    }

    public static async Task DownloadAsync(Action<int> progress)
    {
        await _manager!.DownloadUpdatesAsync(_found!, progress);
        Downloaded = true;
    }

    /// <summary>
    /// Hand a downloaded update to the updater. Only on the way out: it waits
    /// 60 seconds for the program to end and then gives up.
    /// </summary>
    public static void ApplyOnExit()
    {
        if (!Downloaded) return;
        try
        {
            _manager!.WaitExitThenApplyUpdates(_found!.TargetFullRelease, silent: true, restart: RestartAfterExit);
        }
        catch (Exception ex)
        {
            Log.Default.Error("Update", ex.Message);
        }
    }
}
