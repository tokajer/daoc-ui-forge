using System.Xml.Linq;

namespace DaocUiWerkstatt.Core.Model;

/// <summary>
/// Kleine XML-Zugriffshelfer, portiert aus den Funktionen
/// <c>tx</c>, <c>sub</c>, <c>nameOf</c> der HTML-Fassung.
/// Kapseln bewusst die Format-Eigenheiten des DAoC-XML.
/// </summary>
public static class Xml
{
    /// <summary>
    /// Textinhalt eines direkten Kindelements, case-insensitiv im
    /// Elementnamen. Leerstring, wenn nicht vorhanden.
    /// </summary>
    public static string Tx(XElement node, string tag)
    {
        foreach (var e in node.Elements())
            if (string.Equals(e.Name.LocalName, tag, StringComparison.OrdinalIgnoreCase))
                return (e.Value ?? "").Trim();
        return "";
    }

    /// <summary>Erstes direktes Kindelement mit passendem Namen (case-insensitiv).</summary>
    public static XElement? Sub(XElement node, string tag)
    {
        foreach (var e in node.Elements())
            if (string.Equals(e.Name.LocalName, tag, StringComparison.OrdinalIgnoreCase))
                return e;
        return null;
    }

    /// <summary>
    /// Kennung eines Fensters oder einer Vorlage. Liest &lt;Name&gt;
    /// ODER die Kurzform &lt;n&gt; — manche Pakete nutzen Letztere
    /// (siehe §3.2). &lt;WindowId&gt; ist NICHT die Kennung: sie ist
    /// nicht eindeutig.
    /// </summary>
    public static string NameOf(XElement node, string def = "")
    {
        string n = Tx(node, "Name");
        if (n.Length > 0) return n;
        n = Tx(node, "n");
        if (n.Length > 0) return n;
        return def;
    }
}
