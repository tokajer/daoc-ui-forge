using System.Xml.Linq;

namespace DaocUiWerkstatt.Core.Model;

/// <summary>
/// A loaded DAoC user-interface package. Equivalent to the global state of the
/// HTML version (windows[], templates{}, textures{}, fonts{}); see
/// docs/ARCHITEKTUR.md §2.
///
/// A principle taken from the original: every change goes straight onto the
/// XML tree (<see cref="WindowDef.Doc"/>). Saving only serialises the tree —
/// nothing is tracked alongside it.
/// </summary>
public sealed class Package
{
    /// <summary>One entry per &lt;WindowTemplate&gt;.</summary>
    public List<WindowDef> Windows { get; } = new();

    /// <summary>
    /// Templates by type and name: Templates["ButtonTemplate"]["my_button"].
    /// </summary>
    public Dictionary<string, Dictionary<string, XElement>> Templates { get; } =
        new(StringComparer.Ordinal);

    /// <summary>
    /// Type-independent fast access to templates, case-insensitive. With
    /// duplicate names the one loaded last wins (per the documentation).
    /// </summary>
    public Dictionary<string, XElement> ByNameLc { get; } =
        new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Texture name → relative path from &lt;Texture&gt;&lt;File&gt;.</summary>
    public Dictionary<string, string> Textures { get; } =
        new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Font name → metadata.</summary>
    public Dictionary<string, FontRef> Fonts { get; } =
        new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Every file of the package: normalised lower-case path → raw bytes.
    /// Textures and fonts are resolved through this.
    /// </summary>
    public Dictionary<string, byte[]> Files { get; } =
        new(StringComparer.Ordinal);

    /// <summary>Templates that were referenced but not found (inspection report).</summary>
    public HashSet<string> MissingTemplates { get; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Textures that were referenced but not found (inspection report).</summary>
    public HashSet<string> MissingTextures { get; } = new(StringComparer.OrdinalIgnoreCase);
}
