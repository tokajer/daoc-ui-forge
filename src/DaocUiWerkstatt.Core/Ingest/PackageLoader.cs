using System.IO.Compression;
using System.Text;
using System.Xml.Linq;
using DaocUiWerkstatt.Core.Diagnostics;
using DaocUiWerkstatt.Core.Formats;
using DaocUiWerkstatt.Core.Model;

namespace DaocUiWerkstatt.Core.Ingest;

/// <summary>
/// Reads a DAoC user-interface package out of a folder or a ZIP file. Ported
/// from <c>ingest</c> of the HTML original, including every format rule from
/// docs/ARCHITEKTUR.md §3.1/§3.2.
///
/// The essential rules, which have to be preserved:
/// - Only XML files in the package's ROOT folder are evaluated. Subfolders
///   (NF, OF, Options) are variants and stay out of it. The root depth is the
///   smallest path depth among all XML files.
/// - Templates: generically everything ending in "Template" (except
///   WindowTemplate). A fixed list of types would miss some.
/// - With duplicate names the one loaded LAST wins (ByNameLc is overwritten).
/// - The window id is &lt;Name&gt;/&lt;n&gt;, NOT &lt;WindowId&gt;.
/// </summary>
public static class PackageLoader
{
    static PackageLoader()
    {
        // For the ISO-8859-1 fallback when decoding broken umlauts.
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
    }

