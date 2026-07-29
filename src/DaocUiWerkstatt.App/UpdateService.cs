using Velopack;
using Velopack.Sources;

namespace DaocUiWerkstatt.App;

/// <summary>
/// Wraps the Velopack update check. The feed source is deliberately
/// configured in exactly one place. Default: GitHub releases.
///
/// Set <see cref="RepoUrl"/> to the real repository before shipping. While
/// the URL is empty the check does nothing, which is what local development
/// wants.
/// </summary>
public static class UpdateService
{
    // TODO: point this at the actual GitHub repository, e.g.
    // "https://github.com/YOUR_USER/daoc-ui-forge".
    private const string RepoUrl = "";

    public static async Task CheckForUpdatesAsync()
    {
        if (string.IsNullOrWhiteSpace(RepoUrl))
            return; // no feed source configured

        try
        {
            var mgr = new UpdateManager(new GithubSource(RepoUrl, null, false));

            // Only if this instance was installed through Velopack at all.
            if (!mgr.IsInstalled)
                return;

            var info = await mgr.CheckForUpdatesAsync();
            if (info == null)
                return; // already up to date

            await mgr.DownloadUpdatesAsync(info);

            // Apply on next start. For an immediate restart use
            // ApplyUpdatesAndRestart(info) instead — but then ask about
            // unsaved changes first.
            mgr.WaitExitThenApplyUpdates(info);
        }
        catch
        {
            // A failed update must never keep the program from starting.
        }
    }
}
