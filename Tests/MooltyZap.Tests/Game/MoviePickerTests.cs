using MooltyZap.Core.Catalog;
using MooltyZap.Core.Game;

namespace MooltyZap.Tests.Game;

public sealed class MoviePickerTests
{
    private static readonly Dictionary<string, DateTimeOffset> NothingPlayed = [];
    private static readonly DateTimeOffset Day = new(2026, 12, 28, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Pick_FollowsTheStarPlanFromEasyToHard()
    {
        List<Movie> pool = [.. TestMovies.CreateMany(9, 1), .. TestMovies.CreateMany(9, 2), .. TestMovies.CreateMany(9, 3)];

        var movies = MoviePicker.Pick(pool, MovieRegions.French, GameRules.StarPlan(5), NothingPlayed, new Random(1));

        Assert.Equal([1, 1, 1, 1, 1, 2, 2, 2, 3, 3], movies.Select(movie => movie.Stars));
        Assert.Equal(10, movies.Distinct().Count());
    }

    [Fact]
    public void Pick_ReturnsAPlayedMovieOnlyAfterAllTheOthers()
    {
        var pool = TestMovies.CreateMany(3, 1);
        var played = new Dictionary<string, DateTimeOffset> { [pool[0].Id] = Day.AddDays(-9), [pool[1].Id] = Day };

        for (var seed = 0; seed < 20; seed++)
        {
            var movies = MoviePicker.Pick(pool, MovieRegions.World, [1, 1], played, new Random(seed));

            Assert.Equal([pool[2].Id, pool[0].Id], movies.Select(movie => movie.Id));
        }
    }

    [Fact]
    public void Pick_WhenThePoolIsTooSmall_ReturnsWhatExists() =>
        Assert.Equal(4, MoviePicker.Pick(TestMovies.CreateMany(4, 1), MovieRegions.World, GameRules.StarPlan(5), NothingPlayed, new Random(1)).Count);
}
