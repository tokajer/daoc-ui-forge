namespace DaocUiWerkstatt.Core.Ingest;

/// <summary>
/// Löst Textur- und Schriftpfade gegen die Dateien des Pakets auf.
/// Portiert aus <c>normPath</c> und <c>findFile</c> der HTML-Fassung.
///
/// DAoC referenziert Assets auf verschiedene Weisen (mit/ohne
/// führendes "custom/", mit Teilpfaden). Die Auflösung probiert
/// mehrere Strategien in fester Reihenfolge durch.
/// </summary>
public static class FileResolver
{
    /// <summary>Backslashes zu Slashes, klein, führendes "./" bzw. "/" entfernen.</summary>
    public static string NormPath(string p)
    {
        string n = p.Replace('\\', '/').ToLowerInvariant();
        if (n.StartsWith("./")) n = n.Substring(2);
        else if (n.StartsWith("/")) n = n.Substring(1);
        return n;
    }

    /// <returns>Normalisierter Schlüssel in <paramref name="files"/> oder null.</returns>
    public static string? Find(IReadOnlyDictionary<string, byte[]> files, string path)
    {
        string n = NormPath(path);
        if (files.ContainsKey(n)) return n;

        // 1) voller Pfad als Endung
        foreach (var k in files.Keys)
            if (k.EndsWith("/" + n, StringComparison.Ordinal)) return k;

        // 2) Pfad ohne führendes "custom/" (so referenziert DAoC seine Assets)
        string stripped = n.StartsWith("custom/") ? n.Substring("custom/".Length) : n;
        if (files.ContainsKey(stripped)) return stripped;
        foreach (var k in files.Keys)
            if (k.EndsWith("/" + stripped, StringComparison.Ordinal)) return k;

        // 3) letzte zwei Pfadsegmente (z. B. ghost/ghost_uielements.tga)
        var seg = stripped.Split('/');
        if (seg.Length >= 2)
        {
            string tail = string.Join("/", seg[^2], seg[^1]);
            foreach (var k in files.Keys)
                if (k.EndsWith("/" + tail, StringComparison.Ordinal)) return k;
        }

        // 4) Notnagel: reiner Dateiname
        string base_ = seg[^1];
        foreach (var k in files.Keys)
        {
            int slash = k.LastIndexOf('/');
            string fn = slash >= 0 ? k.Substring(slash + 1) : k;
            if (fn == base_) return k;
        }

        return null;
    }
}
