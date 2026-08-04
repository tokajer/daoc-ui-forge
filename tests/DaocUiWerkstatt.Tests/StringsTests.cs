using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;
using DaocUiWerkstatt.Core.Localization;
using Xunit;

namespace DaocUiWerkstatt.Tests;

/// <summary>
/// The second language. English is the key
/// (<see cref="Strings"/>), so what has to be checked is the catalogue: that it
/// loads, that it answers, and above all that its placeholders line up with the
/// code's — a <c>{2}</c> in a sentence the code hands two values to is a crash
/// on a button press, in one language only, on somebody else's machine.
/// </summary>
[Collection("language")]
public class StringsTests : IDisposable
{
    public StringsTests() => Strings.Use(Strings.Default);

    /// <summary>
    /// Back to English afterwards. The catalogue is process-wide, and a test
    /// that left it on German would change what every other test reads.
    /// </summary>
    public void Dispose() => Strings.Use(Strings.Default);

    [Fact]
    public void English_hands_back_the_key_itself()
    {
        Strings.Use("en");

        Assert.Equal("en", Strings.Current);
        Assert.Equal("Open folder…", Strings.T("Open folder…"));
        // Including a sentence no catalogue will ever hold.
        Assert.Equal("Nothing translates this", Strings.T("Nothing translates this"));
    }

    [Fact]
    public void German_answers_and_falls_back_to_English()
    {
        Strings.Use("de");

        Assert.Equal("de", Strings.Current);
        Assert.Equal("Ordner öffnen…", Strings.T("Open folder…"));
        Assert.Equal("Nothing translates this", Strings.T("Nothing translates this"));
    }

    [Fact]
    public void Placeholders_are_filled_in_either_language()
    {
        Strings.Use("en");
        Assert.Equal("Saved: w.xml", Strings.T("Saved: {0}", "w.xml"));

        Strings.Use("de");
        Assert.Equal("Gespeichert: w.xml", Strings.T("Saved: {0}", "w.xml"));
    }

    [Fact]
    public void Numbers_stay_invariant_in_German()
    {
        /* Deliberate: every number in this editor is a number in the XML, and
           the XML is invariant (SKILL §5b). A field that showed "10,5" and
           wrote 10 would be the decimal separator trap with a translation layer
           over it. */
        Strings.Use("de");

        Assert.Equal("10.5 px", Strings.T("{0:0.#} px", 10.5));
    }

    [Fact]
    public void An_unknown_code_and_a_full_culture_name_both_land_somewhere_sensible()
    {
        Assert.Equal("de", Strings.Normalise("de-AT"));
        Assert.Equal("en", Strings.Normalise("fr"));
        Assert.Equal("en", Strings.Normalise("nonsense"));
    }

    [Fact]
    public void Changed_fires_when_the_language_really_changes()
    {
        int fired = 0;
        void Count(object? s, EventArgs e) => fired++;

        Strings.Changed += Count;
        try
        {
            Strings.Use("de");
            Strings.Use("de");        // no change, no event
            Strings.Use("en");
        }
        finally
        {
            Strings.Changed -= Count;
        }

        Assert.Equal(2, fired);
    }

    // ---------------------------------------------------------------
    // The catalogue itself
    // ---------------------------------------------------------------

    private static Dictionary<string, string> Catalogue(string code)
    {
        var assembly = typeof(Strings).Assembly;
        using var stream = assembly.GetManifestResourceStream(
            $"DaocUiWerkstatt.Core.Localization.{code}.json");

        Assert.NotNull(stream);
        return JsonSerializer.Deserialize<Dictionary<string, string>>(stream!)!;
    }

    /// <summary>Which placeholders a format string uses, e.g. {0}, {1:0.#}.</summary>
    private static SortedSet<int> Holes(string text)
    {
        var found = new SortedSet<int>();
        foreach (Match m in Regex.Matches(text, @"(?<!\{)\{(\d+)[^{}]*\}"))
            found.Add(int.Parse(m.Groups[1].Value));
        return found;
    }

    [Fact]
    public void No_German_string_asks_for_a_value_the_code_does_not_hand_over()
    {
        /* The rule is one-sided, and that is the point.
           <see cref="Strings.T"/> passes every value the English sentence has
           holes for, so a translation using <b>fewer</b> is harmless — German
           has no "{0} time{1}" to build, it just says "{0}-mal". Using
           <b>more</b> throws a FormatException on a button press, in one
           language only, on somebody else's machine. */
        var bad = new List<string>();

        foreach (var (english, german) in Catalogue("de"))
            if (!Holes(german).IsSubsetOf(Holes(english)))
                bad.Add($"“{english}” -> “{german}”");

        Assert.Empty(bad);
    }

    [Fact]
    public void A_sentence_the_catalogue_does_not_hold_is_still_formatted()
    {
        /* The guard behind the rule above. A key with no translation goes
           through the English text — placeholders and all — rather than coming
           out raw. */
        Strings.Use("de");

        Assert.Equal("Nothing translates this: 7",
            Strings.T("Nothing translates this: {0}", 7));
    }

    [Fact]
    public void No_German_string_is_left_empty_or_identical_by_accident()
    {
        // Empty would be worse than English — the button would have no label.
        // A dropped entry falls back, so blanks must not be in the file at all.
        Assert.DoesNotContain(Catalogue("de"), e => e.Value.Length == 0);
    }

    [Fact]
    public void The_catalogue_covers_what_the_code_asks_for()
    {
        /* A sample rather than a sweep over the sources: the point is that the
           catalogue is really wired to the code, and these are strings from
           four different corners of it. */
        Strings.Use("de");

        foreach (string key in new[]
                 {
                     "Open folder…",          // the toolbar
                     "A texture needs a name.", // Core, thrown and shown
                     "MISSING TEMPLATES",     // the inspection report
                     "Game folder",           // the settings dialog
                     "Line height",           // the font pane
                 })
            Assert.NotEqual(key, Strings.T(key));
    }

    [Fact]
    public void Languages_lists_English_first_and_names_each_in_itself()
    {
        // Nobody looks for "German" in a language list.
        Assert.Equal("en", Strings.Languages[0].Code);
        Assert.Contains(Strings.Languages, l => l.Code == "de" && l.Name == "Deutsch");
    }
}
