namespace MooltyZap.Core.Game;

public sealed class PlayerRating
{
    public const int Start = 1000;
    public const int RankedMovieCount = 20;

    private const int MaxChange = 20;
    private const int EasiestMovie = 800;
    private const int StarStep = 300;
    private const double Spread = 400;

    private readonly HashSet<string> _seen = new(StringComparer.Ordinal);

    public int Value { get; private set; } = Start;

    public int RatedMovies => _seen.Count;

    public bool IsProvisional => RatedMovies < RankedMovieCount;

    public bool Counts(string movieId) => !_seen.Contains(movieId);

    public int ChangeFor(int stars, RoundOutcome outcome, int attempts)
    {
        var movie = EasiestMovie + (StarStep * (stars - 1));
        var expected = 1 / (1 + Math.Pow(10, (movie - Value) / Spread));
        if (outcome != RoundOutcome.Found)
        {
            return Math.Max(-Value, (int)Math.Round(-MaxChange * expected, MidpointRounding.AwayFromZero));
        }

        var success = attempts switch
        {
            1 => 1,
            2 => 0.6,
            _ => 0.3,
        };
        return Math.Max(0, (int)Math.Round(MaxChange * (success - expected), MidpointRounding.AwayFromZero));
    }

    public int? Add(string movieId, int stars, RoundOutcome outcome, int attempts)
    {
        if (!_seen.Add(movieId))
        {
            return null;
        }

        var change = ChangeFor(stars, outcome, attempts);
        Value += change;
        return change;
    }
}
