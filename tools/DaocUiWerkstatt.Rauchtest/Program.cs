using DaocUiWerkstatt.Core.Ingest;
using DaocUiWerkstatt.Core.Model;
using DaocUiWerkstatt.Core.Render;
using SkiaSharp;

// Rauchtest der Zeichenschicht gegen ein echtes UI-Paket.
//
// Warum es dieses Werkzeug gibt: synthetische Test-XML trifft keine falschen
// Annahmen über echte Vorlagenstrukturen. Ein Paket mit 107 Fenstern und 1086
// Vorlagen tut das sehr wohl (SKILL §6 „Lokale Prüfmittel"). Die vorige
// Fassung lag nur im Scratchpad und war nach der Sitzung verloren — daher
// jetzt im Repo.
//
//   dotnet run --project tools/DaocUiWerkstatt.Rauchtest -- <Paketordner> [Ziel-PNG-Ordner] [Fenstername …]
//
// Ohne PNG-Ordner wird nur gezählt. Mit Fensternamen werden genau diese
// Fenster als PNG geschrieben, sonst alle.

if (args.Length == 0)
{
    Console.Error.WriteLine(
        "Aufruf: rauchtest <Paketordner|ZIP> [Ziel-PNG-Ordner] [Fenstername …]\n" +
        "Beispiel: dotnet run --project tools/DaocUiWerkstatt.Rauchtest -- \\\n" +
        "            ui-files/custom /tmp/vorschau chat merchant custom3_window");
    return 2;
}

string source = args[0];
string? pngDir = args.Length > 1 ? args[1] : null;
var wanted = args.Skip(2).ToHashSet(StringComparer.OrdinalIgnoreCase);

var t0 = System.Diagnostics.Stopwatch.StartNew();
Package pkg = File.Exists(source) ? PackageLoader.LoadFromZip(source)
                                  : PackageLoader.LoadFromDirectory(source);

Console.WriteLine($"Paket: {source}");
Console.WriteLine($"  {pkg.Windows.Count} Fenster, {pkg.ByNameLc.Count} Vorlagen in " +
                  $"{pkg.Templates.Count} Typen, {pkg.Files.Count} Dateien, " +
                  $"{pkg.Fonts.Count} Schriften  ({t0.ElapsedMilliseconds} ms)");

if (pngDir is not null) Directory.CreateDirectory(pngDir);

// Ein Kontext für alle Fenster — der Texturcache soll nicht je Fenster
// verworfen werden (genau der Fall, für den er gedacht ist).
using var ctx = new RenderContext(pkg, new RenderOptions());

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
        // Das darf nicht vorkommen: ElementRenderer-Fehler fängt der
        // WindowRenderer je Element ab. Hier landet nur, was die
        // Fensterebene selbst zerlegt.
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

        // Elementtypen, die der Renderer nicht kennt: die Knoten sind da,
        // im Ergebnis fehlen sie. Das war der Wert, der beim letzten Mal
        // 0 war und es bleiben soll.
        var drawn = res.Elements.Select(e => e.Def).ToHashSet();
        foreach (var def in win.Node.Elements()
                     .Where(e => e.Name.LocalName.EndsWith("Def", StringComparison.Ordinal)))
        {
            if (drawn.Contains(def)) continue;
            if (Xml.Tx(def, "Visible") == "false") continue;
            if (Xml.Tx(def, "ControlId").Length > 0) continue;   // vermutlich fremder Reiter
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
Console.WriteLine($"Gezeichnet: {windows} Fenster, {elements} Elemente " +
                  $"({t1.ElapsedMilliseconds} ms)");
Console.WriteLine($"  Fenster ohne Element:      {empty}");
Console.WriteLine($"  Fenster, die mitwachsen:   {grows}");
Console.WriteLine($"  Fenster mit Überstand:     {overflow}");
Console.WriteLine($"  Ausnahmen:                 {failures + crashed.Count}");
Console.WriteLine($"  Unbekannte Elementtypen:   {unknownTypes.Count}");
Console.WriteLine($"  Fehlende Vorlagen:         {missingTpl.Count}");
Console.WriteLine($"  Fehlende Texturen:         {pkg.MissingTextures.Count}");

if (unknownTypes.Count > 0)
{
    Console.WriteLine("\nNicht gezeichnete Elementtypen:");
    foreach (var (tag, n) in unknownTypes) Console.WriteLine($"  {tag}  ×{n}");
}

if (missingTpl.Count > 0)
{
    Console.WriteLine("\nFehlende Vorlagen (Auszug):");
    foreach (var m in missingTpl.Take(20)) Console.WriteLine($"  {m}");
    if (missingTpl.Count > 20) Console.WriteLine($"  … und {missingTpl.Count - 20} weitere");
}

if (crashed.Count > 0)
{
    Console.WriteLine("\nAusnahmen:");
    foreach (var c in crashed.Take(20)) Console.WriteLine($"  {c}");
    if (crashed.Count > 20) Console.WriteLine($"  … und {crashed.Count - 20} weitere");
}

if (pngDir is not null) Console.WriteLine($"\nPNG in {pngDir}");

// Rückgabewert für Skripte: 1, sobald etwas geworfen hat.
return crashed.Count > 0 || failures > 0 ? 1 : 0;
