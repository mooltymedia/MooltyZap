using MooltyZap.Core.Cloud;
using MooltyZap.Core.Data.Migrations;
using MooltyZap.Tests.Data;

namespace MooltyZap.Tests.Cloud;

public sealed class CloudBackupTests : IDisposable
{
    private readonly MemoryCloudStore _store = new();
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
        var content = _store.Read("backup.a")!;
        _store.Write("backup.a", content[..(content.Length / 2)]);
        _store.Write("backup.z", [1, 2, 3]);

        var after = await InstallAsync("b");
        await after.PlayAsync(1);
        var dump = await after.DumpAsync();

        await Assert.ThrowsAnyAsync<Exception>(() => after.Backup.RestoreAsync(after.Backup.FindOther()!, CancellationToken));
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

    private async Task<Phone> InstallAsync(string id)
    {
        var phone = new Phone(_store, id);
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
        public Phone(ICloudStore store, string id)
        {
            Migrator = new DatabaseMigrator(Database.ConnectionFactory, Database.BackupsDirectory, TimeProvider.System);
            Backup = new CloudBackup(store, Database.ConnectionFactory, Migrator, id, Path.Combine(Database.Directory, "work"), Database.BackupsDirectory, TimeProvider.System);
        }

        public TemporaryDatabase Database { get; } = new();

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

    private sealed class MemoryCloudStore : ICloudStore
    {
        private readonly SortedDictionary<string, byte[]> _contents = new(StringComparer.Ordinal);

        public event EventHandler? Changed;

        public bool IsSupported => true;

        public bool IsFull => false;

        public IReadOnlyList<string> Keys => [.. _contents.Keys];

        public byte[]? Read(string key) => _contents.GetValueOrDefault(key);

        public void Write(string key, byte[] content)
        {
            _contents[key] = content;
            Changed?.Invoke(this, EventArgs.Empty);
        }

        public void Remove(string key) => _contents.Remove(key);
    }
}
