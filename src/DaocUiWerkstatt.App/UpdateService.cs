using Velopack;
using Velopack.Sources;

namespace DaocUiWerkstatt.App;

/// <summary>
/// Kapselt die Velopack-Updateprüfung. Die Feed-Quelle ist bewusst
/// an einer Stelle konfiguriert. Standard: GitHub Releases.
///
/// Vor der Auslieferung <see cref="RepoUrl"/> auf das echte Repository
/// setzen. Solange die URL leer ist, tut die Prüfung nichts — praktisch
/// für lokale Entwicklung.
/// </summary>
public static class UpdateService
{
    // TODO: auf das tatsächliche GitHub-Repository setzen, z. B.
    // "https://github.com/DEIN_NUTZER/daoc-ui-werkstatt".
    private const string RepoUrl = "";

    public static async Task CheckForUpdatesAsync()
    {
        if (string.IsNullOrWhiteSpace(RepoUrl))
            return; // keine Feed-Quelle konfiguriert

        try
        {
            var mgr = new UpdateManager(new GithubSource(RepoUrl, null, false));

            // Nur wenn diese Instanz überhaupt über Velopack installiert wurde.
            if (!mgr.IsInstalled)
                return;

            var info = await mgr.CheckForUpdatesAsync();
            if (info == null)
                return; // aktuell

            await mgr.DownloadUpdatesAsync(info);

            // Anwenden beim nächsten Start. Für sofortiges Neustarten
            // stattdessen ApplyUpdatesAndRestart(info) verwenden — dann
            // aber vorher ungespeicherte Änderungen abfragen.
            mgr.WaitExitThenApplyUpdates(info);
        }
        catch
        {
            // Updatefehler dürfen den Programmstart nie verhindern.
        }
    }
}
