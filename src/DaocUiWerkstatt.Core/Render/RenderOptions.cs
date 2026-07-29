using System.Xml.Linq;
using SkiaSharp;

namespace DaocUiWerkstatt.Core.Render;

/// <summary>
/// Stellschrauben der Vorschau. Entspricht den globalen Schaltern der
/// HTML-Fassung (<c>showDummy</c>, <c>activeTab</c>, <c>simState</c>,
/// Kontrollkästchen „fehlende Vorlagen" und „Zonen").
/// </summary>
public sealed class RenderOptions
{
    /// <summary>Beispieldaten in leere Felder einsetzen (<c>showDummy</c>).</summary>
    public bool ShowSampleData { get; set; } = true;

    /// <summary>Kennung des sichtbaren Reiters; null = erster vorhandener.</summary>
    public string? ActiveTab { get; set; }

    /// <summary>
    /// Simulierter Statuseffekt: 0 = keiner, 1 = Mez, 2 = Diz,
    /// 3 = Gift, 4 = Nearsight (SKILL §4 „Zustände").
    /// </summary>
    public int SimulatedState { get; set; }

    /// <summary>Elemente ohne auffindbare Vorlage sichtbar markieren.</summary>
    public bool MarkMissing { get; set; } = true;

    /// <summary>Ziehzone des Titelbereichs andeuten (kein Spielelement!).</summary>
    public bool ShowZones { get; set; }
}

/// <summary>Ein Reiter eines Fensters (&lt;TabsDef&gt;&lt;Tab&gt;).</summary>
/// <param name="Id">Kennung aus &lt;Id&gt;.</param>
/// <param name="Name">Anzeigename.</param>
public readonly record struct TabInfo(string Id, string Name);

/// <summary>
/// Ein gezeichnetes Element samt seiner Lage im Ergebnisbild. Ersetzt
/// die DOM-Knoten des Originals: darüber laufen Auswahl per Mausklick,
/// Elementbaum und Prüfbericht.
/// </summary>
public sealed class RenderedElement
{
    /// <summary>Der XML-Knoten — Grundlage für den Eigenschaften-Editor.</summary>
    public required XElement Def { get; init; }

    /// <summary>Elementtyp, z. B. "ButtonDef".</summary>
    public required string Tag { get; init; }

    /// <summary>Lage in Bildpunkten des Ergebnisbildes.</summary>
    public SKRect Bounds { get; internal set; }

    /// <summary>Gezeichnet? Versteckte Wirkungssymbole liefern false.</summary>
    public bool Visible { get; init; } = true;

    /// <summary>Name der Vorlage, die nicht gefunden wurde (sonst null).</summary>
    public string? MissingTemplate { get; init; }

    /// <summary>
    /// Texturen, die zwar deklariert, aber nicht im Paket sind — der
    /// übliche Fall ist ein Verweis in den Spielordner (atlantis/…).
    /// </summary>
    public IReadOnlyList<string> MissingTextures { get; init; } = Array.Empty<string>();
}
