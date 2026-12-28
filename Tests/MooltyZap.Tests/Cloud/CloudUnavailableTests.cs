using MooltyZap.Core.Catalog;
using MooltyZap.Core.Cloud;
using MooltyZap.Core.Configuration;
using MooltyZap.Core.Data.Migrations;
using MooltyZap.Core.Game;
using MooltyZap.Core.Localization;
using MooltyZap.Core.Profiles;
using MooltyZap.Core.Sounds;
using MooltyZap.Core.Stats;
using MooltyZap.Core.Sync;
using MooltyZap.Core.ViewModels;
using MooltyZap.Tests.Data;
using MooltyZap.Tests.ViewModels;

namespace MooltyZap.Tests.Cloud;

[Collection(UpdateViewModelTests.CurrentLanguage)]
public sealed class CloudUnavailableTests : IDisposable
{
    private readonly MemoryCloudStore _store = new();
    private readonly MemoryKeyring _keyring = new();
    private readonly List<Phone> _phones = [];

    public void Dispose() => _phones.ForEach(phone => phone.Dispose());

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task WithoutICloudTheGameStartsAndKeepsItsScores(bool isBroken)
    {
        _store.IsSupported = isBroken;
        _store.Failure = isBroken ? new IOException("panne") : null;
        var phone = await InstallAsync("a");

        await phone.StartAsync();
        await phone.PlayAsync(3);
        await phone.Restore.SaveAsync();
        await phone.View.RefreshAsync();

        Assert.False(phone.Main.IsWelcomeVisible);
        Assert.False(phone.Restore.IsVisible);
        Assert.False(phone.View.HasCopies);
        Assert.False(phone.View.IsAvailable);
        Assert.DoesNotContain(DateTime.Today.Year.ToString(TextFormat.Culture), phone.View.Status, StringComparison.Ordinal);
        Assert.Equal(3, await phone.Backup.CountMoviesAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task FullICloudIsSaidUntilThereIsRoomAgain()
    {
        var phone = await InstallAsync("a");
        await phone.StartAsync();
        await phone.PlayAsync(1);
        _store.HasRoom = false;
        await phone.View.RefreshAsync();
        Assert.Equal(Strings.Backup_Full, phone.View.Status);

        _store.HasRoom = true;
        await phone.View.RefreshAsync();

        Assert.NotEqual(Strings.Backup_Full, phone.View.Status);
        Assert.Equal(1, phone.Backup.FindOwn()?.MovieCount);
    }

    [Fact]
    public async Task RefusedCopyIsRememberedAndTriedAgainAfterARestart()
    {
        var phone = await InstallAsync("a");
        await phone.StartAsync();
        await phone.PlayAsync(1);
        _store.HasRoom = false;
        await phone.Restore.SaveAsync();
        _store.ForgetRefusal();
        using var restarted = phone.CreateBackup(_store, _keyring);
        var view = new CloudBackupViewModel(restarted, _store, new MemorySettingsStore(phone.Settings));
        view.Start();
        Assert.True(phone.Settings.IsBackupRefused);
        Assert.Equal(Strings.Backup_Full, view.Status);

        _store.HasRoom = true;

        Assert.Equal(CloudBackupSaveResult.Saved, await restarted.SaveAsync(TestContext.Current.CancellationToken));
        Assert.False(phone.Settings.IsBackupRefused);
        Assert.NotEqual(Strings.Backup_Full, view.Status);
        Assert.Equal(CloudBackupSaveResult.Unchanged, await restarted.SaveAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task TooLargeCopyIsRememberedUntilErased()
    {
        var phone = await InstallAsync("a");
        await phone.StartAsync();
        await phone.PlayAsync(1);
        using var small = phone.CreateBackup(_store, _keyring, 10);

        Assert.Equal(CloudBackupSaveResult.TooLarge, await small.SaveAsync(TestContext.Current.CancellationToken));
        Assert.True(small.IsFull);
        await small.EraseAsync(TestContext.Current.CancellationToken);

        Assert.False(small.IsFull);
        Assert.True(small.IsPaused);
    }

    [Fact]
    public async Task CopyWithoutItsKeyIsSaidThenOfferedOnceTheKeyArrives()
    {
        var before = await InstallAsync("a");
        await before.PlayAsync(4);
        await before.Backup.SaveAsync(TestContext.Current.CancellationToken);
        var (id, key) = Assert.Single(_keyring.Keys);
        _keyring.Keys.Clear();

        var phone = await InstallAsync("b");
        await phone.StartAsync();
        Assert.Equal((true, false), (phone.Restore.IsLocked, phone.Restore.IsVisible));

        _keyring.Fails = true;
        await phone.Restore.CheckCommand.ExecuteAsync(null);
        Assert.Equal((true, false), (phone.Restore.IsLocked, phone.Restore.IsVisible));

        _keyring.Fails = false;
        _keyring.Keys.Add(id, key);
        await phone.Restore.CheckCommand.ExecuteAsync(null);
        Assert.Equal((false, true), (phone.Restore.IsLocked, phone.Restore.IsVisible));

        phone.Clock.Advance(TimeSpan.FromSeconds(1));
        await phone.Restore.AcceptCommand.ExecuteAsync(null);
        Assert.Empty(phone.Restore.ErrorMessage);
        Assert.Equal(4, await phone.Backup.CountMoviesAsync(TestContext.Current.CancellationToken));
    }

    [Theory]
    [InlineData(2, false, true)]
    [InlineData(49, false, true)]
    [InlineData(50, false, false)]
    [InlineData(2, true, false)]
    public async Task KeyArrivingAfterAFreshStartStillOffersTheOldCopy(int newMovies, bool isLinked, bool isOffered)
    {
        var before = await InstallAsync("a");
        await before.PlayAsync(60);
        await before.Backup.SaveAsync(TestContext.Current.CancellationToken);
        var (id, key) = Assert.Single(_keyring.Keys);
        _keyring.Keys.Clear();
        var phone = await InstallAsync("b");
        await phone.StartAsync();
        Assert.True(phone.Restore.IsLocked);
        await phone.PlayAsync(newMovies);
        await phone.Restore.SaveAsync();
        if (isLinked)
        {
            await phone.LinkAsync();
        }

        _keyring.Keys.Add(id, key);
        var restarted = phone.CreateRestore(_store);
        await restarted.StartAsync();

        Assert.Equal(isOffered, restarted.IsVisible);
        Assert.Equal(newMovies, await phone.Backup.CountMoviesAsync(TestContext.Current.CancellationToken));
        if (isOffered)
        {
            phone.Clock.Advance(TimeSpan.FromSeconds(1));
            await restarted.AcceptCommand.ExecuteAsync(null);
            Assert.Empty(restarted.ErrorMessage);
            Assert.Equal(60, await phone.Backup.CountMoviesAsync(TestContext.Current.CancellationToken));
            Assert.Single(Directory.GetFiles(phone.Database.BackupsDirectory, "mooltyzap-avant-reprise-*.db"));
        }
    }

    [Fact]
    public async Task OldCopyWaitsForTheEndOfTheGame()
    {
        var before = await InstallAsync("a");
        await before.PlayAsync(4);
        await before.Backup.SaveAsync(TestContext.Current.CancellationToken);
        var (id, key) = Assert.Single(_keyring.Keys);
        _keyring.Keys.Clear();
        var phone = await InstallAsync("b");
        await phone.StartAsync();
        await phone.Main.PlayAsync();
        Assert.Equal(AppScreen.Game, phone.Main.Screen);

        _keyring.Keys.Add(id, key);
        await phone.Restore.CheckAsync();
        Assert.False(phone.Restore.IsVisible);

        await phone.Main.NavigateAsync(AppScreen.Home);
        await phone.Restore.CheckAsync();
        Assert.True(phone.Restore.IsVisible);
    }

    [Fact]
    public async Task HurriedTapNeitherRestoresNorDeclinesTheCopy()
    {
        var phone = await InstallWithOfferAsync();
        phone.Clock.Advance(TimeSpan.FromMilliseconds(600));

        phone.Restore.DeclineCommand.Execute(null);
        await phone.Restore.AcceptCommand.ExecuteAsync(null);

        Assert.True(phone.Restore.IsVisible);
        Assert.False(phone.Settings.IsBackupAnswered);
        Assert.Equal(0, await phone.Backup.CountMoviesAsync(TestContext.Current.CancellationToken));

        phone.Clock.Advance(TimeSpan.FromMilliseconds(200));
        phone.Restore.DeclineCommand.Execute(null);
        Assert.False(phone.Restore.IsVisible);
    }

    [Fact]
    public async Task BrokenKeychainLeavesTheGameAndTheSettingsUsable()
    {
        _keyring.Fails = true;
        var phone = await InstallAsync("a");
        await phone.StartAsync();
        await phone.PlayAsync(2);
        await phone.Restore.SaveAsync();
        await phone.View.RefreshAsync();

        Assert.Empty(_store.Keys);
        Assert.Equal(Strings.Backup_Never, phone.View.Status);
        Assert.Equal(2, await phone.Backup.CountMoviesAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task AnotherAccountGetsItsOwnCopy()
    {
        var phone = await InstallAsync("a");
        await phone.StartAsync();
        await phone.PlayAsync(1);
        await phone.View.RefreshAsync();
        Assert.True(phone.View.HasCopies);

        _store.ChangeAccount();
        Assert.False(phone.View.HasCopies);
        Assert.Equal(Strings.Backup_Never, phone.View.Status);

        await phone.Restore.SaveAsync();
        Assert.True(phone.View.HasCopies);
    }

    [Fact]
    public async Task AnotherAccountGetsNothingWhileTheBackupIsOff()
    {
        var phone = await InstallAsync("a");
        await phone.StartAsync();
        await phone.PlayAsync(1);
        await phone.View.RefreshAsync();
        await phone.View.EraseCommand.ExecuteAsync(null);

        _store.ChangeAccount();
        await phone.Restore.SaveAsync();

        Assert.Empty(_store.Keys);
        Assert.Equal(Strings.Backup_Paused, phone.View.Status);
    }

    [Fact]
    public async Task OfferedCopyLeavesWithItsAccount()
    {
        var phone = await InstallWithOfferAsync();

        _store.ChangeAccount();
        await phone.Restore.CheckAsync();

        Assert.False(phone.Restore.IsVisible);
        Assert.False(phone.Settings.IsBackupAnswered);
    }

    [Fact]
    public async Task RestoredScoresStayEvenIfICloudStopsJustAfter()
    {
        var phone = await InstallWithOfferAsync();
        phone.Migrator.Migrated = () => _store.Failure = new IOException("panne");

        phone.Clock.Advance(TimeSpan.FromSeconds(1));
        await phone.Restore.AcceptCommand.ExecuteAsync(null);

        Assert.False(phone.Restore.IsVisible);
        Assert.Empty(phone.Restore.ErrorMessage);
        Assert.Equal(4, await phone.Backup.CountMoviesAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task BrokenICloudLeavesTheOfferAndTheSettingsUsable()
    {
        var phone = await InstallWithOfferAsync();
        _store.Failure = new IOException("panne");

        await phone.Restore.CheckAsync();
        phone.Clock.Advance(TimeSpan.FromSeconds(1));
        await phone.Restore.AcceptCommand.ExecuteAsync(null);
        Assert.True(phone.Restore.IsVisible);
        Assert.NotEmpty(phone.Restore.ErrorMessage);
        phone.Clock.Advance(TimeSpan.FromSeconds(1));
        phone.Restore.DeclineCommand.Execute(null);
        await phone.View.RefreshAsync();
        await phone.View.EraseCommand.ExecuteAsync(null);
        await phone.View.ResumeCommand.ExecuteAsync(null);

        Assert.False(phone.Restore.IsVisible);
        Assert.False(phone.View.IsBusy);
        Assert.Equal(0, await phone.Backup.CountMoviesAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task ConfirmationClosesWhenICloudGoesAway()
    {
        var phone = await InstallAsync("a");
        await phone.StartAsync();
        await phone.PlayAsync(1);
        await phone.View.RefreshAsync();
        phone.View.AskCommand.Execute(null);

        _store.IsSupported = false;
        _store.ChangeAccount();

        Assert.False(phone.View.IsAvailable);
        Assert.False(phone.View.IsConfirming);
        Assert.False(phone.Settings.IsBackupPaused);
    }

    [Fact]
    public async Task TurningTheBackupOnAgainWithoutICloudDoesNotFail()
    {
        var phone = await InstallAsync("a");
        await phone.StartAsync();
        await phone.PlayAsync(1);
        await phone.View.EraseCommand.ExecuteAsync(null);
        _store.IsSupported = false;

        await phone.View.ResumeCommand.ExecuteAsync(null);

        Assert.Empty(phone.View.ErrorMessage);
        Assert.False(phone.Settings.IsBackupPaused);
        Assert.False(phone.View.IsAvailable);
        Assert.False(phone.View.HasCopies);
    }

    private async Task<Phone> InstallWithOfferAsync()
    {
        var before = await InstallAsync("a");
        await before.PlayAsync(4);
        await before.Backup.SaveAsync(TestContext.Current.CancellationToken);
        var phone = await InstallAsync("b");
        await phone.StartAsync();
        Assert.True(phone.Restore.IsVisible);
        return phone;
    }

    private async Task<Phone> InstallAsync(string id)
    {
        var phone = new Phone(_store, _keyring, id);
        _phones.Add(phone);
        await phone.Migrator.MigrateAsync(TestContext.Current.CancellationToken);
        await phone.Database.ExecuteAsync(
            """
            INSERT INTO profiles (id, name, color, is_child, region, position, created_at, updated_at) VALUES ('p', 'Alex', 'red', 0, 'FR', 1, '2026-12-26T10:00:00.000Z', '2026-12-26T10:00:00.000Z');
            INSERT INTO games (id, profile_id, is_child, started_at) VALUES ('g', 'p', 0, '2026-12-26T10:00:00.000Z');
            """);
        return phone;
    }

    private sealed class Phone : IDisposable
    {
        private readonly SyncRunner _runner;
        private readonly SyncService _sync;

        public Phone(ICloudStore store, IBackupKeyring keyring, string id)
        {
            var factory = Database.ConnectionFactory;
            var settings = new MemorySettingsStore(Settings);
            Migrator = new WatchedMigrator(new DatabaseMigrator(factory, Database.BackupsDirectory, TimeProvider.System));
            Backup = new CloudBackup(store, keyring, factory, Migrator, settings, id, Path.Combine(Database.Directory, "work"), Database.BackupsDirectory, TimeProvider.System);
            View = new CloudBackupViewModel(Backup, store, settings);

            var pictures = TestPictures.All;
            var catalog = new MovieCatalog([.. TestMovies.CreateMany(18, 1)]);
            var repository = new ProfileRepository(factory, TimeProvider.System);
            var stats = new StatsService(factory);
            var players = new PlayersViewModel(repository, settings);
            var preferences = new AppPreferences(settings);
            _sync = new SyncService(new SyncStore(factory, TimeProvider.System), null, Database.BackupsDirectory, TimeProvider.System);
            _runner = new SyncRunner(_sync);
            Main = new MainViewModel(
                players,
                preferences,
                new HomeViewModel(players, pictures, stats),
                new GameViewModel(new GameService(factory, catalog, pictures, settings, TimeProvider.System, new Random(5)), stats, pictures, new Silence(), TimeProvider.System),
                new ScoresViewModel(players, stats, catalog, pictures),
                new SettingsViewModel(players, preferences, new ProfileEditorViewModel(repository)),
                new AboutViewModel(new AppDetails("MooltyZap", "1.0", "MooltyMedia", "©", ".NET"), new MooltyZapPaths(AppContext.BaseDirectory), new Silence()),
                new DeviceLinkViewModel(_sync, TimeProvider.System));
            Restore = CreateRestore(store);
        }

        public TemporaryDatabase Database { get; } = new();

        public MooltyZapSettings Settings { get; } = new();

        public MutableTimeProvider Clock { get; } = new(new DateTimeOffset(2026, 12, 28, 10, 0, 0, TimeSpan.Zero));

        public WatchedMigrator Migrator { get; }

        public CloudBackup Backup { get; }

        public CloudBackupViewModel View { get; }

        public CloudRestoreViewModel Restore { get; }

        public MainViewModel Main { get; }

        public async Task StartAsync()
        {
            await Main.InitializeAsync();
            await Restore.StartAsync();
            View.Start();
        }

        public CloudRestoreViewModel CreateRestore(ICloudStore store) =>
            new(Backup, store, new DeviceSync(_sync, _runner, Main), new MemorySettingsStore(Settings), Clock);

        public async Task LinkAsync()
        {
            await Database.ExecuteAsync("UPDATE sync_state SET group_id = 'groupe', group_key = zeroblob(32) WHERE id = 1");
            await _sync.InitializeAsync("test");
        }

        public CloudBackup CreateBackup(ICloudStore store, IBackupKeyring keyring, int capacity = CloudBackup.Capacity) => new(
            store,
            keyring,
            Database.ConnectionFactory,
            Migrator,
            new MemorySettingsStore(Settings),
            "a",
            Path.Combine(Database.Directory, "work"),
            Database.BackupsDirectory,
            TimeProvider.System,
            capacity);

        public Task PlayAsync(int count) => Database.ExecuteAsync(
            $"""
            WITH RECURSIVE n (i) AS (SELECT 1 UNION ALL SELECT i + 1 FROM n WHERE i < {count})
            INSERT INTO rounds SELECT 'g', (SELECT COUNT(*) FROM rounds) + i, 'Q' || i, 1, 'Found', 1, 100, '2026-12-26T10:00:00.000Z' FROM n
            """);

        public void Dispose()
        {
            _runner.Dispose();
            _sync.Dispose();
            Backup.Dispose();
            Database.Dispose();
        }
    }

    private sealed class WatchedMigrator(DatabaseMigrator migrator) : IDatabaseMigrator
    {
        public Action? Migrated { get; set; }

        public int LatestVersion => migrator.LatestVersion;

        public async Task<DatabaseMigrationResult> MigrateAsync(CancellationToken cancellationToken = default)
        {
            var result = await migrator.MigrateAsync(cancellationToken);
            Migrated?.Invoke();
            return result;
        }
    }

    private sealed class Silence : ISoundPlayer, IShellLauncher
    {
        public void Play(SoundEffect effect)
        {
        }

        public void StopAll()
        {
        }

        public void Open(string target)
        {
        }
    }
}
