using DaocUiForge.Core.Ingest;
using DaocUiForge.Core.Model;
using DaocUiForge.Core.Render;
using SkiaSharp;

// Smoke test of the drawing layer against a real UI package.
//
// Why this tool exists: synthetic test XML makes no wrong assumptions about
// real template structures. A package with 107 windows and 1086 templates very
// much does (SKILL §6, "local means of inspection"). The previous version of
// this lived in a scratchpad and was lost after the session — hence a place in
// the repository now.
//
//   dotnet run --project tools/DaocUiForge.SmokeTest -- [--game] <packageFolder> [pngFolder] [window …]
//
// Without a PNG folder it only counts. With window names, exactly those windows
// are written as PNG; otherwise all of them are.

if (args.Length == 0)
{
    Console.Error.WriteLine(
        "Usage: smoketest <packageFolder|zip|7z> [pngFolder] [window …]\n" +
        "Example: dotnet run --project tools/DaocUiForge.SmokeTest -- \\\n" +
        "            ui-files/custom /tmp/preview chat merchant custom3_window");
    return 2;
}

// --game draws without the editor's own hints: the window as the client shows it.
bool game = args.Contains("--game");
args = args.Where(a => a != "--game").ToArray();

string source = args[0];
string? pngDir = args.Length > 1 ? args[1] : null;
var wanted = args.Skip(2).ToHashSet(StringComparer.OrdinalIgnoreCase);

var t0 = System.Diagnostics.Stopwatch.StartNew();
using Package pkg = File.Exists(source) ? PackageLoader.LoadFromArchive(source)
                                        : PackageLoader.LoadFromDirectory(source);

Console.WriteLine($"Package: {source}");
Console.WriteLine($"  {pkg.Windows.Count} windows, {pkg.ByNameLc.Count} templates in " +
                  $"{pkg.Templates.Count} types, {pkg.Files.Count} files, " +
                  $"{pkg.Fonts.Count} fonts  ({t0.ElapsedMilliseconds} ms)");

if (pngDir is not null) Directory.CreateDirectory(pngDir);

// One context for every window — the texture cache is not meant to be thrown
// away per window, which is exactly what it is there for.
using var ctx = new RenderContext(pkg, new RenderOptions { ShowEditorHints = !game, FourthQuickbar = game });

int windows = 0, elements = 0, empty = 0, failures = 0, grows = 0, overflow = 0;
var unknownTypes = new SortedDictionary<string, int>(StringComparer.Ordinal);
var missingTpl = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
var crashed = new List<string>();
var t1 = System.Diagnostics.Stopwatch.StartNew();

foreach (var win in pkg.Windows)
{
    RenderedWindow res;
    try
    {
        res = WindowRenderer.Render(ctx, win);
    }
    catch (Exception ex)
    {
        // This must not happen: the WindowRenderer catches ElementRenderer
        // failures per element. Only something that takes the window level
        // itself apart ends up here.
        crashed.Add($"{win.Id}: {ex.GetType().Name} {ex.Message}");
        continue;
    }

    using (res)
    {
        windows++;
        elements += res.Elements.Count;
        if (res.Elements.Count == 0) empty++;
        failures += res.Failures.Count;
        if (res.Grows) grows++;
        if (res.Origin != new SKPointI(0, 0) ||
            res.Bitmap.Width > res.DeclaredWidth || res.Bitmap.Height > res.DeclaredHeight)
            overflow++;

        foreach (var f in res.Failures)
            crashed.Add($"{win.Id} / {f.Tag} {f.Name}: {f.Message}");

        foreach (var el in res.Elements)
            if (el.MissingTemplate is not null) missingTpl.Add(el.MissingTemplate);

        // Element types the renderer does not know: the nodes are there, but
        // they are absent from the result. This is the number that was 0 last
        // time and should stay that way.
        var drawn = res.Elements.Select(e => e.Def).ToHashSet();
        foreach (var def in win.Node.Elements()
                     .Where(e => e.Name.LocalName.EndsWith("Def", StringComparison.Ordinal)))
        {
            if (drawn.Contains(def)) continue;
            if (Xml.Tx(def, "Visible") == "false") continue;
            if (Xml.Tx(def, "ControlId").Length > 0) continue;   // probably another tab
            unknownTypes.TryGetValue(def.Name.LocalName, out int n);
            unknownTypes[def.Name.LocalName] = n + 1;
        }

        if (pngDir is not null && (wanted.Count == 0 || wanted.Contains(win.Id)))
        {
            using var img = SKImage.FromBitmap(res.Bitmap);
            using var data = img.Encode(SKEncodedImageFormat.Png, 100);
            using var fs = File.Create(Path.Combine(pngDir, win.Id + ".png"));
            data.SaveTo(fs);
        }
    }
}

Console.WriteLine();
Console.WriteLine($"Drawn: {windows} windows, {elements} elements " +
                  $"({t1.ElapsedMilliseconds} ms)");
Console.WriteLine($"  windows without elements:  {empty}");
Console.WriteLine($"  windows that grow:         {grows}");
Console.WriteLine($"  windows with overflow:     {overflow}");
Console.WriteLine($"  exceptions:                {failures + crashed.Count}");
Console.WriteLine($"  unknown element types:     {unknownTypes.Count}");
Console.WriteLine($"  missing templates:         {missingTpl.Count}");
Console.WriteLine($"  missing textures:          {pkg.MissingTextures.Count}");

if (unknownTypes.Count > 0)
{
    Console.WriteLine("\nElement types that were not drawn:");
    foreach (var (tag, n) in unknownTypes) Console.WriteLine($"  {tag}  ×{n}");
}

if (missingTpl.Count > 0)
{
    Console.WriteLine("\nMissing templates (excerpt):");
    foreach (var m in missingTpl.Take(20)) Console.WriteLine($"  {m}");
    if (missingTpl.Count > 20) Console.WriteLine($"  … and {missingTpl.Count - 20} more");
}

if (crashed.Count > 0)
{
    Console.WriteLine("\nExceptions:");
    foreach (var c in crashed.Take(20)) Console.WriteLine($"  {c}");
    if (crashed.Count > 20) Console.WriteLine($"  … and {crashed.Count - 20} more");
}

if (pngDir is not null) Console.WriteLine($"\nPNG in {pngDir}");

// Exit code for scripts: 1 as soon as anything threw.
return crashed.Count > 0 || failures > 0 ? 1 : 0;
