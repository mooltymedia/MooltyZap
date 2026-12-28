using MooltyZap.Core.Catalog;
using MooltyZap.Core.Localization;

namespace MooltyZap.Tests;

internal static class TestMovies
{
    public static AppLanguage French { get; } = AppLanguages.FromCode(AppLanguages.French);

    public static Movie Create(
        string id,
        string title,
        int stars = 1,
        string region = MovieRegions.World,
        int year = 2000,
        bool isForChildren = false,
        string director = "Quelqu'un",
        string country = "US") => new()
        {
            Id = id,
            Title = new LocalizedText { [AppLanguages.French] = title, [AppLanguages.English] = title },
            Year = year,
            Directors = [director],
            Countries = [country],
            Region = region,
            Stars = stars,
            Themes = isForChildren ? [Movie.ChildTheme] : ["action"],
        };

    public static List<Movie> CreateMany(int count, int stars, string prefix = "Film") =>
        [.. Enumerable.Range(1, count).Select(index => Create($"{prefix}-{stars}-{index}", $"{prefix} {stars} {index}", stars))];
}
