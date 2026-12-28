using MooltyZap.Core.Catalog;
using MooltyZap.Core.Configuration;
using MooltyZap.Core.Data.Migrations;
using MooltyZap.Core.Game;
using MooltyZap.Core.Profiles;
using MooltyZap.Core.Stats;
using MooltyZap.Core.Sync;
using MooltyZap.Tests.Data;

namespace MooltyZap.Tests.Sync;

internal sealed class SyncDevice : IDisposable
{
    private readonly GameService _games;
    private readonly Random _random;

    public SyncDevice(int seed = 1)
    {
        _random = new Random(seed);
        new DatabaseMigrator(Database.ConnectionFactory, Database.BackupsDirectory, TimeProvider.System).MigrateAsync().GetAwaiter().GetResult();
        MovieCatalog catalog = new(
        [
            .. TestMovies.CreateMany(30, 1),
            .. TestMovies.CreateMany(30, 2),
            .. TestMovies.CreateMany(30, 3),
            .. Enumerable.Range(1, 12).Select(index => TestMovies.Create($"c{index}", $"Conte {index}", isForChildren: true)),
        ]);
        _games = new GameService(Database.ConnectionFactory, catalog, TestPictures.All, new MemorySettingsStore(new MooltyZapSettings()), Time, _random);
        Profiles = new ProfileRepository(Database.ConnectionFactory, Time);
        Store = new SyncStore(Database.ConnectionFactory, Time);
    }

    public TemporaryDatabase Database { get; } = new();

    public MutableTimeProvider Time { get; } = new(new DateTimeOffset(2026, 12, 20, 21, 0, 0, TimeSpan.Zero));

    public ProfileRepository Profiles { get; }

    public SyncStore Store { get; }

    public SyncService Service { get; private set; } = null!;

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    public static async Task<SyncDevice> CreateAsync(LocalServer server, int seed, params string[] profiles)
    {
        var device = new SyncDevice(seed);
        foreach (var name in profiles)
        {
            await device.AddProfileAsync(name);
        }

        await device.ConnectAsync(server.CreateClient());
        return device;
    }

    public async Task ConnectAsync(ISyncServer server)
    {
        Service?.Dispose();
        Service = new SyncService(Store, server, Database.BackupsDirectory, Time) { RetryInterval = TimeSpan.FromSeconds(1) };
        await Service.InitializeAsync(Database.DatabasePath, CancellationToken);
    }

    public async Task SyncAsync()
    {
        await Service.PushAsync(CancellationToken);
        await Service.PullAsync(0, CancellationToken);
        await Service.PushAsync(CancellationToken);
    }

    public async Task SyncEverythingAsync()
    {
        long cursor;
        do
        {
            cursor = (await Store.GetStateAsync(CancellationToken)).Cursor;
            await SyncAsync();
        }
        while ((await Store.GetStateAsync(CancellationToken)).Cursor != cursor);
    }

    public async Task<GroupJoin> RequestLinkAsync(SyncDevice host)
    {
        using var invitation = await host.Service.InviteAsync(CancellationToken);
        var waiting = host.Service.WaitForGuestAsync(invitation, CancellationToken);
        var result = await Service.RequestJoinAsync(invitation.DisplayCode, CancellationToken);
        Assert.True(await waiting);
        Assert.Equal(JoinOutcome.Ready, result.Outcome);
        return result.Group!;
    }

    public async Task LinkAsync(SyncDevice host, params (string Local, string Shared)[] choices)
    {
        var group = await RequestLinkAsync(host);
        await Service.JoinAsync(
            group,
            choices.ToDictionary(
                choice => group.ProfilesToPlace.Single(profile => profile.Name == choice.Local).Id,
                choice => group.SharedProfiles.Single(profile => profile.Name == choice.Shared).Id),
            CancellationToken);
    }

    public Task<Profile> AddProfileAsync(string name, bool isChild = false, string color = "red") =>
        Profiles.AddAsync(new ProfileDraft(name, color, isChild, MovieRegions.France), CancellationToken);

    public async Task<Profile> GetProfileAsync(string name) =>
        (await Profiles.GetAllAsync(CancellationToken)).Single(profile => profile.Name == name);

    public async Task RenameAsync(string name, string newName, string color = "red", bool isChild = false) =>
        await Profiles.UpdateAsync((await GetProfileAsync(name)).Id, new ProfileDraft(newName, color, isChild, MovieRegions.France), CancellationToken);

    public async Task DeleteAsync(string name) => await Profiles.RemoveAsync((await GetProfileAsync(name)).Id, CancellationToken);

    public Task PlayAsync(int count, string name) => PlayCoreAsync(count, name);

    public async Task PlayAsync(int count) => await PlayCoreAsync(count, (await Profiles.GetAllAsync(CancellationToken))[0].Name);

    public Task<List<string>> ReadRoundsAsync() => Database.QueryStringsAsync(
        """
        SELECT g.profile_id || '|' || r.game_id || '|' || r.position || '|' || r.movie_id || '|' || r.stars || '|' || r.outcome || '|' || r.attempts
            || '|' || r.points || '|' || r.played_at || '|' || g.is_child || '|' || g.started_at || '|' || COALESCE(g.finished_at, '')
        FROM rounds r JOIN games g ON g.id = r.game_id
        ORDER BY r.played_at, r.game_id, r.position
        """);

    public async Task<List<string>> ReadEverythingAsync()
    {
        var stats = new StatsService(Database.ConnectionFactory);
        var lines = await Database.QueryStringsAsync(
            "SELECT id || '|' || name || '|' || color || '|' || is_child || '|' || region || '|' || updated_at FROM profiles ORDER BY id");
        foreach (var profile in (await Profiles.GetAllAsync(CancellationToken)).OrderBy(profile => profile.Id, StringComparer.Ordinal))
        {
            var figures = await stats.GetAsync(profile, CancellationToken);
            lines.Add($"{figures.PlayedMovies}|{figures.TotalPoints}|{figures.CurrentStreak}|{figures.BestStreak}|{figures.FinishedGames}|{figures.Rating?.Value}");
        }

        return [.. lines, .. await ReadRoundsAsync()];
    }

    public void Dispose()
    {
        Service?.Dispose();
        Database.Dispose();
    }

    private async Task PlayCoreAsync(int count, string name)
    {
        var profile = await GetProfileAsync(name);
        StartedGame? game = null;
        for (var index = 0; index < count; index++)
        {
            Time.Advance(TimeSpan.FromSeconds(5));
            if (game is null || !game.Session.MoveNext())
            {
                game = await _games.StartAsync(profile, TestMovies.French, CancellationToken);
            }

            if (_random.Next(3) == 0)
            {
                game.Session.Current.Skip();
            }
            else
            {
                game.Session.Current.TryAnswer(Answers.Select(game.Session.Current.Cloud));
            }

            await _games.CompleteRoundAsync(game, CancellationToken);
        }
    }
}
