using MooltyZap.Core.Catalog;
using MooltyZap.Core.Configuration;
using MooltyZap.Core.Data.Migrations;
using MooltyZap.Core.Game;
using MooltyZap.Core.Profiles;
using MooltyZap.Core.Stats;
using MooltyZap.Tests.Data;

namespace MooltyZap.Tests.Game;

public sealed class GameServiceTests : IDisposable
{
    private readonly TemporaryDatabase _database = new();
    private readonly MutableTimeProvider _clock = new(new DateTimeOffset(2026, 12, 28, 10, 0, 0, TimeSpan.Zero));

    public void Dispose() => _database.Dispose();

    [Fact]
    public async Task AFullGame_IsSavedAndCounted()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var profile = await CreateProfileAsync();
        var service = CreateService();
        var stats = new StatsService(_database.ConnectionFactory);

        var game = await service.StartAsync(profile, TestMovies.French, cancellationToken);
        do
        {
            _clock.Advance(TimeSpan.FromSeconds(10));
            if (game.Session.Current.Position == 5)
            {
                game.Session.Current.TimeOut();
            }
            else
            {
                game.Session.Current.TryAnswer(Answers.Select(game.Session.Current.Cloud));
            }

            await service.CompleteRoundAsync(game, cancellationToken);
        }
        while (game.Session.MoveNext());

        var result = await stats.GetAsync(profile, cancellationToken);
        Assert.Equal((1, 10, 9, 0, 1), (result.FinishedGames, result.PlayedMovies, result.FoundMovies, result.FailedMovies, result.SkippedMovies));
        Assert.Equal((5, 5, 90), (result.CurrentStreak, result.BestStreak, result.SuccessPercent));
        Assert.Equal(game.Session.Score, result.TotalPoints);
        Assert.Equal(game.Session.Score, result.BestGame);

        var history = await stats.GetHistoryAsync(profile, cancellationToken);
        Assert.Equal(game.Session.Results[^1].Movie.Id, history[0].MovieId);
        Assert.Equal(_clock.GetUtcNow(), history[0].PlayedAt);
    }

    [Fact]
    public async Task StartAsync_DoesNotRepeatAMovieBeforeTheOthers()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var profile = await CreateProfileAsync();
        var service = CreateService();
        var seen = new HashSet<string>();

        for (var index = 0; index < 3; index++)
        {
            var game = await service.StartAsync(profile, TestMovies.French, cancellationToken);
            do
            {
                _clock.Advance(TimeSpan.FromSeconds(1));
                Assert.True(seen.Add(game.Session.Current.Movie.Id));
                game.Session.Current.Skip();
                await service.CompleteRoundAsync(game, cancellationToken);
            }
            while (game.Session.MoveNext());
        }
    }

    [Fact]
    public async Task GamesOfAFormerChildProfile_CountEverywhereButInTheRating()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var profile = await CreateProfileAsync();
        var service = CreateService();

        var game = await service.StartAsync(profile, TestMovies.French, cancellationToken);

        game.Session.Current.Skip();
        await service.CompleteRoundAsync(game, cancellationToken);
        await _database.ExecuteAsync("UPDATE games SET is_child = 1");

        game = await service.StartAsync(profile, TestMovies.French, cancellationToken);
        game.Session.Current.Skip();
        await service.CompleteRoundAsync(game, cancellationToken);

        var result = await new StatsService(_database.ConnectionFactory).GetAsync(profile, cancellationToken);
        Assert.Equal((2, 1, 985), (result.PlayedMovies, result.Rating.RatedMovies, result.Rating.Value));
    }

    private GameService CreateService()
    {
        List<Movie> movies =
        [
            .. TestMovies.CreateMany(18, 1),
            .. TestMovies.CreateMany(12, 2),
        ];

        return new GameService(_database.ConnectionFactory, new MovieCatalog(movies), TestPictures.All, new MemorySettingsStore(new MooltyZapSettings()), _clock, new Random(3));
    }

    private async Task<Profile> CreateProfileAsync()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await new DatabaseMigrator(_database.ConnectionFactory, _database.BackupsDirectory, _clock).MigrateAsync(cancellationToken);
        return await new ProfileRepository(_database.ConnectionFactory, _clock)
            .AddAsync(new ProfileDraft("Alex", "red", MovieRegions.France), cancellationToken);
    }
}
