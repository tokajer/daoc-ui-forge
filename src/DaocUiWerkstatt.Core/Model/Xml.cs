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
    ///
    /// <paramref name="node"/> darf null sein — wie <c>tx</c> im Original,
    /// wo laufend auf Vorlagen zugegriffen wird, die es nicht geben muss.
    /// </summary>
    public static string Tx(XElement? node, string tag)
    {
        if (node is null) return "";
        foreach (var e in node.Elements())
            if (string.Equals(e.Name.LocalName, tag, StringComparison.OrdinalIgnoreCase))
                return (e.Value ?? "").Trim();
        return "";
    }

    /// <summary>
    /// Wie <see cref="Tx"/>, aber für ANZEIGETEXTE
    /// (&lt;Data&gt;, &lt;Label&gt;, &lt;Text&gt;).
    ///
    /// <para><b>Warum eigens.</b> DAoC-Pakete richten Text über führende
    /// Leerzeichen aus. In <c>custom3_window.xml</c> steht buchstäblich
    /// <c>&lt;Data&gt;         %&lt;/Data&gt;</c> — die neun Leerzeichen
    /// schieben das Prozentzeichen an das rechte Ende seines 50 px breiten
    /// Kastens, hinter den Zahlenwert davor. Wird getrimmt, rutscht das
    /// Zeichen nach links und es steht „% 87" statt „87 %".</para>
    ///
    /// <para><b>Abweichung vom Original.</b> Dort trimmt <c>tx</c>
    /// ausnahmslos (Zeile 488), die HTML-Fassung zeigt also denselben
    /// Fehler. Da Ziel §1 „pixelgenau wie im Spiel" lautet und das Spiel
    /// die Leerzeichen beachtet, wird hier bewusst abgewichen.</para>
    ///
    /// <para><b>Warum nicht einfach nie trimmen.</b> Steht der Wert in der
    /// XML eingerückt auf eigener Zeile, gehören Zeilenumbruch und
    /// Einrückung zur Formatierung der Datei, nicht zum Text. Deshalb:
    /// mehrzeilige Werte werden getrimmt, einzeilige bleiben unangetastet.</para>
    /// </summary>
    public static string TxDisplay(XElement? node, string tag)
    {
        if (node is null) return "";
        foreach (var e in node.Elements())
        {
            if (!string.Equals(e.Name.LocalName, tag, StringComparison.OrdinalIgnoreCase))
                continue;
            string v = e.Value ?? "";
            return v.Contains('\n') || v.Contains('\r') ? v.Trim() : v;
        }
        return "";
    }

    /// <summary>Erstes direktes Kindelement mit passendem Namen (case-insensitiv).</summary>
    public static XElement? Sub(XElement? node, string tag)
    {
        if (node is null) return null;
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
    public static string NameOf(XElement? node, string def = "")
    {
        string n = Tx(node, "Name");
        if (n.Length > 0) return n;
        n = Tx(node, "n");
        if (n.Length > 0) return n;
        return def;
    }
}
