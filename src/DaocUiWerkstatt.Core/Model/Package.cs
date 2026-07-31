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

    /// <summary>
    /// The path a file arrived under, in its original spelling: normalised key
    /// → relative path as it was on disk or in the ZIP.
    ///
    /// <para><see cref="Files"/> is keyed lower-case so that references resolve
    /// case-insensitively (<see cref="Ingest.FileResolver.NormPath"/>). Writing
    /// a package back out from those keys alone would rename every file —
    /// <c>Assets/</c> to <c>assets/</c>, <c>CBT_500.bmp</c> to
    /// <c>cbt_500.bmp</c> — which is a change nobody asked for and one that
    /// bites on a case-sensitive file system. Export goes through
    /// <see cref="PathOf"/> instead.</para>
    /// </summary>
    public Dictionary<string, string> OriginalPaths { get; } =
        new(StringComparer.Ordinal);

    /// <summary>
    /// The parsed document of every active XML file: normalised key →
    /// <see cref="XDocument"/>.
    ///
    /// <para>Kept for saving. A document is not reachable through
    /// <see cref="Windows"/> alone: a file may hold nothing but templates, and
    /// the last window of a file can be deleted — in both cases the tree still
    /// has to be written out.</para>
    /// </summary>
    public Dictionary<string, XDocument> Docs { get; } =
        new(StringComparer.Ordinal);

    /// <summary>
    /// Files that have to be written out although no window of theirs is
    /// marked dirty — a window was deleted, or a template was changed.
    /// <see cref="Editing.PackageWriter.ChangedFiles"/> takes both sources.
    /// </summary>
    public HashSet<string> DirtyFiles { get; } = new(StringComparer.Ordinal);

    /// <summary>The original spelling of a file path, or the key itself when unknown.</summary>
    public string PathOf(string key) =>
        OriginalPaths.TryGetValue(key, out var p) ? p : key;

    /// <summary>Templates that were referenced but not found (inspection report).</summary>
    public HashSet<string> MissingTemplates { get; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Textures that were referenced but not found (inspection report).</summary>
    public HashSet<string> MissingTextures { get; } = new(StringComparer.OrdinalIgnoreCase);
}
