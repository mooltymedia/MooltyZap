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

        Assert.Equal(3, Find(game));
        game.MoveNext();
        Assert.Equal(4, Find(game));
        game.MoveNext();
        game.Current.Skip();
        Assert.Equal(-1, game.Complete().Points);
        game.MoveNext();
        Assert.Equal(3, Find(game));

        Assert.True(game.IsOver);
        Assert.False(game.MoveNext());
        Assert.Equal(9, game.Score);
        Assert.Equal(1, game.Streak);
    }

    [Fact]
    public void TryAnswer_ThreeMistakesEndTheRoundWithoutLosingPoints()
    {
        var round = Create(GameRules.Standard).Current;

        Assert.False(round.TryAnswer([]));
        Assert.Equal(3, round.AttemptsLeft);

        Assert.False(round.TryAnswer([0]));
        Assert.Equal(2, round.PossibleGain);
        Assert.False(round.TryAnswer([0]));
        Assert.Null(round.Result);
        Assert.False(round.TryAnswer([0]));

        Assert.Equal((RoundOutcome.Failed, 3, 0), (round.Result!.Outcome, round.Result.Attempts, round.Result.Points));
        Assert.Throws<InvalidOperationException>(() => round.TryAnswer([0]));
        Assert.Throws<InvalidOperationException>(round.Skip);
    }

    [Fact]
    public void Score_NeverGoesBelowZero()
    {
        var game = Create(GameRules.Standard);
        game.Current.TimeOut();

        Assert.Equal(0, game.Complete().Points);
        Assert.Equal(0, game.Score);
    }

    [Fact]
    public void Child_LosesNothingWhenSkipping()
    {
        var game = Create(GameRules.Child);
        Find(game);
        game.MoveNext();
        game.Current.Skip();

        Assert.Equal(0, game.Complete().Points);
        Assert.Equal(3, game.Score);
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