    /// <summary>Loads from an unpacked folder (recursively).</summary>
    public static Package LoadFromDirectory(string dir)
    {
        var files = new Dictionary<string, byte[]>(StringComparer.Ordinal);
        var original = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var path in Directory.EnumerateFiles(dir, "*", SearchOption.AllDirectories))
        {
            string rel = Path.GetRelativePath(dir, path).Replace('\\', '/');
            files[FileResolver.NormPath(rel)] = File.ReadAllBytes(path);
            original[FileResolver.NormPath(rel)] = rel;
        }
        return Load(files, original);
    }

    /// <summary>Loads from a ZIP file.</summary>
    public static Package LoadFromZip(string zipPath)
    {
        using var fs = File.OpenRead(zipPath);
        return LoadFromZip(fs);
    }

    /// <summary>Loads from a ZIP stream (an upload, say).</summary>
    public static Package LoadFromZip(Stream zipStream)
    {
        var files = new Dictionary<string, byte[]>(StringComparer.Ordinal);
        var original = new Dictionary<string, string>(StringComparer.Ordinal);
        using var zip = new ZipArchive(zipStream, ZipArchiveMode.Read);
        foreach (var entry in zip.Entries)
        {
            if (entry.FullName.EndsWith("/")) continue; // folder
            using var es = entry.Open();
            using var ms = new MemoryStream();
            es.CopyTo(ms);
            string rel = entry.FullName.Replace('\\', '/');
            files[FileResolver.NormPath(rel)] = ms.ToArray();
            original[FileResolver.NormPath(rel)] = rel;
        }
        return Load(files, original);
    }

    /// <summary>The core: builds the package model out of raw files.</summary>
    /// <param name="rawFiles">Normalised path (see FileResolver.NormPath) → bytes.</param>
    /// <param name="originalPaths">
    /// The same keys → the spelling the file arrived under. Optional; without
    /// it an export writes the lower-case keys (see Package.OriginalPaths).
    /// </param>
    public static Package Load(
        Dictionary<string, byte[]> rawFiles,
        IReadOnlyDictionary<string, string>? originalPaths = null)
    {
        var pkg = new Package();
        foreach (var kv in rawFiles) pkg.Files[kv.Key] = kv.Value;
        if (originalPaths is not null)
            foreach (var kv in originalPaths) pkg.OriginalPaths[kv.Key] = kv.Value;

        var xmlFiles = pkg.Files.Keys
            .Where(k => k.EndsWith(".xml", StringComparison.OrdinalIgnoreCase))
            .ToList();

        if (xmlFiles.Count == 0) return pkg;

        // Root depth = smallest path depth. Only those files are active.
        int rootDepth = xmlFiles.Min(k => k.Split('/').Length);
        var activeXml = xmlFiles.Where(k => k.Split('/').Length == rootDepth).ToList();

        foreach (var key in activeXml)
        {
            string text = DecodeXmlText(pkg.Files[key]);
            XDocument doc;
            try
            {
                doc = XDocument.Parse(text, LoadOptions.PreserveWhitespace);
            }
            catch (System.Xml.XmlException ex)
            {
                // The original skips the file without a word, which is how a
                // package with one broken file comes up short by a window and
                // nothing says why. Skipped it stays — one damaged file must not
                // stop the other 104 — but it is said (Log, DAoCEd's ShowLogAction).
                Log.Default.Error("Package", $"{key} will not parse and was skipped: {ex.Message}");
                continue;
            }
            if (doc.Root == null) continue;

            // Kept so that saving reaches the tree even when the file holds no
            // window at all (templates only), or when its last one is deleted.
            pkg.Docs[key] = doc;

            IngestTextures(pkg, doc);
            IngestFonts(pkg, doc);
            IngestTemplates(pkg, doc);
            IngestWindows(pkg, doc, key);
        }

        pkg.Windows.Sort((a, b) => string.CompareOrdinal(a.Id, b.Id));

        // Work out the TTF line heights (see TtfMetrics).
        ResolveFontMetrics(pkg);

        return pkg;
    }

    private static void IngestTextures(Package pkg, XDocument doc)
    {
        foreach (var tex in doc.Descendants().Where(e =>
                     string.Equals(e.Name.LocalName, "Texture", StringComparison.OrdinalIgnoreCase)))
        {
            string name = Xml.NameOf(tex);
            string file = Xml.Tx(tex, "File");
            if (name.Length > 0 && file.Length > 0)
                pkg.Textures[name] = file; // case-insensitive through the comparer
        }
    }

    private static void IngestFonts(Package pkg, XDocument doc)
    {
        foreach (var f in doc.Descendants().Where(e =>
                     string.Equals(e.Name.LocalName, "TTFFont", StringComparison.OrdinalIgnoreCase)))
        {
            string nm = Xml.NameOf(f);
            if (nm.Length == 0) continue;
            string file = Xml.Tx(f, "File");
            double height = ParseNum(Xml.Tx(f, "Height"), 11);
            bool bold = nm.Contains("bold", StringComparison.OrdinalIgnoreCase)
                        || file.Contains("bold", StringComparison.OrdinalIgnoreCase);
            pkg.Fonts[nm] = new FontRef { File = file, Height = height, Bold = bold };
        }
    }

    private static void IngestTemplates(Package pkg, XDocument doc)
    {
        foreach (var t in doc.Descendants())
        {
            string tag = t.Name.LocalName;
            if (!tag.EndsWith("Template", StringComparison.Ordinal)) continue;
            if (tag == "WindowTemplate") continue;
            string nm = Xml.NameOf(t);
            if (nm.Length == 0) continue;

            if (!pkg.Templates.TryGetValue(tag, out var byType))
            {
                byType = new Dictionary<string, XElement>(StringComparer.Ordinal);
                pkg.Templates[tag] = byType;
            }
            byType[nm] = t;
            pkg.ByNameLc[nm] = t; // last one wins
        }
    }

    private static void IngestWindows(Package pkg, XDocument doc, string file)
    {
        foreach (var w in doc.Descendants().Where(e => e.Name.LocalName == "WindowTemplate"))
        {
            string nm = Xml.NameOf(w);
            string wid = Xml.Tx(w, "WindowId");
            string id = nm.Length > 0 ? nm : wid;
            if (id.Length == 0) continue;

            pkg.Windows.Add(new WindowDef
            {
                Id = id,
                Name = nm.Length > 0 ? nm : wid,
                WindowId = wid.Length > 0 ? wid : null,
                File = file,
                Doc = doc,
                Node = w,
            });
        }
    }

    /// <summary>
    /// Read every declared font's line height out of its TTF (see
    /// <see cref="TtfMetrics"/>).
    ///
    /// <para>Public and repeatable, because mounting a game folder can put a
    /// font within reach that was not there at load time — and a font whose
    /// metrics are unknown draws about a quarter too large (SKILL §4).</para>
    /// </summary>
    public static void ResolveFontMetrics(Package pkg)
    {
        foreach (var font in pkg.Fonts.Values)
        {
            if (string.IsNullOrEmpty(font.File)) continue;

            byte[]? bytes = FileResolver.Find(pkg.Files, font.File) is string key
                ? pkg.Files[key]
                : GameFolder.Find(pkg, font.File) is string gameKey
                    ? GameFolder.Read(pkg, gameKey)
                    : null;

            if (bytes is null) continue;
            double lh = TtfMetrics.LineHeightEm(bytes);
            if (lh > 0) font.LineHeight = lh;
        }
    }

    /// <summary>
    /// Finds a template through the preferred types, then case-insensitively.
    /// Ported from <c>findTpl</c>.
    /// </summary>
    public static XElement? FindTemplate(Package pkg, string? name, params string[] preferredTags)
    {
        if (string.IsNullOrEmpty(name) || name == "none") return null;
        foreach (var tag in preferredTags)
            if (pkg.Templates.TryGetValue(tag, out var g) && g.TryGetValue(name, out var el))
                return el;
        return pkg.ByNameLc.TryGetValue(name, out var any) ? any : null;
    }

    /// <summary>
    /// How the bytes of an XML file are really encoded: UTF-8 when they decode
    /// as UTF-8 without a fault, ISO-8859-1 otherwise.
    ///
    /// <para>The declaration is deliberately not consulted, because in real
    /// packages it lies: 97 of the 105 files of the reference package hold UTF-8
    /// bytes under <c>encoding="ISO-8859-1"</c>. That is what the original
    /// leaves behind \u2014 a browser <c>Blob</c> writes UTF-8 whatever the header
    /// says. <see cref="Editing.PackageWriter"/> asks the same question when it
    /// writes, so a file that was not touched keeps its bytes.</para>
    /// </summary>
    public static Encoding XmlEncodingOf(byte[] bytes)
    {
        try
        {
            new UTF8Encoding(false, throwOnInvalidBytes: true).GetString(bytes);
            return new UTF8Encoding(false);
        }
        catch (DecoderFallbackException)
        {
            try { return Encoding.GetEncoding("iso-8859-1"); }
            catch { return new UTF8Encoding(false); }
        }
    }

    private static string DecodeXmlText(byte[] bytes) => XmlEncodingOf(bytes).GetString(bytes);

    private static double ParseNum(string s, double def)
    {
        if (string.IsNullOrWhiteSpace(s)) return def;
        return double.TryParse(s, System.Globalization.NumberStyles.Any,
            System.Globalization.CultureInfo.InvariantCulture, out var v) ? v : def;
    }
}
