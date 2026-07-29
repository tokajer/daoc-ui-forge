using DaocUiWerkstatt.Core.Ingest;
using DaocUiWerkstatt.Core.Model;
using DaocUiWerkstatt.Core.Render;
using Xunit;

namespace DaocUiWerkstatt.Tests;

/// <summary>
/// Die Idee von <c>check.js</c> aus dem Original: die Zeichenschicht gegen
/// ein ECHTES Paket laufen lassen. Synthetische Test-XML trifft keine
/// falschen Annahmen über gewachsene Vorlagenstrukturen — ein Paket mit
/// 107 Fenstern und 1086 Vorlagen tut das sehr wohl
/// (<c>.claude/skills/daoc-format/pruefung.md</c>).
///
/// <para>Echte Pakete gehören nicht ins Repo (fremdes Urheberrecht). Der
/// Pfad kommt darum aus <c>DAOC_PKG</c>; auf der Entwicklungsmaschine liegt
/// unter <c>ui-files/custom</c> eines (gitignoriert), das als Rückfall dient.
/// Ohne beides wird der Test übersprungen, damit CI grün bleibt.</para>
///
/// <para>Geprüft werden nur <b>paketunabhängige</b> Zusagen — keine
/// festen Zählwerte, die mit einem anderen Paket bedeutungslos wären. Für
/// Zahlen und PNG zum Ansehen gibt es
/// <c>tools/DaocUiWerkstatt.Rauchtest</c>.</para>
/// </summary>
public class EchtesPaketTests
{
    /// <summary>Paketwurzel oder null. Nicht <c>ui-files/</c> selbst nehmen — sonst
    /// greift die Wurzeltiefen-Regel falsch und mischt Varianten (SKILL §6).</summary>
    private static string? PackagePath()
    {
        string? env = Environment.GetEnvironmentVariable("DAOC_PKG");
        if (!string.IsNullOrWhiteSpace(env) && Directory.Exists(env)) return env;

        // Vom Testverzeichnis (bin/Debug/netX) zur Repo-Wurzel hochlaufen.
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            string local = Path.Combine(dir.FullName, "ui-files", "custom");
            if (Directory.Exists(local)) return local;
            dir = dir.Parent;
        }
        return null;
    }

    [Fact]
    public void AlleFensterZeichnenOhneAusnahmeUndOhneUnbekanntenTyp()
    {
        string? path = PackagePath();

        // Kein Paket da → nichts zu prüfen. xUnit 2.9 kann einen Test nicht
        // zur Laufzeit als „übersprungen" melden (das kommt erst mit v3),
        // darum ein stiller Rücksprung statt eines Fehlschlags. Ein
        // Fehlschlag wäre schlimmer: dann wäre CI dauerhaft rot, obwohl
        // echte Pakete dort nie liegen dürfen.
        if (path is null) return;

        var pkg = PackageLoader.LoadFromDirectory(path);
        Assert.NotEmpty(pkg.Windows);

        using var ctx = new RenderContext(pkg);

        int defs = 0, drawn = 0;
        var unknown = new SortedSet<string>(StringComparer.Ordinal);
        var failures = new List<string>();

        foreach (var win in pkg.Windows)
        {
            using var res = WindowRenderer.Render(ctx, win);

            defs += res.DefCount;
            drawn += res.Elements.Count;
            foreach (var f in res.Failures)
                failures.Add($"{win.Id} / {f.Tag}: {f.Message}");

            // Das Bild darf kleiner werden als der Inhalt nur, wenn die
            // Notbremse gegriffen hat.
            Assert.False(res.Clipped, $"{win.Id}: Bild an der Obergrenze abgeschnitten");
            Assert.True(res.Bitmap.Width >= res.DeclaredWidth,
                $"{win.Id}: Bild schmaler als deklariert");
            Assert.True(res.Bitmap.Height >= res.DeclaredHeight,
                $"{win.Id}: Bild flacher als deklariert");

            // Jedes gezeichnete Element muss im Bild liegen — darauf setzt
            // später die Mausauswahl auf.
            foreach (var el in res.Elements)
            {
                Assert.True(el.Bounds.Left >= 0 && el.Bounds.Top >= 0,
                    $"{win.Id} / {el.Tag}: Lage links/oberhalb des Bildes ({el.Bounds})");
                Assert.True(el.Bounds.Left <= res.Bitmap.Width
                            && el.Bounds.Top <= res.Bitmap.Height,
                    $"{win.Id} / {el.Tag}: Lage außerhalb des Bildes ({el.Bounds})");
            }

            // Elementtypen, die der Renderer nicht kennt (im Original der
            // Zweig `default: return null`). Verlässlich zählbar nur bei
            // Fenstern ohne Reiter — sonst fehlen Elemente zu Recht.
            if (res.Tabs.Count == 0 && res.Elements.Count < res.DefCount)
            {
                var gezeichnet = res.Elements.Select(e => e.Def).ToHashSet();
                foreach (var def in win.Node.Elements()
                             .Where(e => e.Name.LocalName.EndsWith("Def", StringComparison.Ordinal))
                             .Where(e => Xml.Tx(e, "Visible") != "false")
                             .Where(e => !gezeichnet.Contains(e)))
                    unknown.Add(def.Name.LocalName);
            }
        }

        Assert.Empty(failures);
        Assert.Empty(unknown);

        // Grobe Untergrenze gegen stillen Funktionsverlust: wenn plötzlich
        // ein Drittel der Elemente wegfällt, ist etwas kaputt — auch wenn
        // keine Ausnahme fliegt (genau der Fall, den features.js im Original
        // aufgedeckt hat).
        Assert.True(drawn > defs * 0.8,
            $"nur {drawn} von {defs} Elementknoten gezeichnet");
    }
}
