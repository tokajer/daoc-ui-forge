using System.Reflection;
using System.Text.Json;

namespace DaocUiWerkstatt.Core.Reference;

/// <summary>
/// Referenzdaten aus dem originalen DAoCEd (Brad Townsend): Beispiel-
/// werte für Adapter, Farb-Adapter, Ereignisbeschreibungen und
/// Chatpuffer. Als eingebettete JSON-Ressourcen ausgeliefert.
///
/// Diese Tabellen ersetzen geratene Werte: Balken füllen sich im
/// echten Verhältnis (z. B. 20/100), Texte zeigen realistische Länge.
/// Die XML wird dabei nie verändert.
/// </summary>
public sealed class ReferenceData
{
    /// <summary>Momentanwerte (A.s im Original): Adaptername → Wert.</summary>
    public IReadOnlyDictionary<string, string> Current { get; }

    /// <summary>Maximalwerte (A.m): Adaptername → Wert.</summary>
    public IReadOnlyDictionary<string, string> Max { get; }

    /// <summary>Beispieltexte (A.t): Adaptername → Text.</summary>
    public IReadOnlyDictionary<string, string> Texts { get; }

    /// <summary>Farb-Adapter: Name → Hex ohne #.</summary>
    public IReadOnlyDictionary<string, string> Colors { get; }

    /// <summary>Ereignisname → Beschreibung (HTML, mit &lt;br&gt;).</summary>
    public IReadOnlyDictionary<string, string> Events { get; }

    /// <summary>Chatpuffer nach BufferName: "chat", "system".</summary>
    public IReadOnlyDictionary<string, IReadOnlyList<string>> Buffers { get; }

    private ReferenceData(
        IReadOnlyDictionary<string, string> current,
        IReadOnlyDictionary<string, string> max,
        IReadOnlyDictionary<string, string> texts,
        IReadOnlyDictionary<string, string> colors,
        IReadOnlyDictionary<string, string> events,
        IReadOnlyDictionary<string, IReadOnlyList<string>> buffers)
    {
        Current = current; Max = max; Texts = texts;
        Colors = colors; Events = events; Buffers = buffers;
    }

    private static readonly Lazy<ReferenceData> _default = new(Load);

    /// <summary>Gemeinsam genutzte, einmalig geladene Instanz.</summary>
    public static ReferenceData Default => _default.Value;

    private static ReferenceData Load()
    {
        var asm = Assembly.GetExecutingAssembly();

        T Read<T>(string name)
        {
            // Ressourcenname: DaocUiWerkstatt.Core.Reference.<name>
            string res = $"DaocUiWerkstatt.Core.Reference.{name}";
            using var s = asm.GetManifestResourceStream(res)
                ?? throw new InvalidOperationException($"Ressource fehlt: {res}");
            return JsonSerializer.Deserialize<T>(s)
                ?? throw new InvalidOperationException($"Ressource leer: {res}");
        }

        // a.json hat die Form {"s":{...},"m":{...},"t":{...}}
        var a = Read<Dictionary<string, Dictionary<string, string>>>("a.json");
        var colors = Read<Dictionary<string, string>>("colors.json");
        var events = Read<Dictionary<string, string>>("events.json");
        var buffersRaw = Read<Dictionary<string, List<string>>>("buffers.json");

        var buffers = buffersRaw.ToDictionary(
            kv => kv.Key,
            kv => (IReadOnlyList<string>)kv.Value,
            StringComparer.OrdinalIgnoreCase);

        return new ReferenceData(
            a.GetValueOrDefault("s") ?? new(),
            a.GetValueOrDefault("m") ?? new(),
            a.GetValueOrDefault("t") ?? new(),
            colors, events, buffers);
    }
}
