using System.Text;
using MooltyZap.Core.Cloud;
using MooltyZap.Core.Configuration;
using MooltyZap.Core.Data.Migrations;
using MooltyZap.Tests.Data;

namespace MooltyZap.Tests.Cloud;

public sealed class FolderBackupTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), $"mooltyzap-copies-{Guid.NewGuid():N}");
    private readonly List<Computer> _computers = [];

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    public void Dispose()
    {
        _computers.ForEach(computer => computer.Dispose());
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }

    [Fact]
    public async Task ReinstalledComputerFindsItsScoresBack()
    {
        var before = await InstallAsync("a");
        await before.PlayAsync(3);
        Assert.Equal(CloudBackupSaveResult.Saved, await before.Backup.SaveAsync(CancellationToken));
        Assert.Equal(CloudBackupSaveResult.Unchanged, await before.Backup.SaveAsync(CancellationToken));

        var after = await InstallAsync("b");
        var found = after.Backup.FindOther();
        Assert.Equal(3, found?.Info.MovieCount);
        Assert.False(after.Backup.HasLockedCopy());
        await after.Backup.RestoreAsync(found!, CancellationToken);

        Assert.Equal(await before.DumpAsync(), await after.DumpAsync());
        Assert.Equal(["backup.b.mooltyzap-backup"], Directory.GetFiles(_directory).Select(Path.GetFileName));
    }

    [Fact]
    public async Task CopyNeverContainsTheLinkWithOtherDevices()
    {
        const string Key = "a-secret-key-of-thirty-two-bytes";
        var before = await InstallAsync("a");
        await before.PlayAsync(1);
        await before.Database.ExecuteAsync(
            $"UPDATE sync_state SET group_id = 'the-secret-group', group_key = CAST('{Key}' AS BLOB), cursor = 5, cursor_proof = x'01', is_tracking = 1;"
            + "INSERT INTO sync_outbox (entity, record_id) VALUES ('round', 'g:1'); INSERT INTO deleted_profiles (id) VALUES ('gone');");
        await before.Backup.SaveAsync(CancellationToken);

        using var database = new MemoryStream();
        CloudBackupFile.Unpack(File.ReadAllBytes(Assert.Single(Directory.GetFiles(_directory))), database);
        Assert.Equal(-1, database.ToArray().AsSpan().IndexOf(Encoding.UTF8.GetBytes(Key)));
        Assert.Equal(-1, database.ToArray().AsSpan().IndexOf("the-secret-group"u8));
        Assert.Equal(["the-secret-group"], await before.Database.QueryStringsAsync("SELECT group_id FROM sync_state"));

        var after = await InstallAsync("b");
        await after.Backup.RestoreAsync(after.Backup.FindOther()!, CancellationToken);
        Assert.Equal(["0|0|0|0"], await after.Database.QueryStringsAsync(
            "SELECT COUNT(group_id) || '|' || SUM(is_tracking) || '|' || (SELECT COUNT(*) FROM sync_outbox) || '|' || (SELECT COUNT(*) FROM deleted_profiles) FROM sync_state"));
    }

    [Fact]
    public async Task DamagedAndForeignFilesAreIgnored()
    {
        Directory.CreateDirectory(_directory);
        await File.WriteAllBytesAsync(Path.Combine(_directory, "backup.x.mooltyzap-backup"), [1, 2, 3], CancellationToken);
        await File.WriteAllTextAsync(Path.Combine(_directory, "notes.txt"), "notes", CancellationToken);
        var computer = await InstallAsync("a");

        Assert.Null(computer.Backup.FindOther());
        await computer.Backup.EraseAsync(CancellationToken);
        Assert.Equal(["notes.txt"], Directory.GetFiles(_directory).Select(Path.GetFileName));
    }

    [Fact]
    public void InstallationKeepsItsName()
    {
        var first = InstallationFile.ReadOrCreate(_directory);

        Assert.Equal(32, first.Length);
        Assert.Equal(first, InstallationFile.ReadOrCreate(_directory));
    }

    private async Task<Computer> InstallAsync(string id)
    {
        var computer = new Computer(_directory, id);
        _computers.Add(computer);
        await computer.Migrator.MigrateAsync(CancellationToken);
        await computer.Database.ExecuteAsync(
            """
            INSERT INTO profiles (id, name, color, region, position, created_at, updated_at) VALUES ('p', 'Alex', 'red', 'FR', 1, '2026-12-26T10:00:00.000Z', '2026-12-26T10:00:00.000Z');
            INSERT INTO games (id, profile_id, is_child, started_at) VALUES ('g', 'p', 0, '2026-12-26T10:00:00.000Z');
            """);
        return computer;
    }

    private sealed class Computer : IDisposable
    {
        public Computer(string directory, string id)
        {
            Migrator = new DatabaseMigrator(Database.ConnectionFactory, Database.BackupsDirectory, TimeProvider.System);
            Backup = new CloudBackup(
                new FolderCloudStore(directory),
                keyring: null,
                Database.ConnectionFactory,
                Migrator,
                new MemorySettingsStore(new MooltyZapSettings()),
                id,
                Path.Combine(Database.Directory, "work"),
                Database.BackupsDirectory,
                TimeProvider.System,
                FolderCloudStore.Capacity);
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
}
