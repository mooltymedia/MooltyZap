using MooltyZap.Core.Game;

namespace MooltyZap.Tests.Game;

public sealed class PlayerRatingTests
{
    [Theory]
    [InlineData(1, RoundOutcome.Found, 1, 5)]
    [InlineData(1, RoundOutcome.Found, 3, 0)]
    [InlineData(1, RoundOutcome.Skipped, 0, -15)]
    [InlineData(1, RoundOutcome.TimedOut, 1, -15)]
    [InlineData(3, RoundOutcome.Found, 1, 18)]
    [InlineData(3, RoundOutcome.Failed, 3, -2)]
    public void Change_DependsOnTheDifficulty(int stars, RoundOutcome outcome, int attempts, int expected) =>
        Assert.Equal(expected, new PlayerRating().ChangeFor(stars, outcome, attempts));

    [Fact]
    public void Add_CountsAMovieOnlyOnce()
    {
        var rating = new PlayerRating();

        Assert.Equal(-15, rating.Add("a", 1, RoundOutcome.Failed, 3));
        Assert.False(rating.Counts("a"));
        Assert.Null(rating.Add("a", 1, RoundOutcome.Found, 1));
        Assert.Equal((985, 1, true), (rating.Value, rating.RatedMovies, rating.IsProvisional));
    }

    [Fact]
    public void Value_ReflectsTheLevelAndNotTheNumberOfMovies()
    {
        var averageAfter300 = Play(300, 0.6);
        var averageAfter3000 = Play(3000, 0.6);
        var goodAfter300 = Play(300, 0.9);

        Assert.InRange(averageAfter3000 - averageAfter300, -60, 60);
        Assert.True(goodAfter300 > averageAfter3000 + 150, $"{goodAfter300} {averageAfter3000}");
        Assert.True(Play(3000, 0) >= 0);
    }

    private static double Play(int count, double skill) => Enumerable.Range(1, 20).Average(seed =>
    {
        var random = new Random(seed);
        var rating = new PlayerRating();
        for (var index = 0; index < count; index++)
        {
            var stars = (index % 10) switch { < 5 => 1, < 8 => 2, _ => 3 };
            var isFound = random.NextDouble() < skill / Math.Sqrt(stars);
            rating.Add($"{index}", stars, isFound ? RoundOutcome.Found : RoundOutcome.Failed, isFound ? 1 : 3);
        }

        return rating.Value;
    });
}
