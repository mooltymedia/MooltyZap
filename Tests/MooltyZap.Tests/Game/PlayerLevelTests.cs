using MooltyZap.Core.Game;

namespace MooltyZap.Tests.Game;

public sealed class PlayerLevelTests
{
    [Theory]
    [InlineData(0, 1, 1050)]
    [InlineData(1000, 1, 50)]
    [InlineData(1050, 2, 150)]
    [InlineData(1199, 2, 1)]
    [InlineData(1200, 3, 200)]
    [InlineData(1400, 4, 200)]
    [InlineData(1600, 5, null)]
    [InlineData(2000, 5, null)]
    public void From_FindsTheLevelAndWhatIsMissing(int rating, int rank, int? missing)
    {
        var level = PlayerLevel.From(rating);

        Assert.Equal((rank, missing), (level.Rank, level.Missing));
        Assert.InRange(level.Progress, 0, 1);
    }
}
