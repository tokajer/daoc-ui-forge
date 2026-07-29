using System.Xml.Linq;
using DaocUiWerkstatt.Core.Ingest;
using DaocUiWerkstatt.Core.Model;
using DaocUiWerkstatt.Core.Reference;

namespace DaocUiWerkstatt.Core.Render;

/// <summary>
/// Bündelt alles, was die Zeichenschicht braucht: Paket, Texturcache,
/// Schriften, Referenzdaten und die Vorschau-Schalter.
///
/// Im Original waren das globale Variablen. Als Objekt lässt sich der
/// Zustand testen und mehrfach nebeneinander halten (z. B. Vorschau und
/// Bildexport gleichzeitig).
///
/// Die Instanz überdauert mehrere Zeichenvorgänge — der Texturcache soll
/// nicht bei jedem Neuzeichnen verworfen werden.
/// </summary>
public sealed class RenderContext : IDisposable
{
    public Package Package { get; }
    public TextureCache Textures { get; }
    public FontProvider Fonts { get; }
    public ReferenceData Reference { get; }
    public RenderOptions Options { get; }

    /// <summary>
    /// Tatsächliche Inhaltsausdehnung des Fensters. Elemente mit
    /// &lt;GrowWidth&gt;/&lt;GrowHeight&gt; wachsen bis hierher.
    /// Wird von <see cref="WindowRenderer"/> je Durchgang gesetzt.
    /// </summary>
    internal double GrowW { get; set; }

    internal double GrowH { get; set; }

    /// <summary>
    /// Reiter des laufenden Fensters; leer, wenn es keine gibt. Wird beim
    /// Zeichnen eines &lt;TabsDef&gt; gefüllt. Öffentlich, weil die App
    /// daraus die Reiterleiste über der Vorschau baut (im Original
    /// <c>drawTabBar</c>).
    /// </summary>
    public List<TabInfo> Tabs { get; } = new();

    /// <summary>
    /// Kennung des gerade sichtbaren Reiters. Gesetzt wird sie beim
    /// Zeichnen — entweder aus <see cref="RenderOptions.ActiveTab"/> oder,
    /// wenn dort nichts steht, auf den ersten vorhandenen Reiter.
    /// </summary>
    public string? ActiveTab { get; internal set; }

    public RenderContext(Package package, RenderOptions? options = null, ReferenceData? reference = null)
    {
        Package = package;
        Options = options ?? new RenderOptions();
        Reference = reference ?? ReferenceData.Default;
        Textures = new TextureCache(package);
        Fonts = new FontProvider(package);
    }

    /// <summary>Vorlage nachschlagen (siehe <see cref="PackageLoader.FindTemplate"/>).</summary>
    public XElement? FindTemplate(string? name, params string[] preferredTags)
    {
        var tpl = PackageLoader.FindTemplate(Package, name, preferredTags);
        if (tpl is null && !string.IsNullOrEmpty(name) && name != "none")
            Package.MissingTemplates.Add(name);
        return tpl;
    }

    public void Dispose()
    {
        Textures.Dispose();
        Fonts.Dispose();
    }
}
