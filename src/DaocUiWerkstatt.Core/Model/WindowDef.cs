using System.Xml.Linq;

namespace DaocUiWerkstatt.Core.Model;

/// <summary>
/// Ein Fenster (&lt;WindowTemplate&gt;). Entspricht einem Eintrag in
/// windows[] der HTML-Fassung.
/// </summary>
public sealed class WindowDef
{
    public required string Id { get; init; }        // eindeutige Kennung (<n>/<Name>)
    public required string Name { get; init; }      // Anzeigename
    public string? WindowId { get; init; }          // NICHT eindeutig, siehe §3.2
    public required string File { get; init; }       // Quelldatei im Paket
    public required XDocument Doc { get; init; }      // Baum, auf dem editiert wird
    public required XElement Node { get; init; }      // das <WindowTemplate>-Element
    public bool Dirty { get; set; }
}

/// <summary>Schrift-Metadaten. Entspricht fonts{} der HTML-Fassung.</summary>
public sealed class FontRef
{
    public required string File { get; init; }
    /// <summary>&lt;TTFFont&gt;&lt;Height&gt; — die Zeilenhöhe in Pixeln, NICHT die Schriftgröße.</summary>
    public double Height { get; init; }
    public bool Bold { get; init; }
    /// <summary>Aus den TTF-Metriken ermittelte Zeilenhöhe in em (siehe TtfMetrics).</summary>
    public double LineHeight { get; set; }
}
