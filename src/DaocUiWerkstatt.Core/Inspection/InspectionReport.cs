using System.Text;
using System.Xml.Linq;
using DaocUiWerkstatt.Core.Ingest;
using DaocUiWerkstatt.Core.Model;
using DaocUiWerkstatt.Core.Reference;
using DaocUiWerkstatt.Core.Render;

namespace DaocUiWerkstatt.Core.Inspection;

/// <summary>
/// What is wrong with a package. Ported from <c>#bReport</c> of the HTML
/// original (line 3078), which looks for elements pointing at templates the
/// package does not define — those stay invisible in the game as well.
///
/// <para><b>The report renders the package first.</b> The original reads
/// <c>missingTex</c>, a set that <c>slice</c> fills while drawing — so its
/// report only ever knows about the windows somebody happened to look at, and
/// says "no missing textures" for a package whose every texture is missing as
/// long as nothing was opened. <see cref="Build"/> draws all of them first.
/// That costs a few seconds on a real package and is the reason this returns a
/// value instead of writing into the interface.</para>
///
/// <para>Three sections have no counterpart in the original: the elements that
/// <i>threw</i> while drawing (it has <c>catch(e){el=null}</c> and loses them),
/// the windows that hit the surface bound, and the files whose declared
/// encoding contradicts their bytes.</para>
/// </summary>
public sealed class InspectionReport
{
    /// <summary>A template that is referenced but not defined, and by whom.</summary>
    public readonly record struct MissingTemplate(
        string Name, IReadOnlyList<string> Users);

    /// <summary>A texture declared with &lt;Texture&gt; whose file is not in the package.</summary>
    public readonly record struct ExternalTexture(string Name, string Path);

    /// <summary>An element that threw while being drawn.</summary>
    public readonly record struct Failure(string Window, string Tag, string Name, string Message);

    /// <summary>A file whose declaration names an encoding it is not written in.</summary>
    public readonly record struct EncodingMismatch(string File, string Declared, string Actual);

    public required int WindowCount { get; init; }
    public required int ElementCount { get; init; }

    /// <summary>Referenced but not defined — these elements stay invisible in the game.</summary>
    public required IReadOnlyList<MissingTemplate> MissingTemplates { get; init; }

    /// <summary>
    /// Texture names used but never declared with &lt;Texture&gt;&lt;Name&gt;.
    /// These elements stay empty in the game too.
    /// </summary>
    public required IReadOnlyList<string> UndeclaredTextures { get; init; }

    /// <summary>
    /// Correctly declared, but the file lives in the game folder rather than in
    /// the package. The game shows them; only the preview cannot load them.
    /// </summary>
    public required IReadOnlyList<ExternalTexture> ExternalTextures { get; init; }

    /// <summary>Elements that threw. The original swallows these.</summary>
    public required IReadOnlyList<Failure> Failures { get; init; }

    /// <summary>Windows whose image hit <see cref="WindowRenderer"/>'s surface bound.</summary>
    public required IReadOnlyList<string> ClippedWindows { get; init; }

    /// <summary>Files that declare one encoding and are written in another.</summary>
    public required IReadOnlyList<EncodingMismatch> EncodingMismatches { get; init; }

    /// <summary>
    /// XML files no &lt;Include&gt; names, with the windows in them. The client
    /// reads its files through the chain that starts at <c>uimain.xml</c>, so
    /// these are in the editor and never in the game — and they are the reason
    /// this editor lists windows DAoCEd does not (<see cref="IncludeChain"/>).
    /// </summary>
    public required IReadOnlyList<UnreachableFile> UnreachableFiles { get; init; }

    /// <summary>A file the include chain does not reach, and what is in it.</summary>
    public readonly record struct UnreachableFile(string Path, IReadOnlyList<string> Windows);

    /// <summary>Nothing to report.</summary>
    public bool IsClean =>
        MissingTemplates.Count == 0 && UndeclaredTextures.Count == 0
        && ExternalTextures.Count == 0 && Failures.Count == 0
        && ClippedWindows.Count == 0 && EncodingMismatches.Count == 0
        && UnreachableFiles.Count == 0;

    /// <summary>The one-line summary the original puts in its toast.</summary>
    public string Summary =>
        IsClean
            ? "No faults found."
            : string.Join(" · ", new[]
            {
                MissingTemplates.Count > 0 ? $"{MissingTemplates.Count} missing templates" : null,
                UndeclaredTextures.Count > 0 ? $"{UndeclaredTextures.Count} undeclared textures" : null,
                ExternalTextures.Count > 0 ? $"{ExternalTextures.Count} from the game folder" : null,
                Failures.Count > 0 ? $"{Failures.Count} failed elements" : null,
                ClippedWindows.Count > 0 ? $"{ClippedWindows.Count} clipped windows" : null,
                EncodingMismatches.Count > 0 ? $"{EncodingMismatches.Count} encoding mismatches" : null,
                UnreachableFiles.Count > 0 ? $"{UnreachableFiles.Count} files no include names" : null,
            }.Where(s => s is not null));

    // -----------------------------------------------------------------
    // Building
    // -----------------------------------------------------------------

