using MooltyZap.Core.Catalog;
using MooltyZap.Core.Game;
using MooltyZap.Core.Localization;

namespace MooltyZap.Tests.Game;

public sealed class CloudSizeTests(ITestOutputHelper output)
{
    [Fact]
    public void Clouds_AreNeitherTinyNorHuge()
    {
        var pool = MovieCatalog.Embedded.For(MovieRegions.French);
        var random = new Random(5);
        var counts = AppLanguages.All
            .SelectMany(language => pool.Select(movie => new GameSession([movie], pool, MovieRegions.French, language, GameRules.Standard, random).Current.Cloud.Words.Count))
            .Order()
            .ToList();

        output.WriteLine($"{counts[0]} {counts[counts.Count / 10]} {counts[counts.Count / 2]} {counts[counts.Count * 9 / 10]} {counts[^1]}");
        Assert.InRange(counts[0], 10, 30);
        Assert.InRange(counts[counts.Count * 9 / 10], 1, 20);
    }
}
