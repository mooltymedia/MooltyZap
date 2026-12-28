using MooltyZap.Core.Cloud;
using MooltyZap.Core.Configuration;
using MooltyZap.Core.Data.Migrations;
using MooltyZap.Core.Localization;
using MooltyZap.Tests.Data;
using MooltyZap.Tests.ViewModels;

namespace MooltyZap.Tests.Cloud;

[Collection(UpdateViewModelTests.CurrentLanguage)]
public sealed class CloudBackupTests : IDisposable
{
    private readonly MemoryCloudStore _store = new();
    private readonly MemoryKeyring _keyring = new();
    private readonly List<Phone> _phones = [];

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    public void Dispose() => _phones.ForEach(phone => phone.Dispose());

    [Fact]
    public async Task NewInstallationNeverSavesAnEmptyGame()
    {
        var phone = await InstallAsync("a");

        Assert.Equal(CloudBackupSaveResult.NothingToSave, await phone.Backup.SaveAsync(CancellationToken));
        Assert.Empty(_store.Keys);
    }

    [Fact]
    public async Task ReinstalledPhoneFindsItsScoresBack()
    {
        var before = await InstallAsync("a");
        await before.PlayAsync(3);
        await before.Database.ExecuteAsync("INSERT INTO profiles SELECT 'q', 'Lou', 'blue', 1, region, 2, created_at, updated_at FROM profiles");
        Assert.Equal(CloudBackupSaveResult.Saved, await before.Backup.SaveAsync(CancellationToken));

        var after = await InstallAsync("b");
        var found = after.Backup.FindOther();

        Assert.Equal((2, 3), (found?.Info.ProfileCount, found?.Info.MovieCount));
        await after.Backup.RestoreAsync(found!, CancellationToken);
        Assert.Equal(await before.DumpAsync(), await after.DumpAsync());
        Assert.Null(after.Backup.FindOther());
        Assert.Equal(3, after.Backup.FindOwn()?.MovieCount);
    }

    [Fact]
    public async Task UnchangedScoresAreNotSavedTwice()
    {
        var phone = await InstallAsync("a");
        await phone.PlayAsync(1);

        Assert.Equal(CloudBackupSaveResult.Saved, await phone.Backup.SaveAsync(CancellationToken));
        Assert.Equal(CloudBackupSaveResult.Unchanged, await phone.Backup.SaveAsync(CancellationToken));
        await phone.PlayAsync(1);
        Assert.Equal(CloudBackupSaveResult.Saved, await phone.Backup.SaveAsync(CancellationToken));
    }

    [Fact]
    public async Task FirstMoviesAfterReinstallationDoNotEraseTheOldBackup()
    {
        var before = await InstallAsync("a");
        await before.PlayAsync(5);
        await before.Backup.SaveAsync(CancellationToken);

        var after = await InstallAsync("b");
        await after.PlayAsync(1);
        await after.Backup.SaveAsync(CancellationToken);

        Assert.Equal(5, after.Backup.FindOther()?.Info.MovieCount);
        await after.Backup.RestoreAsync(after.Backup.FindOther()!, CancellationToken);
        Assert.Equal(5, await after.Backup.CountMoviesAsync(CancellationToken));
        Assert.Single(Directory.GetFiles(after.Database.BackupsDirectory, "mooltyzap-avant-reprise-*.db"));
    }

    [Fact]
    public async Task DamagedBackupLeavesTheScoresUntouched()
    {
        var before = await InstallAsync("a");
        await before.PlayAsync(2);
        await before.Backup.SaveAsync(CancellationToken);
        var entry = (await InstallAsync("c")).Backup.FindOther()!;
        var content = _store.Read("backup.a")!;
        _store.Write("backup.a", content[..(content.Length / 2)]);
        _store.Write("backup.z", [1, 2, 3]);

        var after = await InstallAsync("b");
        await after.PlayAsync(1);
        var dump = await after.DumpAsync();

        await Assert.ThrowsAnyAsync<Exception>(() => after.Backup.RestoreAsync(entry, CancellationToken));
        Assert.Null(after.Backup.FindOther());
        Assert.False(after.Backup.HasLockedCopy());
        Assert.Equal(dump, await after.DumpAsync());
    }

    [Fact]
    public async Task BackupFromANewerVersionIsNotOffered()
    {
        var before = await InstallAsync("a");
        await before.PlayAsync(1);
        await before.Database.ExecuteAsync("PRAGMA user_version = 999");
        await before.Backup.SaveAsync(CancellationToken);

        Assert.Null((await InstallAsync("b")).Backup.FindOther());
    }

    [Fact]
    public async Task OldestBackupLeavesWhenTheCloudIsFull()
    {
        var phone = await InstallAsync("a");
        await phone.PlayAsync(1);
        await phone.Backup.SaveAsync(CancellationToken);
        var filler = new byte[CloudBackup.Capacity];
        _store.Read("backup.a")!.CopyTo(filler, 0);
        _store.Write("backup.old", filler);

        await phone.PlayAsync(1);
        Assert.Equal(CloudBackupSaveResult.Saved, await phone.Backup.SaveAsync(CancellationToken));

        Assert.Equal(["backup.a"], _store.Keys);
    }

