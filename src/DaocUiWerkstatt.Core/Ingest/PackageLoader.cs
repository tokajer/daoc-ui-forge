using System.IO.Compression;
using System.Text;
using System.Xml.Linq;
using DaocUiWerkstatt.Core.Formats;
using DaocUiWerkstatt.Core.Model;

namespace DaocUiWerkstatt.Core.Ingest;

/// <summary>
/// Liest ein DAoC-Oberflächenpaket aus einem Ordner oder einer
/// ZIP-Datei ein. Portiert aus <c>ingest</c> der HTML-Fassung, samt
/// aller Format-Regeln aus docs/ARCHITEKTUR.md §3.1/§3.2.
///
/// Wesentliche Regeln, die erhalten bleiben müssen:
/// - Nur XML-Dateien im WURZELordner des Pakets werden ausgewertet.
///   Unterordner (NF, OF, Options) sind Varianten und bleiben außen vor.
///   Die Wurzeltiefe = geringste Pfadtiefe aller XML-Dateien.
/// - Vorlagen: generisch alles, was auf "Template" endet (außer
///   WindowTemplate). Eine feste Typliste würde welche übersehen.
/// - Bei doppelten Namen gewinnt die ZULETZT geladene (ByNameLc wird
///   überschrieben).
/// - Fenster-Kennung ist &lt;Name&gt;/&lt;n&gt;, NICHT &lt;WindowId&gt;.
/// </summary>
public static class PackageLoader
{
    static PackageLoader()
    {
        // Für die ISO-8859-1-Rückfallebene beim Dekodieren kaputter Umlaute.
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
    }

    /// <summary>Lädt aus einem entpackten Ordner (rekursiv).</summary>
    public static Package LoadFromDirectory(string dir)
    {
        var files = new Dictionary<string, byte[]>(StringComparer.Ordinal);
        foreach (var path in Directory.EnumerateFiles(dir, "*", SearchOption.AllDirectories))
        {
            string rel = Path.GetRelativePath(dir, path);
            files[FileResolver.NormPath(rel)] = File.ReadAllBytes(path);
        }
        return Load(files);
    }

    /// <summary>Lädt aus einer ZIP-Datei.</summary>
    public static Package LoadFromZip(string zipPath)
    {
        using var fs = File.OpenRead(zipPath);
        return LoadFromZip(fs);
    }

    /// <summary>Lädt aus einem ZIP-Stream (z. B. Upload).</summary>
    public static Package LoadFromZip(Stream zipStream)
    {
        var files = new Dictionary<string, byte[]>(StringComparer.Ordinal);
        using var zip = new ZipArchive(zipStream, ZipArchiveMode.Read);
        foreach (var entry in zip.Entries)
        {
            if (entry.FullName.EndsWith("/")) continue; // Ordner
            using var es = entry.Open();
            using var ms = new MemoryStream();
            es.CopyTo(ms);
            files[FileResolver.NormPath(entry.FullName)] = ms.ToArray();
        }
        return Load(files);
    }

    /// <summary>Kern: baut aus rohen Dateien das Paketmodell.</summary>
    public static Package Load(Dictionary<string, byte[]> rawFiles)
    {
        var pkg = new Package();
        foreach (var kv in rawFiles) pkg.Files[kv.Key] = kv.Value;

        var xmlFiles = pkg.Files.Keys
            .Where(k => k.EndsWith(".xml", StringComparison.OrdinalIgnoreCase))
            .ToList();

        if (xmlFiles.Count == 0) return pkg;

        // Wurzeltiefe = geringste Pfadtiefe. Nur diese Dateien sind aktiv.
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
            catch
            {
                continue; // Parserfehler → Datei überspringen (wie im Original)
            }
            if (doc.Root == null) continue;

            IngestTextures(pkg, doc);
            IngestFonts(pkg, doc);
            IngestTemplates(pkg, doc);
            IngestWindows(pkg, doc, key);
        }

        pkg.Windows.Sort((a, b) => string.CompareOrdinal(a.Id, b.Id));

        // TTF-Zeilenhöhen ermitteln (siehe TtfMetrics).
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
                pkg.Textures[name] = file; // case-insensitiv über Comparer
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
            pkg.ByNameLc[nm] = t; // letzte gewinnt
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

    private static void ResolveFontMetrics(Package pkg)
    {
        foreach (var font in pkg.Fonts.Values)
        {
            if (string.IsNullOrEmpty(font.File)) continue;
            string? key = FileResolver.Find(pkg.Files, font.File);
            if (key == null) continue;
            double lh = TtfMetrics.LineHeightEm(pkg.Files[key]);
            if (lh > 0) font.LineHeight = lh;
        }
    }

    /// <summary>
    /// Findet eine Vorlage über bevorzugte Typen, dann case-insensitiv.
    /// Portiert aus <c>findTpl</c>.
    /// </summary>
    public static XElement? FindTemplate(Package pkg, string? name, params string[] preferredTags)
    {
        if (string.IsNullOrEmpty(name) || name == "none") return null;
        foreach (var tag in preferredTags)
            if (pkg.Templates.TryGetValue(tag, out var g) && g.TryGetValue(name, out var el))
                return el;
        return pkg.ByNameLc.TryGetValue(name, out var any) ? any : null;
    }

    private static string DecodeXmlText(byte[] bytes)
    {
        // UTF-8 zuerst; bei Ersatzzeichen (kaputte Umlaute) auf Latin-1.
        string text = Encoding.UTF8.GetString(bytes);
        if (text.Contains('\uFFFD'))
        {
            try { text = Encoding.GetEncoding("iso-8859-1").GetString(bytes); }
            catch { /* Rückfall behalten */ }
        }
        return text;
    }

    private static double ParseNum(string s, double def)
    {
        if (string.IsNullOrWhiteSpace(s)) return def;
        return double.TryParse(s, System.Globalization.NumberStyles.Any,
            System.Globalization.CultureInfo.InvariantCulture, out var v) ? v : def;
    }
}
