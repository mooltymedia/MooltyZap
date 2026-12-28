using MooltyZap.Core.Catalog;
using MooltyZap.Core.Game;
using MooltyZap.Core.Localization;

namespace MooltyZap.Tests.Game;

public sealed class CloudSizeTests(ITestOutputHelper output)
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Clouds_AreNeitherTinyNorHuge(bool isChild)
    {
        var pool = MovieCatalog.Embedded.For(MovieRegions.France, isChild);
        var rules = GameRules.For(isChild);
        var random = new Random(5);
        var counts = AppLanguages.All
            .SelectMany(language => pool.Select(movie => new GameSession([movie], pool, MovieRegions.France, language, rules, random).Current.Cloud.Words.Count))
            .Order()
            .ToList();

        output.WriteLine($"{counts[0]} {counts[counts.Count / 10]} {counts[counts.Count / 2]} {counts[counts.Count * 9 / 10]} {counts[^1]}");
        Assert.InRange(counts[0], isChild ? 7 : 12, 30);
        Assert.InRange(counts[counts.Count * 9 / 10], 1, isChild ? 11 : 18);
    }
}
