using MooltyZap.Core.Game;

namespace MooltyZap.Core.Stats;

public sealed record ProfileStats(
    int FinishedGames,
    int PlayedMovies,
    int FoundMovies,
    int FailedMovies,
    int SkippedMovies,
    int TotalPoints,
    int BestGame,
    int CurrentStreak,
    int BestStreak,
    PlayerRating? Rating)
{
    public int SuccessPercent => PlayedMovies == 0 ? 0 : (int)Math.Round(100.0 * FoundMovies / PlayedMovies, MidpointRounding.AwayFromZero);
}
