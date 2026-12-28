using MooltyZap.Core.Game;

namespace MooltyZap.Tests.Game;

public sealed class GameRulesTests
{
    [Theory]
    [InlineData(1, 3, 0, 3)]
    [InlineData(1, 3, 4, 7)]
    [InlineData(1, 2, 4, 2)]
    [InlineData(1, 1, 4, 1)]
    [InlineData(2, 3, 0, 6)]
    [InlineData(2, 2, 0, 4)]
    [InlineData(3, 3, 2, 11)]
    [InlineData(3, 1, 2, 3)]
    public void Gain_RewardsStarsAndTheStreakAtTheFirstAttempt(int stars, int attemptsLeft, int streak, int expected) =>
        Assert.Equal(expected, GameRules.Standard.Gain(stars, attemptsLeft, streak));

    [Fact]
    public void Child_HasNoTimeLimitNoPenaltyAndOneDecoy()
    {
        var rules = GameRules.For(isChild: true);

        Assert.Null(rules.TimeLimit);
        Assert.Equal(0, rules.Penalty);
        Assert.Equal(1, rules.DecoyCount(3));
        Assert.Equal(3, GameRules.Standard.DecoyCount(3));
    }

    [Fact]
    public void StarPlan_SparesBeginnersThenGetsHarder()
    {
        Assert.DoesNotContain(3, GameRules.StarPlan(2));
        Assert.Equal([1, 1, 1, 1, 1, 2, 2, 2, 3, 3], GameRules.StarPlan(3));
        Assert.All([0, 3], games => Assert.Equal(GameRules.Standard.MovieCount, GameRules.StarPlan(games).Count));
    }
}
