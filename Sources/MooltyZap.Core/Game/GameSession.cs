using MooltyZap.Core.Catalog;
using MooltyZap.Core.Localization;

namespace MooltyZap.Core.Game;

public sealed class GameSession
{
    private readonly IReadOnlyList<Movie> _movies;
    private readonly IReadOnlyList<Movie> _pool;
    private readonly string _region;
    private readonly AppLanguage _language;
    private readonly Random _random;
    private readonly List<RoundResult> _results = [];

    public GameSession(
        IReadOnlyList<Movie> movies,
        IReadOnlyList<Movie> pool,
        string region,
        AppLanguage language,
        GameRules rules,
        Random random)
    {
        ArgumentNullException.ThrowIfNull(movies);
        ArgumentOutOfRangeException.ThrowIfZero(movies.Count);

        _movies = movies;
        _pool = pool;
        _region = region;
        _language = language;
        _random = random;
        Rules = rules;
        Current = CreateRound();
    }

    public GameRules Rules { get; }

    public GameRound Current { get; private set; }

    public int MovieCount => _movies.Count;

    public int Score => _results.Sum(result => result.Points);

    public int Streak { get; private set; }

    public IReadOnlyList<RoundResult> Results => _results;

    public bool IsOver => _results.Count == _movies.Count;

    public RoundResult Complete()
    {
        var result = Current.Result ?? throw new InvalidOperationException("The current round is not over.");

        if (_results.Count > 0 && _results[^1].Position == result.Position)
        {
            throw new InvalidOperationException("The current round is already recorded.");
        }

        _results.Add(result);
        Streak = result.Outcome == RoundOutcome.Found ? Streak + 1 : 0;
        return result;
    }

    public bool MoveNext()
    {
        if (_results.Count < Current.Position)
        {
            throw new InvalidOperationException("The current round is not recorded yet.");
        }

        if (IsOver)
        {
            return false;
        }

        Current = CreateRound();
        return true;
    }

    private GameRound CreateRound()
    {
        var movie = _movies[_results.Count];
        var stars = movie.StarsIn(_region);
        var decoys = DecoyPicker.Pick(movie, _pool, Rules.DecoyCount(stars), _language, _random);
        var cloud = WordCloud.For(movie, decoys, _language, _random);

        return new GameRound(movie, _results.Count + 1, stars, cloud, Rules, Streak, Score);
    }
}
