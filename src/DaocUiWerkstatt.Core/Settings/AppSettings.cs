using System.Text.Json;
using System.Text.Json.Serialization;

namespace DaocUiWerkstatt.Core.Settings;

/// <summary>
/// What the editor remembers between runs. DAoCEd's <c>Settings</c> plus its
/// <c>SettingsDialog</c>; the HTML original has no counterpart, because a page
/// that is opened from a file has nowhere to keep anything.
///
/// <para><b>Only settings that do something.</b> DAoCEd's dialog has four tabs,
/// and half of "Saving" describes how it rewrites a file: indentation, tabs
/// against spaces, blank lines between elements, the encoding. This port does
/// not rewrite files — an untouched file comes back out byte for byte, the
/// indentation step is read off the document it goes into
/// (<see cref="Editing.XmlEdit.IndentUnitOf"/>) and the encoding off the bytes
/// (<see cref="Ingest.PackageLoader.XmlEncodingOf"/>). Offering those four as
/// knobs would promise a reformatting that deliberately does not happen. The
/// tag line survives, because a file this editor <i>creates</i> is a real case
/// since <see cref="Editing.PackageEditor.CreateWindow"/>.</para>
///
/// <para>Its <c>PreviewSize</c> goes the same way: DAoCEd draws into a fixed
/// game screen, while here a window is drawn at its own size and the stage is
/// the viewport.</para>
///
/// <para>Colours are stored as text (<c>#rrggbb</c> or <c>#aarrggbb</c>), which
/// is what they are in DAoCEd's <c>settings.ini</c> too. Core does not parse
/// them: it has no colour type the interface shares, and a value it cannot read
/// has to fall back to the default rather than fail to load the file.</para>
/// </summary>
public sealed class AppSettings
{
    // --- Program ------------------------------------------------------

    /// <summary>
    /// Where the file pickers start. DAoCEd's <c>CustomDir</c> — the
    /// <c>ui/custom</c> folder of the game installation, in practice.
    /// </summary>
    public string? PackageFolder { get; set; }

    /// <summary>DAoCEd's "Auto-load Most Recent Project at Startup".</summary>
    public bool ReopenLastPackage { get; set; } = true;

    /// <summary>The package last opened, folder or ZIP.</summary>
    public string? LastPackage { get; set; }

    /// <summary>
    /// The game installation — DAoCEd's <c>GameDir</c>, which it keeps in order
    /// to start the client.
    ///
    /// <para>Here it is what makes a package's Atlantis textures draw:
    /// <c>atlantis/emoticons.tga</c> is a correct reference to a file the game
    /// has and the package does not (SKILL §4), and without this setting those
    /// elements can only ever be hatched. The folder is <b>indexed, not
    /// loaded</b>, and it never becomes part of the package on export — see
    /// <see cref="Ingest.GameFolder"/>.</para>
    ///
    /// <para>It stayed out of this dialog until the loading existed, on the
    /// grounds that a setting which does nothing is worse than no setting.</para>
    /// </summary>
    public string? GameFolder { get; set; }

    /// <summary>
    /// The interface language: a two-letter code
    /// (<see cref="Localization.Strings.Languages"/>), or null for whatever the
    /// system says. English is the project's own language and the fallback for
    /// anything a catalogue does not answer.
    /// </summary>
    public string? Language { get; set; }

    // --- Preview ------------------------------------------------------

    /// <summary>
    /// The stage behind the window. Null keeps the gradient of the original's
    /// stylesheet, which is what the preview has always looked like; a value
    /// replaces it with that flat colour (DAoCEd's <c>ColorBg</c>).
    /// </summary>
    public string? StageColor { get; set; }

    /// <summary>
    /// An image behind the window — DAoCEd's <c>BackgroundImage</c>. Without
    /// one the "game backdrop" is the painted stand-in the original uses, which
    /// says roughly "sky, grass, ground" and no more.
    /// </summary>
    public string? BackdropImage { get; set; }

    /// <summary>The marker around the selected element (<c>ColorSelect</c>).</summary>
    public string SelectionColor { get; set; } = DefaultSelectionColor;

