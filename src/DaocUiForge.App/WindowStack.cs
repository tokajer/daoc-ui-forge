using Avalonia;
using DaocUiForge.Core.Model;
using DaocUiForge.Core.Render;

namespace DaocUiForge.App;

/// <summary>
/// Which windows are open on the full-screen stage and where they sit —
/// DAoCEd's <c>WindowStack</c>, which its <c>CloseAllAction</c> empties.
///
/// <para><b>Why the position lives here and not in the XML.</b> A
/// &lt;WindowTemplate&gt; declares a size and nothing about where it sits on
/// screen: in the game the player drags a window and the client remembers it,
/// per character. So an arrangement is a property of this session, exactly like
/// the test values — and like them it is deliberately never written to the
/// package.</para>
///
/// <para>Kept by <see cref="MainWindow"/> rather than by the preview window, so
/// closing the full-screen view and opening it again finds the same
/// arrangement. Ids rather than <see cref="WindowDef"/>s, because loading
/// another package replaces every one of those objects and a stale reference
/// would draw a window that is no longer in the package.</para>
/// </summary>
public sealed class WindowStack
{
    /// <summary>One entry: which window, and where its top-left corner is.</summary>
    public sealed class Entry
    {
        public required string Id { get; set; }

        public Point Position { get; set; }

        /// <summary>The size the player gave it, null for the declared one.</summary>
        public (int W, int H)? Size { get; set; }

        /// <summary>The chat tabs in this window, empty for all others.</summary>
        public List<string> Tabs { get; init; } = new();

        /// <summary>What was set in the context menu, one for each tab; null for a window left alone.</summary>
        public List<WindowLook?> Looks { get; init; } = new();

        /// <summary>What was said in this chat window since it opened.</summary>
        public List<string> Lines { get; } = new();

        /// <summary>Only the chat window of the main tab has the line to type in.</summary>
        public bool Input { get; init; } = true;

        /// <summary>The tab this window shows; null means its first.</summary>
        public string? ActiveTab { get; set; }

        /// <summary>The page of a quickbar, counted from 0.</summary>
        public int Page { get; set; }

        /// <summary>The command whose answer the info window shows, null for the first one.</summary>
        public string? Info { get; set; }

        /// <summary>The chat tab shown, 0 for all other windows.</summary>
        public int Tab => Math.Max(0, Tabs.FindIndex(t => t == ActiveTab));

        public WindowLook? Look
        {
            get => Looks.ElementAtOrDefault(Tab);
            set
            {
                while (Looks.Count <= Tab) Looks.Add(null);
                Looks[Tab] = value;
            }
        }
    }

    /// <summary>Where a closed window was, so it comes back there as in game.</summary>
    private readonly Dictionary<string, Entry> _left = new(StringComparer.OrdinalIgnoreCase);

    private readonly List<Entry> _entries = new();

    /// <summary>The entries, back to front — the last one is on top.</summary>
    public IReadOnlyList<Entry> Entries => _entries;

    public int Count => _entries.Count;

    /// <summary>
    /// In one of the twenty custom windows the client selects no tab: everything is drawn
    /// until the first click, and that tab is still there when the window opens again.
    /// </summary>
    public static bool IsCustom(string id) => id.StartsWith("custom", StringComparison.OrdinalIgnoreCase);

    public bool Contains(string id) =>
        _entries.Any(e => string.Equals(e.Id, id, StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// Put a window on the stage, or raise it when it is already there.
    /// </summary>
    /// <param name="at">
    /// Where to place it the first time. Null cascades from the top left, which is what a stack
    /// of windows opened one after another should look like.
    /// </param>
    public Entry Open(string id, Point? at = null)
    {
        if (_entries.FirstOrDefault(e =>
                string.Equals(e.Id, id, StringComparison.OrdinalIgnoreCase)) is { } there)
        {
            Raise(there);
            return there;
        }

        if (_left.TryGetValue(id, out var entry))
        {
            if (!IsCustom(id)) entry.ActiveTab = null;
        }
        else entry = new Entry { Id = id, Position = at ?? Cascade() };
        _entries.Add(entry);
        return entry;
    }

    /// <summary>Show another window in the place of an open one.</summary>
    public void Replace(Entry entry, string id)
    {
        _entries[_entries.IndexOf(entry)] = new Entry { Id = id, Position = entry.Position };
    }

    public void Close(Entry entry)
    {
        _left[entry.Id] = entry;
        _entries.Remove(entry);
    }

    public Entry? Find(string id) =>
        _entries.FirstOrDefault(e => string.Equals(e.Id, id, StringComparison.OrdinalIgnoreCase));

    /// <summary>DAoCEd's <c>CloseAllAction</c>.</summary>
    public void CloseAll()
    {
        foreach (var e in _entries) _left[e.Id] = e;
        _entries.Clear();
    }

    /// <summary>
    /// Start over with a given arrangement. Windows that are closed in it
    /// are remembered, so each opens at its place in it.
    /// </summary>
    public void Arrange(IEnumerable<ScreenLayout.Place> places)
    {
        _entries.Clear();
        _left.Clear();
        foreach (var p in places)
        {
            var entry = new Entry
            {
                Id = p.WindowId,
                Position = new Point(p.X, p.Y),
                Size = p.Size,
                Tabs = p.Tabs.ToList(),
                Looks = p.Looks?.ToList<WindowLook?>() ?? new(),
                Input = !_entries.Any(e => e.Tabs.Count > 0),
            };
            if (p.Open) _entries.Add(entry);
            else _left[p.WindowId] = entry;
        }
    }

    /// <summary>Bring one to the front. Drawing order is list order.</summary>
    public void Raise(Entry entry)
    {
        if (!_entries.Remove(entry)) return;
        _entries.Add(entry);
    }

    /// <summary>
    /// Drop entries whose window is no longer in the package — a rename, a
    /// delete, or another package altogether.
    /// </summary>
    public void Prune(Package? pkg)
    {
        if (pkg is null)
        {
            _entries.Clear();
            return;
        }

        _entries.RemoveAll(e => ClientWindows.Find(pkg, e.Id) is null && !pkg.Windows.Any(w =>
            string.Equals(w.Id, e.Id, StringComparison.OrdinalIgnoreCase)));
    }

    /// <summary>Step of the cascade, in screen pixels.</summary>
    private const int Step = 28;

    /// <summary>How far down the cascade goes before starting a new column.</summary>
    private const int Wrap = 12;

    private Point Cascade()
    {
        int n = _entries.Count % Wrap;
        int column = _entries.Count / Wrap;
        return new Point(60 + column * 220 + n * Step, 60 + n * Step);
    }
}
