using DaocUiWerkstatt.Core.Editing;
using DaocUiWerkstatt.Core.Ingest;
using DaocUiWerkstatt.Core.Model;
using DaocUiWerkstatt.Core.Render;
using Xunit;

namespace DaocUiWerkstatt.Tests;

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
/// look at there is <c>tools/DaocUiWerkstatt.SmokeTest</c>.</para>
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

        var again = PackageLoader.LoadFromZip(ms);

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
