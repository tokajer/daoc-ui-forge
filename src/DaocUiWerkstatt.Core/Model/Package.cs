using System.Xml.Linq;

namespace DaocUiWerkstatt.Core.Model;

/// <summary>
/// Ein geladenes DAoC-Oberflächenpaket. Entspricht dem globalen
/// Zustand der HTML-Fassung (windows[], templates{}, textures{},
/// fonts{}); siehe docs/ARCHITEKTUR.md §2.
///
/// Grundsatz aus dem Original: Alle Änderungen gehen direkt auf den
/// XML-Baum (<see cref="WindowDef.Doc"/>). Speichern serialisiert nur
/// den Baum — es wird nichts nachgeführt.
/// </summary>
public sealed class Package
{
    /// <summary>Ein Eintrag je &lt;WindowTemplate&gt;.</summary>
    public List<WindowDef> Windows { get; } = new();

    /// <summary>
    /// Vorlagen nach Typ und Name: Templates["ButtonTemplate"]["mein_knopf"].
    /// </summary>
    public Dictionary<string, Dictionary<string, XElement>> Templates { get; } =
        new(StringComparer.Ordinal);

    /// <summary>
    /// Typunabhängiger Schnellzugriff auf Vorlagen, case-insensitiv.
    /// Bei doppelten Namen gewinnt die zuletzt geladene (laut Doku).
    /// </summary>
    public Dictionary<string, XElement> ByNameLc { get; } =
        new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Texturname → relativer Pfad aus &lt;Texture&gt;&lt;File&gt;.</summary>
    public Dictionary<string, string> Textures { get; } =
        new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Schriftname → Metadaten.</summary>
    public Dictionary<string, FontRef> Fonts { get; } =
        new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Alle Dateien des Pakets: normalisierter Kleinbuchstaben-Pfad →
    /// Rohbytes. Texturen und Schriften werden hierüber aufgelöst.
    /// </summary>
    public Dictionary<string, byte[]> Files { get; } =
        new(StringComparer.Ordinal);

    /// <summary>Vorlagen, die referenziert, aber nicht gefunden wurden (Prüfbericht).</summary>
    public HashSet<string> MissingTemplates { get; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Texturen, die referenziert, aber nicht gefunden wurden (Prüfbericht).</summary>
    public HashSet<string> MissingTextures { get; } = new(StringComparer.OrdinalIgnoreCase);
}
