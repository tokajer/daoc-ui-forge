using DaocUiForge.Core.Editing;
using DaocUiForge.Core.Ingest;
using DaocUiForge.Core.Model;
using DaocUiForge.Core.Render;
using SkiaSharp;
using Xunit;

namespace DaocUiForge.Tests;

/// <summary>
/// The idea of <c>check.js</c> from the original: run the drawing layer against
/// a REAL package. Synthetic test XML makes no wrong assumptions about template
/// structures that grew over years — a package with 107 windows and 1086
/// templates very much does
/// (<c>.claude/skills/daoc-format/pruefung.md</c>).
///
/// <para>Real packages do not belong in the repository (someone else's
/// copyright). The path therefore comes from <c>DAOC_PKG</c>; on the
/// development machine there is one under <c>ui-files/custom</c> (gitignored)
/// that serves as a fallback. Without either the test is skipped, so CI stays
/// green.</para>
///
/// <para>Only <b>package-independent</b> promises are checked — no fixed counts
/// that would be meaningless with a different package. For numbers and PNGs to
/// look at there is <c>tools/DaocUiForge.SmokeTest</c>.</para>
/// </summary>
public class RealPackageTests
{
    /// <summary>The package root, or null. Do not take <c>ui-files/</c> itself —
    /// the root-depth rule would then bite wrongly and mix variants (SKILL §6).</summary>
    private static string? PackagePath()
    {
        string? env = Environment.GetEnvironmentVariable("DAOC_PKG");
        if (!string.IsNullOrWhiteSpace(env) && Directory.Exists(env)) return env;

        // Walk up from the test directory (bin/Debug/netX) to the repo root.
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            string local = Path.Combine(dir.FullName, "ui-files", "custom");
            if (Directory.Exists(local)) return local;
            dir = dir.Parent;
        }
        return null;
    }

    [Fact]
    public void EveryWindowDrawsWithoutExceptionsAndWithoutUnknownTypes()
    {
        string? path = PackagePath();

        // No package around → nothing to check. xUnit 2.9 cannot report a test
        // as "skipped" at run time (that arrives with v3), hence a silent
        // return rather than a failure. A failure would be worse: CI would be
        // permanently red even though real packages must never live there.
        if (path is null) return;

        var pkg = PackageLoader.LoadFromDirectory(path);
        Assert.NotEmpty(pkg.Windows);

        using var ctx = new RenderContext(pkg);

        int defs = 0, drawn = 0;
        var unknown = new SortedSet<string>(StringComparer.Ordinal);
        var failures = new List<string>();

        foreach (var win in pkg.Windows)
        {
            using var res = WindowRenderer.Render(ctx, win);

            defs += res.DefCount;
            drawn += res.Elements.Count;
            foreach (var f in res.Failures)
                failures.Add($"{win.Id} / {f.Tag}: {f.Message}");

            // The image may only come out smaller than the content when the
            // emergency bound has bitten.
            Assert.False(res.Clipped, $"{win.Id}: image cut off at the upper bound");
            Assert.True(res.Bitmap.Width >= res.DeclaredWidth,
                $"{win.Id}: image narrower than declared");
            Assert.True(res.Bitmap.Height >= res.DeclaredHeight,
                $"{win.Id}: image shorter than declared");

            // Every drawn element has to lie inside the image — mouse picking
            // builds on that later.
            foreach (var el in res.Elements)
            {
                Assert.True(el.Bounds.Left >= 0 && el.Bounds.Top >= 0,
                    $"{win.Id} / {el.Tag}: placed left of or above the image ({el.Bounds})");
                Assert.True(el.Bounds.Left <= res.Bitmap.Width
                            && el.Bounds.Top <= res.Bitmap.Height,
                    $"{win.Id} / {el.Tag}: placed outside the image ({el.Bounds})");
            }

            // Element types the renderer does not know (the
            // `default: return null` branch in the original). Reliably
            // countable only for windows without tabs — elsewhere elements are
            // rightly absent.
            if (res.Tabs.Count == 0 && res.Elements.Count < res.DefCount)
            {
                var drawnDefs = res.Elements.Select(e => e.Def).ToHashSet();
                foreach (var def in win.Node.Elements()
                             .Where(e => e.Name.LocalName.EndsWith("Def", StringComparison.Ordinal))
                             .Where(e => Xml.Tx(e, "Visible") != "false")
                             .Where(e => !drawnDefs.Contains(e)))
                    unknown.Add(def.Name.LocalName);
            }
        }

        Assert.Empty(failures);
        Assert.Empty(unknown);

        // A rough lower bound against silent loss of function: if a third of
        // the elements suddenly disappears something is broken, even when no
        // exception flies — exactly the case features.js uncovered in the
        // original.
        Assert.True(drawn > defs * 0.8,
            $"only {drawn} of {defs} element nodes drawn");
    }

    /// <summary>
    /// The promise saving rests on (ARCHITEKTUR §6): a file nobody touched comes
    /// out of <see cref="PackageWriter"/> byte for byte as it went in. Only then
    /// does a change produce a diff of the changed lines instead of the whole
    /// file — and only then is "export the package" harmless for the 100-odd
    /// files the session never looked at.
    ///
    /// <para>Real XML, and plenty of it, is what makes this worth testing:
    /// German umlauts in ISO-8859-1, tabs for indentation, comments before the
    /// root element, one file with a declaration that names no encoding.</para>
    /// </summary>
    [Fact]
    public void UntouchedFilesAreWrittenBackUnchanged()
    {
        string? path = PackagePath();
        if (path is null) return;

        var pkg = PackageLoader.LoadFromDirectory(path);
        Assert.NotEmpty(pkg.Docs);

        var differing = new List<string>();
        foreach (var key in pkg.Docs.Keys.OrderBy(k => k, StringComparer.Ordinal))
        {
            byte[] before = pkg.Files[key];
            byte[] after = PackageWriter.SerializeFile(pkg, key);
            if (!before.AsSpan().SequenceEqual(after))
                differing.Add($"{key}: {Excerpt(before, after)}");
        }

        Assert.True(differing.Count == 0,
            $"{differing.Count} of {pkg.Docs.Count} files changed:\n" +
            string.Join("\n", differing.Take(5)));
    }

    /// <summary>
    /// The promise undo rests on (<see cref="UndoStack"/>): the text of a
    /// document parses back into a tree that serialises to the same bytes. An
    /// undo that drifted here would rewrite files nobody edited, and it would
    /// do it in the one place where the drift is invisible until the save.
    ///
    /// <para>Real files are what makes this worth asking: tabs for
    /// indentation, comments before the root element, two blank lines between
    /// entries, one file whose declaration names no encoding, and 97 whose
    /// declaration contradicts their bytes.</para>
    /// </summary>
    [Fact]
    public void EveryDocumentSurvivesTheRoundTripAnUndoPutsItThrough()
    {
        string? path = PackagePath();
        if (path is null) return;

        var pkg = PackageLoader.LoadFromDirectory(path);
        Assert.NotEmpty(pkg.Docs);

        var differing = new List<string>();
        foreach (var key in pkg.Docs.Keys.OrderBy(k => k, StringComparer.Ordinal).ToList())
        {
            byte[] before = PackageWriter.SerializeFile(pkg, key);

            string snapshot = PackageWriter.SerializeText(pkg.Docs[key]);
            pkg.Docs[key] = System.Xml.Linq.XDocument.Parse(
                snapshot, System.Xml.Linq.LoadOptions.PreserveWhitespace);

            if (!before.AsSpan().SequenceEqual(PackageWriter.SerializeFile(pkg, key)))
                differing.Add(key);
        }

        Assert.True(differing.Count == 0,
            $"{differing.Count} of {pkg.Docs.Count} documents changed on the way through a snapshot:\n" +
            string.Join("\n", differing.Take(5)));

        // And the package that comes out of it is the package that went in.
        PackageLoader.Reindex(pkg);
        var fresh = PackageLoader.LoadFromDirectory(path);
        Assert.Equal(fresh.Windows.Count, pkg.Windows.Count);
        Assert.Equal(fresh.ByNameLc.Count, pkg.ByNameLc.Count);
        Assert.Equal(fresh.Textures.Count, pkg.Textures.Count);
        Assert.Equal(fresh.Fonts.Count, pkg.Fonts.Count);
        Assert.Equal(
            fresh.Windows.Select(w => w.Id + "@" + w.File),
            pkg.Windows.Select(w => w.Id + "@" + w.File));
    }

    /// <summary>
    /// No file of somebody else's tooling is taken for a package file. The
    /// package this runs against is a working copy: it carries a <c>.git</c>
    /// directory of its own, and every one of those files used to be read in
    /// and then written into a ZIP export.
    ///
    /// <para>Package-independent: whatever the package is, a dot-prefixed
    /// segment is metadata (<see cref="PackageLoader.IsPackageFile"/>).</para>
    /// </summary>
    [Fact]
    public void NoMetadataOfOtherToolingIsTakenForAPackageFile()
    {
        string? path = PackagePath();
        if (path is null) return;

        var pkg = PackageLoader.LoadFromDirectory(path);
        Assert.NotEmpty(pkg.Files);

        // Asked of the keys directly rather than through IsPackageFile: a test
        // that consults the rule it is checking passes whatever the rule says.
        var stray = pkg.Files.Keys
            .Where(k => k.Split('/').Any(seg => seg.Length > 1 && seg[0] == '.'))
            .Take(5).ToList();
        Assert.True(stray.Count == 0, "loaded as package files: " + string.Join(", ", stray));
    }

    /// <summary>
    /// Nor is somebody else's dependency tree taken for package content. The
    /// package this runs against carries a checkout under <c>custom/picker</c>
    /// whose <c>node_modules</c> outweighs the package itself several times
    /// over, and all of it used to be read in and exported.
    ///
    /// <para>Unlike the dot rule this is a setting
    /// (<see cref="PackageLoader.DefaultSkippedFolders"/>), so the check is that
    /// the default really applies on the way in, asked of the keys rather than
    /// of the rule.</para>
    /// </summary>
    [Fact]
    public void NoDependencyTreeIsTakenForPackageContent()
    {
        string? path = PackagePath();
        if (path is null) return;

        var pkg = PackageLoader.LoadFromDirectory(path);
        Assert.NotEmpty(pkg.Files);

        var stray = pkg.Files.Keys
            .Where(k => k.Split('/').SkipLast(1).Contains("node_modules", StringComparer.OrdinalIgnoreCase))
            .Take(5).ToList();
        Assert.True(stray.Count == 0, "loaded as package files: " + string.Join(", ", stray));
    }

    /// <summary>
    /// The export survives a real package: 10,000-odd files through the ZIP
    /// and back in, with the windows, the templates and the textures still
    /// there. The synthetic test cannot say that — it has three files.
    /// </summary>
    [Fact]
    public void The_package_exports_as_a_zip_and_loads_back_complete()
    {
        string? path = PackagePath();
        if (path is null) return;

        var pkg = PackageLoader.LoadFromDirectory(path);

        using var ms = new MemoryStream();
        PackageWriter.WriteZip(pkg, ms);
        ms.Position = 0;

        using var again = PackageLoader.LoadFromZip(ms);

        Assert.Equal(pkg.Files.Count, again.Files.Count);
        Assert.Equal(pkg.Windows.Count, again.Windows.Count);
        Assert.Equal(pkg.ByNameLc.Count, again.ByNameLc.Count);
        Assert.Equal(pkg.Textures.Count, again.Textures.Count);
        Assert.Equal(
            pkg.Windows.Select(w => w.Id).OrderBy(x => x, StringComparer.Ordinal),
            again.Windows.Select(w => w.Id).OrderBy(x => x, StringComparer.Ordinal));

        // And the bytes of the files themselves, not just their number.
        foreach (var kv in pkg.Files)
            Assert.True(kv.Value.AsSpan().SequenceEqual(again.Files[kv.Key]),
                $"{kv.Key}: bytes changed on the way through the ZIP");
    }

    /// <summary>
    /// Creating a template and binding a texture against the real thing: the
    /// file gains exactly those lines and nothing else moves.
    ///
    /// <para>The synthetic tests say the node lands in the tree and the lookups
    /// follow. What they cannot say is what the <i>file</i> looks like
    /// afterwards — and that is the promise of this port: an edit touches its
    /// own lines and leaves the other five hundred alone (see
    /// <see cref="UntouchedFilesAreWrittenBackUnchanged"/>). A file written on
    /// tabs must come back on tabs.</para>
    /// </summary>
    [Fact]
    public void Creating_a_template_and_a_texture_adds_lines_and_moves_nothing()
    {
        string? path = PackagePath();
        if (path is null) return;

        var pkg = PackageLoader.LoadFromDirectory(path);
        Assert.NotEmpty(pkg.Docs);

        // The file the app would write into: the one the first window lives in.
        string key = pkg.Windows.First().File;
        var doc = pkg.Docs[key];

        string[] before = Lines(pkg.Files[key]);

        // A type the package really uses, so the create is the one the picker
        // would offer.
        string type = ChoiceList.TemplateTypes(pkg).First().Value;
        TemplateCatalog.Create(pkg, doc, type, "forge_test_template");
        TextureCatalog.Create(pkg, doc, "forge_test_texture", "custom/Assets/Textures/forge_test.tga");

        string[] after = Lines(PackageWriter.SerializeFile(pkg, key));

        // What the two edits did to the file, worked out rather than assumed:
        // how far the lines still agree from the front, and how far from the
        // back.
        int head = 0;
        while (head < before.Length && before[head] == after[head]) head++;

        int tail = 0;
        while (tail < before.Length - head && before[^(tail + 1)] == after[^(tail + 1)]) tail++;

        // Every line of the old file is in one of the two, so the change is an
        // insertion and nothing at all was rewritten. This is the check that
        // catches a re-indenting writer; a plain "contains" would not.
        Assert.Equal(before.Length, head + tail);

        // Two blocks: <Type><Name><Size><X><Y></Size></Type> is 7 lines,
        // <Texture><Name><File></Texture> is 4. And they carry the file's own
        // indentation, not a default of ours.
        //
        // Blank lines are left out of the comparison on purpose: whether a file
        // keeps empty lines between its top-level entries is its own style, the
        // new entries inherit it through the placement, and how many there are
        // is a fact about this package rather than a promise of the code.
        string step = XmlEdit.IndentUnitOf(doc);
        Assert.Equal(new[]
        {
            step + "<" + type + ">",
            step + step + "<Name>forge_test_template</Name>",
            step + step + "<Size>",
            step + step + step + "<X>16</X>",
            step + step + step + "<Y>16</Y>",
            step + step + "</Size>",
            step + "</" + type + ">",
            step + "<Texture>",
            step + step + "<Name>forge_test_texture</Name>",
            step + step + "<File>custom/Assets/Textures/forge_test.tga</File>",
            step + "</Texture>",
        }, after[head..^tail].Where(l => l.Trim().Length > 0).ToArray());

        // The loader takes both back.
        var again = PackageLoader.Load(new Dictionary<string, byte[]>(StringComparer.Ordinal)
        {
            [key] = PackageWriter.SerializeFile(pkg, key),
        });
        Assert.NotNull(PackageLoader.FindTemplate(again, "forge_test_template"));
        Assert.Equal("custom/Assets/Textures/forge_test.tga", again.Textures["forge_test_texture"]);
    }

    /// <summary>
    /// Adding a window against the real thing: a file that was not there
    /// appears, the include list gains one line, and nothing else in it moves.
    ///
    /// <para>The synthetic cases build their include host out of four tidy
    /// lines. <c>assets.xml</c> of the reference package keeps two blank lines
    /// between its entries, and that is exactly the shape that caught out
    /// <see cref="XmlEdit"/> once already (SKILL §5b) — a new entry has to
    /// inherit the spacing without taking it inwards as indentation.</para>
    /// </summary>
    [Fact]
    public void Adding_a_window_writes_a_file_and_one_include_line()
    {
        string? path = PackagePath();
        if (path is null) return;

        var pkg = PackageLoader.LoadFromDirectory(path);
        if (PackageEditor.IncludeHost(pkg) is not string host) return;

        string[] before = Lines(pkg.Files[host]);

        var win = PackageEditor.CreateWindow(pkg, "forge_test_window", 320, 240);

        // The include list: one line more, and every old line still there.
        string[] after = Lines(PackageWriter.SerializeFile(pkg, host));

        int head = 0;
        while (head < before.Length && before[head] == after[head]) head++;

        int tail = 0;
        while (tail < before.Length - head && before[^(tail + 1)] == after[^(tail + 1)]) tail++;

        Assert.Equal(before.Length, head + tail);
        Assert.Equal(
            new[] { XmlEdit.IndentUnitOf(pkg.Docs[host]) + "<Include>forge_test_window.xml</Include>" },
            after[head..^tail].Where(l => l.Trim().Length > 0).ToArray());

        // And the window file itself is a package the loader takes back.
        var again = PackageLoader.Load(new Dictionary<string, byte[]>(StringComparer.Ordinal)
        {
            [win.File] = PackageWriter.SerializeFile(pkg, win.File),
        });
        var back = Assert.Single(again.Windows);
        Assert.Equal("forge_test_window", back.Id);
        Assert.Equal("320", Xml.Tx(back.Node, "Width"));
        Assert.Equal("240", Xml.Tx(back.Node, "Height"));
    }

    /// <summary>
    /// The client knows twenty custom windows and this package uses all of
    /// them — so the wizard has nothing to offer, which is the case DAoCEd
    /// answers with a message box.
    /// </summary>
    [Fact]
    public void The_reference_package_has_no_custom_window_name_left()
    {
        string? path = PackagePath();
        if (path is null) return;

        var pkg = PackageLoader.LoadFromDirectory(path);

        // Package-independent: whatever is free must not already be in use.
        foreach (string name in PackageEditor.FreeCustomNames(pkg))
            Assert.DoesNotContain(pkg.Windows, w =>
                string.Equals(w.Id, name, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Every template of a real package gets planned and drawn. Synthetic XML
    /// cannot tell whether the shape is read off the right tags: it is written
    /// from the same understanding the code is.
    ///
    /// <para>Package-independent, so no counts: nothing may throw, a plan must
    /// never ask for a surface past the bound, and most templates must come out
    /// with a picture, not counting those that point at a texture outside the
    /// package (the Atlantis folder, SKILL §4).</para>
    /// </summary>
    [Fact]
    public void Most_templates_of_the_real_package_draw_a_preview()
    {
        string? path = PackagePath();
        if (path is null) return;

        var pkg = PackageLoader.LoadFromDirectory(path);
        using var ctx = new RenderContext(pkg);

        var all = TemplateCatalog.All(pkg);
        Assert.NotEmpty(all);

        int drawn = 0, outside = 0;
        foreach (var t in all)
        {
            var plan = TemplatePreview.Plan(pkg, t.Node);
            Assert.InRange(plan.Width, 0, TemplatePreview.MaxSide);
            Assert.InRange(plan.Height, 0, TemplatePreview.MaxSide);

            using var bmp = TemplatePreview.Render(ctx.Textures, plan);
            if (bmp is null)
            {
                // The emotes: their texture is the game's, not the package's.
                if (pkg.MissingTextures.Contains(NineSlice.TextureNameOf(t.Node))) outside++;
                continue;
            }

            Assert.Equal((int)Math.Ceiling(plan.Width), bmp.Width);
            Assert.Equal((int)Math.Ceiling(plan.Height), bmp.Height);
            drawn++;
        }

        Assert.True(drawn > (all.Count - outside) * 9 / 10,
            $"only {drawn} of {all.Count - outside} templates drew anything");
    }

    /// <summary>The game installation beside the package, or null.</summary>
    private static string? GamePath()
    {
        string? env = Environment.GetEnvironmentVariable("DAOC_GAME");
        if (!string.IsNullOrWhiteSpace(env) && Directory.Exists(env)) return env;

        if (PackagePath() is not string pkg) return null;
        string sibling = Path.Combine(Path.GetDirectoryName(pkg)!, "atlantis");
        return Directory.Exists(sibling) ? sibling : null;
    }

    [Fact]
    public void TheGameFolderMakesTheAtlantisTexturesDraw()
    {
        /* The whole point of the setting. `atlantis/emoticons.tga` is a correct
           reference to a file the game has and the package does not (SKILL §4),
           and until the folder could be indexed those elements could only ever
           be hatched. */
        string? path = PackagePath();
        string? game = GamePath();
        if (path is null || game is null) return;

        var pkg = PackageLoader.LoadFromDirectory(path);
        int filesBefore = pkg.Files.Count;

        using (var before = new RenderContext(pkg))
        {
            foreach (var win in pkg.Windows) WindowRenderer.Render(before, win).Dispose();
        }

        var unloadable = pkg.MissingTextures
            .Where(t => pkg.Textures.ContainsKey(t))
            .ToList();
        Assert.NotEmpty(unloadable);          // the reference package has these

        // Index the installation the same way the app does, and draw again.
        Assert.True(GameFolder.Mount(pkg, game) > 0);
        pkg.MissingTextures.Clear();

        using (var after = new RenderContext(pkg))
        {
            foreach (var win in pkg.Windows) WindowRenderer.Render(after, win).Dispose();
        }

        var still = pkg.MissingTextures.Where(t => pkg.Textures.ContainsKey(t)).ToList();
        Assert.True(still.Count < unloadable.Count,
            $"the game folder resolved nothing: {unloadable.Count} before, {still.Count} after");
        Assert.NotEmpty(pkg.GameFolderTextures);

        /* And the condition the feature rests on: mounting added nothing to the
           package, so an export still ships only the package's own files.
           Checked as "the table did not grow" rather than "no game path is also
           a package path" — the reference package really does carry its own
           compass.bmp beside the game's, and that overriding is the point. */
        Assert.Equal(filesBefore, pkg.Files.Count);
    }

    [Fact]
    public void AnImportedFileSurvivesAZipRoundTrip()
    {
        /* The other half: a file copied into an open package has to reach the
           disk. It has no document, so PackageWriter.ChangedFiles does not
           know about it — Package.AddedFiles is what carries it. */
        string? path = PackagePath();
        if (path is null) return;

        var pkg = PackageLoader.LoadFromDirectory(path);

        string source = Path.Combine(Path.GetTempPath(), "daoc-import-" + Guid.NewGuid().ToString("N") + ".tga");
        var tga = new byte[18 + 16 * 16 * 3];
        tga[2] = 2; tga[12] = 16; tga[14] = 16; tga[16] = 24;
        File.WriteAllBytes(source, tga);

        try
        {
            var added = ResourceImport.Add(pkg, source, "custom/Assets/Textures/zzz_test.tga");
            Assert.Contains(added.Key, PackageWriter.PendingFiles(pkg));

            using var stream = new MemoryStream();
            PackageWriter.WriteZip(pkg, stream);
            stream.Position = 0;

            using var back = PackageLoader.LoadFromZip(stream);
            Assert.True(back.Files.ContainsKey(added.Key));
            Assert.Equal(tga.Length, back.Files[added.Key].Length);
        }
        finally
        {
            File.Delete(source);
        }
    }

    /// <summary>
    /// The one test in this file that pins a package's own pixels, and the
    /// reason it is allowed to: the numbers come from a screenshot of the
    /// RUNNING GAME (<c>ui-files/screenshots-ingame/summary_ingame.png</c>,
    /// 2026-08-07) rather than from this port. It is the ground truth for the
    /// font rule of SKILL §4 — &lt;Height&gt; is the font size and the first
    /// baseline sits one whole ascender below the top of the element. Read the
    /// other way round the four labels come out 5 rows tall instead of 7 and
    /// one to three pixels high, which is the fault this pins.
    /// </summary>
    [Fact]
    public void TheLabelsOfSummaryLandWhereTheGamePutsThem()
    {
        string? path = PackagePath();
        if (path is null) return;

        var pkg = PackageLoader.LoadFromDirectory(path);
        var win = pkg.Windows.FirstOrDefault(w =>
            string.Equals(w.Id, "summary", StringComparison.OrdinalIgnoreCase));
        if (win is null) return;                    // another package: nothing to say

        using var ctx = new RenderContext(pkg);
        using var res = WindowRenderer.Render(ctx, win);

        // The four white numbers, in the left 60 px where only they are white.
        var rows = new SortedSet<int>();
        for (int y = 0; y < res.Bitmap.Height; y++)
            for (int x = 0; x < Math.Min(60, res.Bitmap.Width); x++)
            {
                var p = res.Bitmap.GetPixel(x, y);
                if (p.Alpha > 200 && p.Red > 200 && p.Green > 200 && p.Blue > 200)
                {
                    rows.Add(y);
                    break;
                }
            }

        // Bands of consecutive rows, as [first, last].
        var bands = new List<(int First, int Last)>();
        foreach (int y in rows)
        {
            if (bands.Count > 0 && bands[^1].Last == y - 1) bands[^1] = (bands[^1].First, y);
            else bands.Add((y, y));
        }

        /* What the screenshot showed, said without the numbers of one version of
           the package: digits stand on the baseline, one whole ascender below
           <Position>, and are as tall as the font's own digit. */
        var expected = win.Node.Elements()
            .Where(e => e.Name.LocalName is "LabelDef" or "ScalarLabelDef")
            .Select(e => (Font: Xml.Tx(e, "FontName"), Pos: Xml.Sub(e, "Position")))
            .Where(e => RenderMath.Num(Xml.Tx(e.Pos, "X")) < 40)
            .Select(e =>
            {
                using var paint = new SKPaint { Typeface = ctx.Fonts.Typeface(e.Font), TextSize = ctx.Fonts.SizePx(e.Font) };
                var digit = new SKRect();
                paint.MeasureText("0", ref digit);
                int below = res.Origin.Y + (int)RenderMath.Num(Xml.Tx(e.Pos, "Y")) + (int)Math.Ceiling(-paint.FontMetrics.Ascent);
                return (First: below - (int)Math.Round(-digit.Top), Last: below - 1);
            })
            .OrderBy(r => r.First)
            .ToList();

        Assert.NotEmpty(expected);
        Assert.Equal(expected, bands);
    }

    [Fact]
    public void TheTabRowOfCommunityLandsWhereTheGamePutsIt()
    {
        string? path = PackagePath();
        if (path is null) return;

        var pkg = PackageLoader.LoadFromDirectory(path);
        var win = pkg.Windows.FirstOrDefault(w =>
            string.Equals(w.Id, "community", StringComparison.OrdinalIgnoreCase));
        if (win is null) return;                    // another package: nothing to say

        var tabs = win.Node.Elements()
            .FirstOrDefault(e => e.Name.LocalName == "TabsDef");
        if (tabs is null) return;

        using var ctx = new RenderContext(pkg);
        using var res = WindowRenderer.Render(ctx, win);

        var box = res.Elements.First(e => e.Def == tabs).Bounds;

        double N(string tag) => RenderMath.Num(Xml.Tx(tabs, tag));
        var at = Xml.Sub(tabs, "Position");
        double x = 2 * RenderMath.Num(Xml.Tx(at, "X")), y = 2 * RenderMath.Num(Xml.Tx(at, "Y"));

        /* community_ingame.png: the window frame runs 28..582 x 8..382 in the
           screenshot for a declared 605 x 410, and all four edges of the tab
           control sit at (8,30)-(598,398) once that scale is taken out. The
           declared <Position> is (4,15) and the declared size 590 x 368 — so
           the size holds and the origin is the position twice over. */
        Assert.Equal(SKRect.Create((float)x, (float)y, (float)N("Width"), (float)N("Height")), box);
    }

    [Fact]
    public void TheGuildListOfCommunity_DrawsTheTextureOfEveryColumnHeader()
    {
        /* ListBoxHeaderTemplate names its texture <Texture><Name>, not
           <Texture><TextureName> — the only template type that does. The
           package's own list box is what turned that up: all seven column
           headers of listbox_guild point at "page4", and with the usual
           spelling alone not one of them resolved, so the guild list of
           community_window drew a row of "texture missing" cells where
           DAoCEd (community_daocd.png) draws icons. */
        string? path = PackagePath();
        if (path is null) return;

        var pkg = PackageLoader.LoadFromDirectory(path);
        var tpl = PackageLoader.FindTemplate(pkg, "listbox_guild", "ListBoxTemplate");
        if (tpl is null) return;                    // another package: nothing to say

        var heads = tpl.Elements()
            .Where(e => e.Name.LocalName == "HeaderControl")
            .Select(e => PackageLoader.FindTemplate(pkg, Xml.Tx(e, "TemplateName"),
                                                    "ListBoxHeaderTemplate"))
            .ToList();

        Assert.NotEmpty(heads);
        foreach (var head in heads)
        {
            Assert.NotNull(head);
            string tex = NineSlice.TextureNameOf(head);
            Assert.False(tex.Length == 0,
                $"{Xml.NameOf(head, "?")} names no texture — <Texture><Name> not read?");
            Assert.True(pkg.Textures.ContainsKey(tex),
                $"{Xml.NameOf(head, "?")} points at the undeclared texture {tex}.");
        }
    }

    /// <summary>What the picker offers for a template field has to contain what real windows use there.</summary>
    [Fact]
    public void EveryTemplateInUseIsOfferedForItsField()
    {
        if (PackagePath() is not { } path) return;
        var pkg = PackageLoader.LoadFromDirectory(path);

        var wrong = new SortedSet<string>(StringComparer.Ordinal);
        int seen = 0;
        foreach (var def in pkg.Windows.SelectMany(w => w.Node.Elements()))
        foreach (string tag in new[] { "TemplateName", "HRButtonTemplateName", "ImageAreaTemplateName", "IconTemplateName", "IconTemplate" })
        {
            string name = Xml.Tx(def, tag);
            if (!def.Name.LocalName.EndsWith("Def", StringComparison.Ordinal) || !pkg.ByNameLc.ContainsKey(name)) continue;
            seen++;
            var types = ChoiceList.TemplateTypesFor(def.Name.LocalName, tag);
            if (!ChoiceList.Templates(pkg, types).Any(c => string.Equals(c.Value, name, StringComparison.OrdinalIgnoreCase)))
                wrong.Add($"{def.Name.LocalName}/{tag}: {name}");
        }
        Assert.True(seen > 0);
        Assert.True(wrong.Count == 0, string.Join("\n", wrong));
    }

    private static string[] Lines(byte[] bytes) =>
        PackageLoader.XmlEncodingOf(bytes).GetString(bytes).Split('\n');

    /// <summary>Where two byte arrays first differ, with a little context around it.</summary>
    private static string Excerpt(byte[] a, byte[] b)
    {
        int i = 0;
        while (i < a.Length && i < b.Length && a[i] == b[i]) i++;

        static string Show(byte[] x, int from, int len) =>
            System.Text.Encoding.Latin1.GetString(
                    x, Math.Max(0, from), Math.Clamp(len, 0, Math.Max(0, x.Length - Math.Max(0, from))))
                .Replace("\n", "\\n").Replace("\t", "\\t");

        return $"{a.Length} vs {b.Length} bytes, first difference at {i}: " +
               $"…{Show(a, i - 30, 70)}… against …{Show(b, i - 30, 70)}…";
    }
}