    /// <summary>
    /// The tags a template name can live under, in the order the original reads
    /// them (line 3084).
    /// </summary>
    private static readonly string[] TemplateTags =
        { "TemplateName", "Templatename", "HRButtonTemplateName", "ImageAreaTemplateName" };

    /// <summary>
    /// Draw the whole package and collect what went wrong.
    /// </summary>
    /// <param name="pkg">The package. Its MissingTemplates/MissingTextures are
    /// filled by the render pass — that is where those sets come from.</param>
    /// <param name="reference">Reference data, or the default set.</param>
    public static InspectionReport Build(Package pkg, ReferenceData? reference = null)
    {
        // A context of its own, with the default options: the report must not
        // depend on which switches the preview happens to have on, and it must
        // not disturb the caches the interface is using.
        using var ctx = new RenderContext(pkg, new RenderOptions(), reference);

        var failures = new List<Failure>();
        var clipped = new List<string>();
        int elements = 0;

        foreach (var win in pkg.Windows)
        {
            using var res = WindowRenderer.Render(ctx, win);

            elements += res.Elements.Count;
            if (res.Clipped) clipped.Add(win.Id);
            foreach (var f in res.Failures)
                failures.Add(new Failure(win.Id, f.Tag, f.Name, f.Message));
        }

        return new InspectionReport
        {
            WindowCount = pkg.Windows.Count,
            ElementCount = elements,
            MissingTemplates = FindMissingTemplates(pkg),
            UndeclaredTextures = pkg.MissingTextures
                .Where(t => !IsNone(t) && !pkg.Textures.ContainsKey(t))
                .OrderBy(t => t, StringComparer.OrdinalIgnoreCase)
                .ToList(),
            ExternalTextures = pkg.MissingTextures
                .Where(t => !IsNone(t) && pkg.Textures.ContainsKey(t))
                .OrderBy(t => t, StringComparer.OrdinalIgnoreCase)
                .Select(t => new ExternalTexture(t, pkg.Textures[t]))
                .ToList(),
            Failures = failures,
            ClippedWindows = clipped,
            EncodingMismatches = FindEncodingMismatches(pkg),
            UnreachableFiles = FindUnreachableFiles(pkg),
        };
    }

    /// <summary>
    /// The XML files the include chain does not reach, with the windows they
    /// hold. Not a fault of the editor and not always a fault of the package —
    /// but it is the difference between "the game loads this" and "the game
    /// does not", and nothing else says which.
    /// </summary>
    private static List<UnreachableFile> FindUnreachableFiles(Package pkg) =>
        IncludeChain.Unreachable(pkg)
            .Select(key => new UnreachableFile(
                pkg.PathOf(key),
                pkg.Windows.Where(w => w.File == key)
                    .Select(w => w.Id)
                    .OrderBy(id => id, StringComparer.OrdinalIgnoreCase)
                    .ToList()))
            .ToList();

