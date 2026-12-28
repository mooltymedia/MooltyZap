using MooltyZap.Core.Game;

namespace MooltyZap.Tests.Game;

public sealed class GameRulesTests
{
    [Theory]
    [InlineData(1, 3, 0, 30, 150)]
    [InlineData(1, 3, 0, 0, 100)]
    [InlineData(1, 2, 0, 0, 60)]
    [InlineData(1, 1, 0, 0, 30)]
    [InlineData(2, 3, 0, 15, 250)]
    [InlineData(3, 3, 2, 0, 360)]
    [InlineData(3, 3, 10, 30, 900)]
    [InlineData(3, 3, 25, 30, 900)]
    [InlineData(1, 2, 1, 7, 75)]
    public void Gain_RewardsDifficultySpeedAttemptsAndTheStreak(int stars, int attemptsLeft, int streak, int secondsLeft, int expected) =>
        Assert.Equal(expected, GameRules.Standard.Gain(stars, attemptsLeft, streak, secondsLeft).Total);

    [Fact]
    public void Child_HasNoTimeLimitNoSpeedBonusAndASmallerCloud()
    {
        var rules = GameRules.For(isChild: true);

        Assert.Null(rules.TimeLimit);
        Assert.Equal(200, rules.Gain(2, 3, 0, 30).Total);
        Assert.True(rules.CloudSizeFor(3).MaxWords < GameRules.Standard.CloudSizeFor(1).MinWords);
    }

    [Fact]
    public void StarPlan_SparesBeginnersThenGetsHarder()
    {
        Assert.DoesNotContain(3, GameRules.StarPlan(2));
        Assert.Equal([1, 1, 1, 1, 1, 2, 2, 2, 3, 3], GameRules.StarPlan(3));
        Assert.All([0, 3], games => Assert.Equal(GameRules.Standard.MovieCount, GameRules.StarPlan(games).Count));
    }
}
