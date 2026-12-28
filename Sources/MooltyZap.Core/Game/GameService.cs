using System.Globalization;
using Dapper;
using MooltyZap.Core.Catalog;
using MooltyZap.Core.Data;
using MooltyZap.Core.Localization;
using MooltyZap.Core.Pictures;
using MooltyZap.Core.Profiles;

namespace MooltyZap.Core.Game;

public sealed class GameService(
    ISqliteConnectionFactory connectionFactory,
    MovieCatalog catalog,
    IMoviePictures pictures,
    TimeProvider timeProvider,
    Random random) : IGameService
{
    public async Task<StartedGame> StartAsync(Profile profile, AppLanguage language, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(profile);
        ArgumentNullException.ThrowIfNull(language);

        await using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken);

        var finishedGames = await connection.ExecuteScalarAsync<int>(new CommandDefinition(
            "SELECT COUNT(*) FROM games WHERE profile_id = @Id AND finished_at IS NOT NULL;",
            new { profile.Id },
            cancellationToken: cancellationToken));

        var played = await connection.QueryAsync<(string MovieId, string PlayedAt)>(new CommandDefinition(
            """
            SELECT rounds.movie_id, MAX(rounds.played_at)
            FROM rounds
            INNER JOIN games ON games.id = rounds.game_id
            WHERE games.profile_id = @Id
            GROUP BY rounds.movie_id;
            """,
            new { profile.Id },
            cancellationToken: cancellationToken));

        var lastPlayed = played.ToDictionary(
            item => item.MovieId,
            item => DateTimeOffset.Parse(item.PlayedAt, CultureInfo.InvariantCulture),
            StringComparer.Ordinal);

        var pool = catalog.For(profile.Region, profile.IsChild);
        var playable = pool.Where(movie => pictures.Find(movie.Id) is not null).ToList();
        var movies = MoviePicker.Pick(playable, profile.Region, GameRules.StarPlan(finishedGames), lastPlayed, random);
        var session = new GameSession(movies, pool, profile.Region, language, GameRules.For(profile.IsChild), random);
        var game = new StartedGame(Guid.NewGuid().ToString("N"), session);

        await connection.ExecuteAsync(new CommandDefinition(
            "INSERT INTO games (id, profile_id, is_child, started_at) VALUES (@Id, @ProfileId, @IsChild, @Timestamp);",
            new { game.Id, ProfileId = profile.Id, profile.IsChild, Timestamp = timeProvider.GetUtcNow() },
            cancellationToken: cancellationToken));

        return game;
    }

    public async Task<RoundResult> CompleteRoundAsync(StartedGame game, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(game);

        var result = game.Session.Complete();
        var timestamp = timeProvider.GetUtcNow();

        await using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

        await connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO rounds (game_id, position, movie_id, stars, outcome, attempts, points, played_at)
            SELECT @GameId, @Position, @MovieId, @Stars, @Outcome, @Attempts, @Points, @Timestamp
            WHERE EXISTS (SELECT 1 FROM games WHERE id = @GameId);
            """,
            new
            {
                GameId = game.Id,
                result.Position,
                MovieId = result.Movie.Id,
                result.Stars,
                Outcome = result.Outcome.ToString(),
                result.Attempts,
                result.Points,
                Timestamp = timestamp,
            },
            transaction,
            cancellationToken: cancellationToken));

        if (game.Session.IsOver)
        {
            await connection.ExecuteAsync(new CommandDefinition(
                "UPDATE games SET finished_at = @Timestamp WHERE id = @Id;",
                new { game.Id, Timestamp = timestamp },
                transaction,
                cancellationToken: cancellationToken));
        }

        await transaction.CommitAsync(cancellationToken);
        return result;
    }
}