    /// <summary>
    /// "none" is the format's way of saying "no texture here", not a fault. The
    /// renderer still records it, because <c>slice</c> in the original does not
    /// filter it either (line 924) — but in a report it is pure noise.
    /// </summary>
    private static bool IsNone(string name) =>
        string.Equals(name, "none", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Every element whose template is not in the package, grouped by template
    /// and sorted by how often it is missed — the order of the original.
    /// </summary>
    private static List<MissingTemplate> FindMissingTemplates(Package pkg)
    {
        var users = new Dictionary<string, SortedSet<string>>(StringComparer.OrdinalIgnoreCase);

        foreach (var win in pkg.Windows)
        {
            foreach (var def in win.Node.Elements()
                         .Where(e => e.Name.LocalName.EndsWith("Def", StringComparison.Ordinal)))
            {
                string name = TemplateNameOf(def);
                if (name.Length == 0 || IsNone(name)) continue;
                if (PackageLoader.FindTemplate(pkg, name) is not null) continue;

                if (!users.TryGetValue(name, out var list))
                    users[name] = list = new SortedSet<string>(StringComparer.Ordinal);
                list.Add($"{win.Id}  [{win.File}]");
            }
        }

        return users
            .OrderByDescending(kv => kv.Value.Count)
            .ThenBy(kv => kv.Key, StringComparer.OrdinalIgnoreCase)
            .Select(kv => new MissingTemplate(kv.Key, kv.Value.ToList()))
            .ToList();
    }

    private static string TemplateNameOf(XElement def)
    {
        foreach (string tag in TemplateTags)
        {
            string v = Xml.Tx(def, tag);
            if (v.Length > 0) return v;
        }
        return "";
    }

    /// <summary>
    /// Files that declare one encoding and are written in another — what the
    /// original leaves behind on every save (SKILL §5). Pure ASCII does not
    /// count: those bytes are the same under either encoding, so there is
    /// nothing to go wrong.
    /// </summary>
    private static List<EncodingMismatch> FindEncodingMismatches(Package pkg)
    {
        var found = new List<EncodingMismatch>();

        foreach (var (file, doc) in pkg.Docs.OrderBy(kv => kv.Key, StringComparer.Ordinal))
        {
            if (!pkg.Files.TryGetValue(file, out var bytes)) continue;
            if (bytes.All(b => b < 0x80)) continue;

            // No declaration, or one without an encoding, means UTF-8 — and
            // then the bytes cannot contradict it, because a file that is not
            // valid UTF-8 has no declaration to disagree with either.
            string declared = doc.Declaration?.Encoding ?? "";
            if (declared.Length == 0) continue;

            string actual = PackageLoader.XmlEncodingOf(bytes).WebName;
            if (!string.Equals(declared, actual, StringComparison.OrdinalIgnoreCase))
                found.Add(new EncodingMismatch(pkg.PathOf(file), declared, actual));
        }

        return found;
    }

    // -----------------------------------------------------------------
    // The text
    // -----------------------------------------------------------------

    /// <summary>
    /// The report as text, in the layout of the original (line 3092 onwards) —
    /// a heading, an explanation of what the section means, then the list.
    /// </summary>
    public string ToText()
    {
        var sb = new StringBuilder();
        sb.Append("Inspection report\n\n");
        sb.Append($"{WindowCount} windows, {ElementCount} elements drawn.\n\n");

        if (IsClean)
        {
            sb.Append("No missing templates, no unloadable textures, nothing that failed.\n");
            return sb.ToString();
        }

        if (MissingTemplates.Count > 0)
        {
            Section(sb, "MISSING TEMPLATES",
                "These elements point at templates the package does not define.",
                "They stay invisible in the game too.");
            foreach (var t in MissingTemplates)
            {
                sb.Append($"{t.Name}  ({t.Users.Count}x)\n");
                foreach (string u in t.Users) sb.Append("    ").Append(u).Append('\n');
                sb.Append('\n');
            }
        }

        if (UndeclaredTextures.Count > 0)
        {
            Section(sb, "UNDECLARED TEXTURES",
                "These texture names are used but nowhere declared with",
                "<Texture><Name>. The elements stay empty in the game too.");
            foreach (string t in UndeclaredTextures) sb.Append("    ").Append(t).Append('\n');
            sb.Append('\n');
        }

        if (ExternalTextures.Count > 0)
        {
            Section(sb, "TEXTURES FROM THE GAME FOLDER",
                "These textures are declared correctly, but the file is not in the",
                "package — it is in the game folder (Atlantis). The game shows them",
                "normally; only this preview cannot load them. The elements are",
                "hatched with a \"?\" in the preview.");
            foreach (var t in ExternalTextures)
                sb.Append("    ").Append(t.Name).Append("   ->  ").Append(t.Path).Append('\n');
            sb.Append('\n');
        }

        if (Failures.Count > 0)
        {
            Section(sb, "ELEMENTS THAT FAILED",
                "These elements threw while being drawn. The window is still shown,",
                "the element is not. This has no counterpart in the HTML original,",
                "which discards the error.");
            foreach (var f in Failures)
            {
                string what = f.Name.Length > 0 ? $"{f.Tag} \"{f.Name}\"" : f.Tag;
                sb.Append($"    {f.Window} / {what}: {f.Message}\n");
            }
            sb.Append('\n');
        }

        if (ClippedWindows.Count > 0)
        {
            Section(sb, "CLIPPED WINDOWS",
                "The image of these windows hit the upper size bound. Usually a",
                "mistyped <Position> or <Width> — a five-digit value.");
            foreach (string w in ClippedWindows) sb.Append("    ").Append(w).Append('\n');
            sb.Append('\n');
        }

        if (EncodingMismatches.Count > 0)
        {
            Section(sb, "ENCODING DOES NOT MATCH THE DECLARATION",
                "These files declare one encoding and are written in another, so",
                "their umlauts arrive mangled in the game. It is what the HTML",
                "editor leaves behind on every save. Saving here preserves the",
                "bytes rather than repairing them, because a repair would rewrite",
                "files you never opened — fix them deliberately, in one pass.");
            foreach (var m in EncodingMismatches)
                sb.Append($"    {m.File}   declares {m.Declared}, is {m.Actual}\n");
            sb.Append('\n');
        }

        if (UnreachableFiles.Count > 0)
        {
            Section(sb, "NO INCLUDE NAMES THESE FILES",
                "The client starts at uimain.xml and follows the <Include> list.",
                "These files are not in that chain, so the game never opens them,",
                "however correct they are — and DAoCEd does not list them either,",
                "because it builds its window list from the same chain. This editor",
                "loads every root-level XML file on purpose (the chain hides 54 of",
                "107 windows in a real package) and reports the difference instead.");
            foreach (var f in UnreachableFiles)
            {
                sb.Append("    ").Append(f.Path);
                if (f.Windows.Count > 0)
                    sb.Append("   ->  ").Append(string.Join(", ", f.Windows));
                sb.Append('\n');
            }
            sb.Append('\n');
        }

        return sb.ToString();
    }

    private static void Section(StringBuilder sb, string title, params string[] lines)
    {
        sb.Append(title).Append('\n');
        foreach (string l in lines) sb.Append(l).Append('\n');
        sb.Append('\n');
    }
}