    public const string DefaultSelectionColor = "#ff503c";

    // --- The stage bar, as it was left -------------------------------

    public int Zoom { get; set; } = 100;

    public bool ShowGrid { get; set; } = true;

    public bool ShowBackdrop { get; set; }

    public bool ShowSampleData { get; set; } = true;

    public bool MarkMissing { get; set; } = true;

    public bool ShowZones { get; set; }

    // --- The panes, as they were left ---------------------------------

    /// <summary>
    /// Width of the list on the left. Both panes are draggable, and a width
    /// that resets on every start is a width nobody drags twice. Not in the
    /// settings dialog: it is set by dragging, not by typing.
    /// </summary>
    public int ListPaneWidth { get; set; } = 270;

    /// <summary>Width of the properties pane on the right.</summary>
    public int InspectorPaneWidth { get; set; } = 280;

    // --- Saving and editing -------------------------------------------

    /// <summary>
    /// A comment put at the top of a file this editor creates. DAoCEd writes
    /// one into every file it saves; here only created files can carry it,
    /// since the rest keep their own bytes.
    /// </summary>
    public string? TagLine { get; set; }

    /// <summary>DAoCEd's "Warn before deleting nodes".</summary>
    public bool WarnBeforeDeleting { get; set; } = true;

    /// <summary>
    /// Folder names a package is loaded without
    /// (<see cref="Ingest.PackageLoader.DefaultSkippedFolders"/>). Empty loads
    /// everything; dot-prefixed folders are left out regardless, because that
    /// one is the format's rule and not a preference
    /// (<see cref="Ingest.PackageLoader.IsPackageFile"/>).
    ///
    /// <para>A setting rather than a rule in the loader for the reason given
    /// there: "node_modules" is one ecosystem's name for its dependency store,
    /// and a list of such names is a thing a user should be able to see and
    /// change. It takes effect the next time a package is loaded.</para>
    /// </summary>
    public List<string> SkipFolders { get; set; } =
        new(Ingest.PackageLoader.DefaultSkippedFolders);

    // -----------------------------------------------------------------
    // Where it lives
    // -----------------------------------------------------------------

    private static readonly JsonSerializerOptions Format = new()
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    /// <summary>
    /// The settings file: under the user's application data, which is
    /// <c>~/.config</c> on Linux and <c>%APPDATA%</c> on Windows. Not beside
    /// the executable, the way DAoCEd's <c>settings.ini</c> is — an installed
    /// program has no business writing into its own folder, and an AppImage
    /// cannot.
    /// </summary>
    public static string DefaultPath => System.IO.Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData,
            Environment.SpecialFolderOption.DoNotVerify),
        "daoc-ui-forge", "settings.json");

    /// <summary>
    /// Read the settings, or hand back the defaults.
    ///
    /// <para>A file that is missing, unreadable or damaged gives the defaults
    /// rather than an error: settings are a convenience, and refusing to start
    /// over one is out of proportion. The damaged file is left where it is, so
    /// it can still be looked at.</para>
    /// </summary>
    public static AppSettings Load(string? path = null)
    {
        path ??= DefaultPath;
        try
        {
            if (!File.Exists(path)) return new AppSettings();
            return JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(path), Format)
                   ?? new AppSettings();
        }
        catch (Exception e) when (e is IOException or JsonException or UnauthorizedAccessException)
        {
            return new AppSettings();
        }
    }

    /// <summary>Write the settings. Returns whether it worked.</summary>
    public bool Save(string? path = null)
    {
        path ??= DefaultPath;
        try
        {
            string? folder = System.IO.Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(folder)) Directory.CreateDirectory(folder);

            File.WriteAllText(path, JsonSerializer.Serialize(this, Format));
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    /// <summary>
    /// A copy, so a dialog can be cancelled without having changed anything.
    /// The list is copied with it: a shallow clone shares it, and a Cancel that
    /// leaves an edited list behind is the one way this could still leak.
    /// </summary>
    public AppSettings Copy()
    {
        var copy = (AppSettings)MemberwiseClone();
        copy.SkipFolders = new List<string>(SkipFolders);
        return copy;
    }
}
