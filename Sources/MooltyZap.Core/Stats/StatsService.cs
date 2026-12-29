using System.Globalization;
using Dapper;
using MooltyZap.Core.Data;
using MooltyZap.Core.Game;
using MooltyZap.Core.Profiles;

namespace MooltyZap.Core.Stats;

public interface IStatsService
{
    Task<ProfileStats> GetAsync(Profile profile, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PlayedMovie>> GetHistoryAsync(Profile profile, CancellationToken cancellationToken = default);
}

public sealed class StatsService(ISqliteConnectionFactory connectionFactory) : IStatsService
{
    public async Task<ProfileStats> GetAsync(Profile profile, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(profile);

        await using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken);
        var rounds = await ReadRoundsAsync(connection, profile, cancellationToken);

        var streak = 0;
        var bestStreak = 0;
        var rating = new PlayerRating();
        foreach (var round in rounds)
        {
            streak = round.Outcome == nameof(RoundOutcome.Found) ? streak + 1 : 0;
            bestStreak = Math.Max(bestStreak, streak);
            if (!round.IsChild)
            {
                rating.Add(round.MovieId, round.Stars, Enum.Parse<RoundOutcome>(round.Outcome), round.Attempts);
            }
        }

        var finishedGames = rounds.Where(round => round.IsFinished).GroupBy(round => round.GameId, StringComparer.Ordinal).ToList();

        return new ProfileStats(
            finishedGames.Count,
            rounds.Count,
            Count(RoundOutcome.Found),
            Count(RoundOutcome.Failed),
            Count(RoundOutcome.Skipped) + Count(RoundOutcome.TimedOut),
            rounds.Sum(round => round.Points),
            finishedGames.Count == 0 ? 0 : finishedGames.Max(game => game.Sum(round => round.Points)),
            streak,
            bestStreak,
            rating);

        int Count(RoundOutcome outcome) => rounds.Count(round => round.Outcome == outcome.ToString());
    }

    public async Task<IReadOnlyList<PlayedMovie>> GetHistoryAsync(Profile profile, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(profile);

        await using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken);
        var rounds = await ReadRoundsAsync(connection, profile, cancellationToken);

        return
        [
            .. rounds.Reverse().Select(round => new PlayedMovie(
                round.MovieId,
                Enum.Parse<RoundOutcome>(round.Outcome),
                round.Stars,
                round.Points,
                DateTimeOffset.Parse(round.PlayedAt, CultureInfo.InvariantCulture))),
        ];
    }

    private static async Task<IReadOnlyList<RoundRow>> ReadRoundsAsync(
        Microsoft.Data.Sqlite.SqliteConnection connection,
        Profile profile,
        CancellationToken cancellationToken)
    {
        var rows = await connection.QueryAsync<RoundRow>(new CommandDefinition(
            """
            SELECT rounds.game_id, games.finished_at IS NOT NULL AS is_finished, games.is_child, rounds.movie_id, rounds.outcome,
                   rounds.stars, rounds.attempts, rounds.points, rounds.played_at
            FROM rounds
            INNER JOIN games ON games.id = rounds.game_id
            WHERE games.profile_id = @Id
            ORDER BY games.started_at, games.id, rounds.position;
            """,
            new { profile.Id },
            cancellationToken: cancellationToken));

        return [.. rows];
    }

    private sealed class RoundRow
    {
        public required string GameId { get; init; }

        public bool IsFinished { get; init; }

        public bool IsChild { get; init; }

        public required string MovieId { get; init; }

        public required string Outcome { get; init; }

        public int Stars { get; init; }

        public int Attempts { get; init; }

        public int Points { get; init; }

        public required string PlayedAt { get; init; }
    }
}
