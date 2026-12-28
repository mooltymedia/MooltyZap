using MooltyZap.Core.Catalog;

namespace MooltyZap.Core.Game;

public sealed record RoundResult(Movie Movie, int Position, int Stars, RoundOutcome Outcome, int Attempts, RoundGain Gain)
{
    public int Points => Gain.Total;
}
