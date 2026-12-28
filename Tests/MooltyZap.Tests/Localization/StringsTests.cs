using System.Collections;
using System.Globalization;
using System.Text.RegularExpressions;
using MooltyZap.Core.Catalog;
using MooltyZap.Core.Localization;

namespace MooltyZap.Tests.Localization;

public sealed partial class StringsTests
{
    public static TheoryData<string> OtherLanguages => [.. AppLanguages.All.Skip(1).Select(language => language.Code)];

    [Theory]
    [MemberData(nameof(OtherLanguages))]
    public void EveryLanguage_HasTheSameTextsAndPlaceholders(string language)
    {
        var french = Read(CultureInfo.InvariantCulture);
        var other = Read(CultureInfo.GetCultureInfo(language));

        Assert.Equal(french.Keys.Order(), other.Keys.Order());
        Assert.All(french, text => Assert.Equal(FindPlaceholders(text.Value), FindPlaceholders(other[text.Key])));
    }

    [Fact]
    public void EveryRegion_HasAName()
    {
        var names = MovieRegions.Choices.Select(TextFormat.Region).ToList();

        Assert.All(names, name => Assert.False(string.IsNullOrWhiteSpace(name)));
        Assert.Equal(names.Count, names.Distinct().Count());
    }

    private static Dictionary<string, string> Read(CultureInfo culture) =>
        Strings.ResourceManager.GetResourceSet(culture, createIfNotExists: true, tryParents: false)!
            .Cast<DictionaryEntry>()
            .ToDictionary(entry => (string)entry.Key, entry => (string)entry.Value!);

    private static List<string> FindPlaceholders(string text) =>
        [.. Placeholder().Matches(text).Select(match => match.Value).Order()];

    [GeneratedRegex(@"\{\d\}")]
    private static partial Regex Placeholder();
}
