using System.Collections;
using System.Globalization;
using System.Resources;
using System.Text.RegularExpressions;
using FocusApp.Localization;
using FocusApp.Tests.TestSupport;

namespace FocusApp.Tests.Localization;

public class StringsTests
{
    static readonly ResourceManager Rm =
        new("FocusApp.Resources.Strings.AppResources", typeof(Strings).Assembly);

    static Dictionary<string, string> Entries(CultureInfo culture) =>
        Rm.GetResourceSet(culture, createIfNotExists: true, tryParents: false)!
            .Cast<DictionaryEntry>()
            .ToDictionary(e => (string)e.Key, e => (string)e.Value!);

    static IEnumerable<string> Placeholders(string text) =>
        Regex.Matches(text, @"\{(\d+)[^}]*\}").Select(m => m.Groups[1].Value).Distinct().Order();

    [Fact]
    public void Get_ReturnsEnglish_ForNonCzechCulture()
    {
        using var _ = new CultureScope("de-DE");

        Assert.Equal("Other", Strings.Get("CatOther"));
    }

    [Fact]
    public void Get_ReturnsCzech_ForCzechCulture()
    {
        using var _ = new CultureScope("cs-CZ");

        Assert.Equal("Ostatní", Strings.Get("CatOther"));
    }

    [Fact]
    public void Get_ReturnsKey_WhenKeyIsMissing()
    {
        Assert.Equal("NoSuchKey", Strings.Get("NoSuchKey"));
    }

    [Fact]
    public void Get_WithArguments_FormatsTheString()
    {
        using var _ = new CultureScope(CultureInfo.InvariantCulture);

        Assert.Equal("Remaining today: 12 min", Strings.Get("RemainingToday", 12));
    }

    [Fact]
    public void Get_WithArguments_ForMissingKey_ReturnsKey()
    {
        Assert.Equal("NoSuchKey", Strings.Get("NoSuchKey", 1, 2));
    }

    [Fact]
    public void CzechTranslation_HasExactlyTheEnglishKeys()
    {
        var en = Entries(CultureInfo.InvariantCulture).Keys.Order();
        var cs = Entries(CultureInfo.GetCultureInfo("cs")).Keys.Order();

        Assert.Equal(en, cs);
    }

    [Fact]
    public void CzechTranslation_UsesTheSamePlaceholders()
    {
        var en = Entries(CultureInfo.InvariantCulture);
        var cs = Entries(CultureInfo.GetCultureInfo("cs"));

        foreach (var (key, text) in en)
            Assert.True(Placeholders(text).SequenceEqual(Placeholders(cs[key])),
                $"Placeholders of '{key}' differ: \"{text}\" vs \"{cs[key]}\"");
    }

    [Fact]
    public void NoTranslation_IsEmpty()
    {
        foreach (var culture in new[] { CultureInfo.InvariantCulture, CultureInfo.GetCultureInfo("cs") })
            foreach (var (key, text) in Entries(culture))
                Assert.False(string.IsNullOrWhiteSpace(text), $"'{key}' is empty in '{culture.Name}'");
    }
}
