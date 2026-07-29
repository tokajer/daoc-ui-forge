using System.Reflection;
using System.Text.Json;

namespace DaocUiWerkstatt.Core.Reference;

/// <summary>
/// Reference data from the original DAoCEd (Brad Townsend): sample values for
/// adapters, colour adapters, event descriptions and chat buffers. Shipped as
/// embedded JSON resources.
///
/// These tables take the place of guessed values: bars fill in their real
/// proportion (20/100, say), and text shows a realistic length. The XML is
/// never modified in the process.
/// </summary>
public sealed class ReferenceData
{
    /// <summary>Current values (A.s in the original): adapter name → value.</summary>
    public IReadOnlyDictionary<string, string> Current { get; }

    /// <summary>Maximum values (A.m): adapter name → value.</summary>
    public IReadOnlyDictionary<string, string> Max { get; }

    /// <summary>Sample text (A.t): adapter name → text.</summary>
    public IReadOnlyDictionary<string, string> Texts { get; }

    /// <summary>Colour adapters: name → hex without #.</summary>
    public IReadOnlyDictionary<string, string> Colors { get; }

    /// <summary>Event name → description (HTML, with &lt;br&gt;).</summary>
    public IReadOnlyDictionary<string, string> Events { get; }

    /// <summary>Chat buffers by BufferName: "chat", "system".</summary>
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

    /// <summary>The shared instance, loaded once.</summary>
    public static ReferenceData Default => _default.Value;

    private static ReferenceData Load()
    {
        var asm = Assembly.GetExecutingAssembly();

        T Read<T>(string name)
        {
            // Resource name: DaocUiWerkstatt.Core.Reference.<name>
            string res = $"DaocUiWerkstatt.Core.Reference.{name}";
            using var s = asm.GetManifestResourceStream(res)
                ?? throw new InvalidOperationException($"Resource missing: {res}");
            return JsonSerializer.Deserialize<T>(s)
                ?? throw new InvalidOperationException($"Resource empty: {res}");
        }

        // a.json has the shape {"s":{...},"m":{...},"t":{...}}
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