    [Fact]
    public async Task CopyShowsNothingReadableAndKeepsOneKey()
    {
        var phone = await InstallAsync("a");
        await phone.PlayAsync(1);
        await phone.Backup.SaveAsync(CancellationToken);
        var content = _store.Read("backup.a")!;
        var (id, key) = Assert.Single(_keyring.Keys);

        Assert.True(CloudBackupSeal.IsSealed(content));
        Assert.Null(CloudBackupFile.ReadInfo(content));
        Assert.Equal(-1, content.AsSpan().IndexOf("MovieCount"u8));
        Assert.Equal(-1, content.AsSpan().IndexOf(key));

        await phone.PlayAsync(1);
        Assert.Equal(CloudBackupSaveResult.Saved, await phone.Backup.SaveAsync(CancellationToken));
        Assert.Equal(id, Assert.Single(_keyring.Keys).Key);
        Assert.Equal(2, phone.Backup.FindOwn()?.MovieCount);
    }

    [Theory]
    [InlineData(10)]
    [InlineData(30)]
    [InlineData(-1)]
    public async Task ChangedCopyIsNotOffered(int position)
    {
        var before = await InstallAsync("a");
        await before.PlayAsync(1);
        await before.Backup.SaveAsync(CancellationToken);
        var content = (byte[])_store.Read("backup.a")!.Clone();
        content[position < 0 ? content.Length - 1 : position] ^= 1;
        _store.Write("backup.a", content);

        var after = await InstallAsync("b");

        Assert.Null(after.Backup.FindOther());
        Assert.Equal(position == 10, after.Backup.HasLockedCopy());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task BrokenKeychainSendsNothing(bool fails)
    {
        var phone = await InstallAsync("a");
        await phone.PlayAsync(1);
        _keyring.Fails = fails;
        _keyring.Forgets = !fails;

        await Assert.ThrowsAsync<InvalidOperationException>(() => phone.Backup.SaveAsync(CancellationToken));
        Assert.Empty(_store.Keys);

        _keyring.Fails = false;
        _keyring.Forgets = false;
        Assert.Equal(CloudBackupSaveResult.Saved, await phone.Backup.SaveAsync(CancellationToken));
    }

    [Fact]
    public async Task BrokenKeychainKeepsTheOlderCopyAndItsKey()
    {
        var phone = await InstallAsync("a");
        await phone.PlayAsync(1);
        await phone.Backup.SaveAsync(CancellationToken);
        await phone.PlayAsync(1);
        _keyring.Fails = true;
        await Assert.ThrowsAsync<InvalidOperationException>(() => phone.Backup.SaveAsync(CancellationToken));

        _keyring.Fails = false;
        Assert.Equal(1, phone.Backup.FindOwn()?.MovieCount);
        Assert.Equal(CloudBackupSaveResult.Saved, await phone.Backup.SaveAsync(CancellationToken));
        Assert.Single(_keyring.Keys);
    }

    [Fact]
    public async Task LostKeyIsReplacedAtTheNextSave()
    {
        var phone = await InstallAsync("a");
        await phone.PlayAsync(1);
        await phone.Backup.SaveAsync(CancellationToken);
        _keyring.Keys.Clear();

        Assert.Equal(CloudBackupSaveResult.Saved, await phone.Backup.SaveAsync(CancellationToken));
        Assert.Equal(1, phone.Backup.FindOwn()?.MovieCount);
    }

    [Fact]
    public async Task NewScoresLeaveACopyWithoutItsKeyAlone()
    {
        var before = await InstallAsync("a");
        await before.PlayAsync(2);
        await before.Backup.SaveAsync(CancellationToken);
        var (id, key) = Assert.Single(_keyring.Keys);
        _keyring.Keys.Clear();
        var after = await InstallAsync("b");
        await after.PlayAsync(1);

        Assert.Equal(CloudBackupSaveResult.Saved, await after.Backup.SaveAsync(CancellationToken));
        Assert.True(after.Backup.HasLockedCopy());

        _keyring.Keys.Add(id, key);
        Assert.False(after.Backup.HasLockedCopy());
        Assert.Equal(2, after.Backup.FindOther()?.Info.MovieCount);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ErasingAlsoForgetsTheKeyWhenItCan(bool fails)
    {
        var phone = await InstallAsync("a");
        await phone.PlayAsync(1);
        await phone.Backup.SaveAsync(CancellationToken);
        _keyring.Fails = fails;

        await phone.Backup.EraseAsync(CancellationToken);

        Assert.Empty(_store.Keys);
        Assert.Equal(fails ? 1 : 0, _keyring.Keys.Count);
    }

    [Fact]
    public async Task ErasingRemovesEveryCopyAndNothingElse()
    {
        var before = await InstallAsync("a");
        await before.PlayAsync(2);
        await before.Backup.SaveAsync(CancellationToken);
        _store.Write("backup.damaged", [1, 2, 3]);
        _store.Write("other", [4]);
        var phone = await InstallAsync("b");
        await phone.PlayAsync(3);
        await phone.Backup.SaveAsync(CancellationToken);
        var dump = await phone.DumpAsync();

        Assert.True(phone.Backup.HasCopies);
        await phone.Backup.EraseAsync(CancellationToken);

        Assert.Equal(["other"], _store.Keys);
        Assert.False(phone.Backup.HasCopies);
        Assert.Equal(dump, await phone.DumpAsync());
    }

    [Fact]
    public async Task ErasedCopyOnlyComesBackOnceTurnedOnAgain()
    {
        var phone = await InstallAsync("a");
        await phone.PlayAsync(1);
        await phone.Backup.SaveAsync(CancellationToken);
        var view = new CloudBackupViewModel(phone.Backup, _store, phone.Settings);
        view.Start();
        Assert.Equal((true, true, false), (view.IsAvailable, view.HasCopies, view.IsPaused));

        view.AskCommand.Execute(null);
        Assert.True(view.IsConfirming);
        Assert.NotEmpty(_store.Keys);
        await view.EraseCommand.ExecuteAsync(null);
        Assert.Equal((false, false, true), (view.IsConfirming, view.HasCopies, view.IsPaused));
        Assert.True(phone.Settings.Settings.IsBackupPaused);
        Assert.Equal(Strings.Backup_Paused, view.Status);

        await phone.PlayAsync(1);
        Assert.Equal(CloudBackupSaveResult.Paused, await phone.Backup.SaveAsync(CancellationToken));
        await view.RefreshAsync();
        Assert.Empty(_store.Keys);

        await view.ResumeCommand.ExecuteAsync(null);
        Assert.Equal((true, false), (view.HasCopies, view.IsPaused));
        Assert.False(phone.Settings.Settings.IsBackupPaused);
        Assert.Equal(2, phone.Backup.FindOwn()?.MovieCount);
    }

    [Fact]
    public async Task CopyFromAnotherPhoneCanBeErasedAgain()
    {
        var phone = await InstallAsync("a");
        var view = new CloudBackupViewModel(phone.Backup, _store, phone.Settings);
        view.Start();
        await view.EraseCommand.ExecuteAsync(null);
        var other = await InstallAsync("b");
        await other.PlayAsync(1);

        await other.Backup.SaveAsync(CancellationToken);

        Assert.Equal((true, true), (view.HasCopies, view.IsPaused));
        await view.EraseCommand.ExecuteAsync(null);
        Assert.Empty(_store.Keys);
    }

    [Fact]
    public async Task FailedErasingSaysSoAndStaysOpen()
    {
        var phone = await InstallAsync("a");
        await phone.PlayAsync(1);
        await phone.Backup.SaveAsync(CancellationToken);
        var view = new CloudBackupViewModel(phone.Backup, _store, phone.Settings);
        view.Start();
        view.AskCommand.Execute(null);
        _store.Failure = new IOException("panne");

        await view.EraseCommand.ExecuteAsync(null);

        Assert.True(view.IsConfirming);
        Assert.Contains("panne", view.ErrorMessage, StringComparison.Ordinal);
        Assert.True(view.HasCopies);
    }

    private async Task<Phone> InstallAsync(string id)
    {
        var phone = new Phone(_store, _keyring, id);
        _phones.Add(phone);
        await phone.Migrator.MigrateAsync(CancellationToken);
        await phone.Database.ExecuteAsync(
            """
            INSERT INTO profiles (id, name, color, is_child, region, position, created_at, updated_at) VALUES ('p', 'Alex', 'red', 0, 'FR', 1, '2026-12-26T10:00:00.000Z', '2026-12-26T10:00:00.000Z');
            INSERT INTO games (id, profile_id, is_child, started_at) VALUES ('g', 'p', 0, '2026-12-26T10:00:00.000Z');
            """);
        return phone;
    }

    private sealed class Phone : IDisposable
    {
        public Phone(ICloudStore store, IBackupKeyring keyring, string id)
        {
            Migrator = new DatabaseMigrator(Database.ConnectionFactory, Database.BackupsDirectory, TimeProvider.System);
            Backup = new CloudBackup(store, keyring, Database.ConnectionFactory, Migrator, Settings, id, Path.Combine(Database.Directory, "work"), Database.BackupsDirectory, TimeProvider.System);
        }

        public TemporaryDatabase Database { get; } = new();

        public MemorySettingsStore Settings { get; } = new(new MooltyZapSettings());

        public DatabaseMigrator Migrator { get; }

        public CloudBackup Backup { get; }

        public async Task PlayAsync(int count)
        {
            for (var index = 0; index < count; index++)
            {
                await Database.ExecuteAsync(
                    "INSERT INTO rounds SELECT 'g', COUNT(*) + 1, 'Q' || COUNT(*), 1, 'Found', 1, 100, '2026-12-26T10:00:00.000Z' FROM rounds");
            }
        }

        public Task<List<string>> DumpAsync() => Database.QueryStringsAsync(
            "SELECT 'p' || id || name || color FROM profiles UNION ALL SELECT 'r' || game_id || position || movie_id || points FROM rounds ORDER BY 1");

        public void Dispose()
        {
            Backup.Dispose();
            Database.Dispose();
        }
    }
}
