using System.Globalization;
using MooltyZap.Core.Catalog;
using MooltyZap.Core.Game;
using MooltyZap.Core.Localization;

namespace MooltyZap.Tests.Catalog;

public sealed class MovieCatalogTests
{
    private const int SharedWords = 6;

    private static readonly MovieCatalog Catalog = MovieCatalog.Embedded;

    private static readonly string[] TooAdultMovies =
    [
        "Q486239", "Q1243029", "Q181086", "Q274167", "Q165325", "Q468700", "Q210756", "Q329434",
        "Q1211174", "Q47075", "Q221075", "Q475693", "Q487181", "Q113135527", "Q3284552", "Q754474",
        "Q546900", "Q1516994", "Q67628998", "Q1130310", "Q1636502", "Q600176", "Q1544046", "Q128848",
        "Q2116986", "Q698644", "Q109135", "Q72962", "Q282781",
    ];

    public static TheoryData<string> Regions => [.. MovieRegions.Choices];

    [Fact]
    public void EveryMovie_IsCompleteInEveryLanguage() => Assert.All(Catalog.Movies, movie =>
    {
        Assert.InRange(movie.Year, 1895, 2027);
        Assert.InRange(movie.Stars, MovieCatalog.MinStars, MovieCatalog.MaxStars);
        Assert.NotEmpty(movie.Directors);
        Assert.NotEmpty(movie.Countries);
        Assert.NotEmpty(movie.Themes);
        Assert.All(AppLanguages.All, language =>
        {
            Assert.True(movie.Title.ContainsKey(language.Code), $"{movie.Id} {language.Code}");
            var title = movie.Title[language.Code];
            Assert.Equal(title.Trim(), title);
            Assert.DoesNotContain('(', title);
            Assert.InRange(TitleWords.Split(title, CultureInfo.GetCultureInfo(language.CultureName)).Count, 1, 15);
        });
    });

    [Fact]
    public void EveryShortTitle_IsMadeOfWordsOfTheTitle() => Assert.All(Catalog.Movies, movie =>
        Assert.All(movie.ShortTitles, item =>
        {
            var culture = CultureInfo.GetCultureInfo(AppLanguages.FromCode(item.Key).CultureName);
            var words = TitleWords.Split(movie.Title[item.Key], culture);

            Assert.NotEmpty(item.Value);
            Assert.All(item.Value, title => Assert.True(TitleWords.Contains(words, TitleWords.Split(title, culture)), $"{movie.Id} {title}"));
        }));

    [Fact]
    public void TooAdultMovies_StayOut() => Assert.All(TooAdultMovies, id => Assert.Null(Catalog.Find(id)));

    [Fact]
    public void Decoys_NeverComeFromTheSameSaga()
    {
        var pool = Catalog.For(MovieRegions.World);
        var random = new Random(4);

        Assert.All(pool.Where(movie => movie.Saga is not null), movie => Assert.All(Enumerable.Range(0, 30), _ =>
            Assert.DoesNotContain(DecoyPicker.Pick(movie, pool, GameRules.CloudSizeFor(3), TestMovies.French, random), movie.IsFromTheSameSagaAs)));
    }

    [Theory]
    [MemberData(nameof(Regions))]
    public void EveryRegion_HasEnoughMovies(string region)
    {
        var movies = Catalog.For(region);

        Assert.True(movies.Count >= 250, $"{movies.Count}");
        Assert.All([(1, 100), (2, 60), (3, 20)], rule =>
            Assert.True(movies.Count(movie => movie.StarsIn(region) == rule.Item1) >= rule.Item2, $"{rule}"));
    }

    [Theory]
    [MemberData(nameof(Regions))]
    public void EveryMovie_CanBePlayedInEveryLanguage(string region)
    {
        var random = new Random(28);
        var pool = Catalog.For(region);

        Assert.All(AppLanguages.All, language => Assert.All(pool, movie =>
        {
            var game = new GameSession([movie], pool, region, language, GameRules.Standard, random);
            var cloud = game.Current.Cloud;

            var size = GameRules.CloudSizeFor(movie.StarsIn(region));
            Assert.InRange(cloud.Words.Count, size.MinWords - SharedWords, size.MaxWordsFor(cloud.Answer.Count));
            Assert.True(game.Current.TryAnswer(Answers.Select(cloud)));
            Assert.Equal(movie.StarsIn(region) * 100, game.Complete().Points);
        }));
    }

    [Theory]
    [InlineData("fr", "FR")]
    [InlineData("en", "US")]
    [InlineData("de", "WORLD")]
    [InlineData(null, "WORLD")]
    public void FromLanguage_FindsTheChoice(string? language, string expected) =>
        Assert.Equal(expected, MovieRegions.FromLanguage(language));

    [Theory]
    [InlineData("WORLD", 289)]
    [InlineData("FR", 388)]
    [InlineData("US", 407)]
    public void EachChoice_HasItsMovies(string region, int expected) => Assert.Equal(expected, Catalog.For(region).Count);

    [Fact]
    public void EveryMovie_BelongsToAChoice() =>
        Assert.Equal(["FR", "GB", "US", "WORLD"], Catalog.Movies.Select(movie => movie.Region).Distinct().Order(StringComparer.Ordinal));

    [Fact]
    public void StarsIn_AWorldMovieIsEasierAtHome()
    {
        var movie = TestMovies.Create("a", "Un film", stars: 2, country: "BE");

        Assert.Equal(1, movie.StarsIn(MovieRegions.French));
        Assert.Equal(2, movie.StarsIn(MovieRegions.English));
        Assert.Equal(2, movie.StarsIn(MovieRegions.World));
    }
}
