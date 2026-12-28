using MooltyZap.Core.Catalog;
using MooltyZap.Core.Game;

namespace MooltyZap.Tests.Game;

public sealed class GameSessionTests
{
    private readonly List<Movie> _movies = TestMovies.CreateMany(4, 1);

    [Fact]
    public void Streak_AddsUpAndRestartsAfterASkip()
    {
        var game = Create(GameRules.Standard);

        Assert.Equal(100, Find(game));
        game.MoveNext();
        Assert.Equal(110, Find(game));
        game.MoveNext();
        game.Current.Skip();
        Assert.Equal(0, game.Complete().Points);
        game.MoveNext();
        Assert.Equal(100, Find(game));

        Assert.True(game.IsOver);
        Assert.False(game.MoveNext());
        Assert.Equal(310, game.Score);
        Assert.Equal(1, game.Streak);
    }

    [Fact]
    public void TryAnswer_ThreeMistakesEndTheRoundWithoutPoints()
    {
        var round = Create(GameRules.Standard).Current;

        Assert.False(round.TryAnswer([]));
        Assert.Equal(3, round.AttemptsLeft);

        Assert.False(round.TryAnswer([0]));
        Assert.Equal(60, round.PossibleGain(0).Total);
        Assert.False(round.TryAnswer([0]));
        Assert.Null(round.Result);
        Assert.False(round.TryAnswer([0]));

        Assert.Equal((RoundOutcome.Failed, 3, 0), (round.Result!.Outcome, round.Result.Attempts, round.Result.Points));
        Assert.Throws<InvalidOperationException>(() => round.TryAnswer([0]));
        Assert.Throws<InvalidOperationException>(round.Skip);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Score_NeverGoesDown(bool isChild)
    {
        var game = Create(GameRules.For(isChild));
        Find(game);
        game.MoveNext();
        game.Current.TimeOut();
        Assert.Equal(0, game.Complete().Points);
        game.MoveNext();
        game.Current.Skip();

        Assert.Equal(0, game.Complete().Points);
        Assert.Equal(100, game.Score);
        Assert.Equal(0, game.Streak);
    }

    [Fact]
    public void Complete_RefusesAnOpenRoundAndADoubleRecord()
    {
        var game = Create(GameRules.Standard);

        Assert.Throws<InvalidOperationException>(game.Complete);
        Assert.Throws<InvalidOperationException>(() => game.MoveNext());
        game.Current.Skip();
        game.Complete();
        Assert.Throws<InvalidOperationException>(game.Complete);
    }

    private static int Find(GameSession game)
    {
        Assert.True(game.Current.TryAnswer(Answers.Select(game.Current.Cloud)));
        return game.Complete().Points;
    }

    private GameSession Create(GameRules rules) =>
        new(_movies, _movies, MovieRegions.World, TestMovies.French, rules, new Random(7));
}
