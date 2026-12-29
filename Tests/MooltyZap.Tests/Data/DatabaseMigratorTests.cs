using MooltyZap.Core.Data.Migrations;

namespace MooltyZap.Tests.Data;

public sealed class DatabaseMigratorTests : IDisposable
{
    private readonly TemporaryDatabase _database = new();
    private readonly MutableTimeProvider _clock = new(new DateTimeOffset(2026, 12, 28, 10, 0, 0, TimeSpan.Zero));

    public void Dispose() => _database.Dispose();

    [Fact]
    public async Task MigrateAsync_CreatesTheTablesOnce()
    {
        var migrator = new DatabaseMigrator(_database.ConnectionFactory, _database.BackupsDirectory, _clock);

        var first = await migrator.MigrateAsync(TestContext.Current.CancellationToken);
        var second = await migrator.MigrateAsync(TestContext.Current.CancellationToken);

        Assert.True(first.WasCreated);
        Assert.False(second.WasCreated || second.WasUpgraded);
        Assert.Equal(
            ["deleted_profiles", "games", "profiles", "rounds", "sync_outbox", "sync_state"],
            await _database.QueryStringsAsync(
                "SELECT name FROM sqlite_schema WHERE type = 'table' AND name NOT LIKE 'sqlite_%' ORDER BY name;"));
    }

    [Fact]
    public async Task MigrateAsync_ConvertsTheOldPoints()
    {
        var migrations = DatabaseMigration.LoadEmbedded();
        var cancellationToken = TestContext.Current.CancellationToken;
        await new DatabaseMigrator(_database.ConnectionFactory, _database.BackupsDirectory, _clock, [.. migrations.Where(migration => migration.Version == 1)])
            .MigrateAsync(cancellationToken);
        await _database.ExecuteAsync(
            """
            INSERT INTO profiles VALUES ('p', 'Alex', 'red', 0, 'FR', 1, '2026-12-28');
            INSERT INTO games VALUES ('g', 'p', 0, '2026-12-28', NULL);
            INSERT INTO rounds VALUES ('g', 1, 'a', 3, 'Found', 1, 11, '2026-12-28'), ('g', 2, 'b', 2, 'Found', 2, 4, '2026-12-28'),
                ('g', 3, 'c', 1, 'Found', 3, 1, '2026-12-28'), ('g', 4, 'd', 1, 'Skipped', 0, -1, '2026-12-28');
            """);

        await new DatabaseMigrator(_database.ConnectionFactory, _database.BackupsDirectory, _clock).MigrateAsync(cancellationToken);

        Assert.Equal(["300", "120", "30", "0"], await _database.QueryStringsAsync("SELECT CAST(points AS TEXT) FROM rounds ORDER BY position;"));
        Assert.Equal(["2026-12-28"], await _database.QueryStringsAsync("SELECT updated_at FROM profiles;"));
        Assert.Single(Directory.GetFiles(_database.BackupsDirectory));
    }

    [Fact]
    public async Task MigrateAsync_KeepsThreeMovieChoices()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await new DatabaseMigrator(_database.ConnectionFactory, _database.BackupsDirectory, _clock, [.. DatabaseMigration.LoadEmbedded().Where(migration => migration.Version <= 4)])
            .MigrateAsync(cancellationToken);
        await _database.ExecuteAsync(
            """
            INSERT INTO profiles (id, name, color, region, position, created_at, updated_at)
            SELECT value, value, 'red', value, key + 1, '2026-12-28', '2026-12-28'
            FROM json_each('["WORLD","FR","US","GB","DE","IT","ES","BR"]');
            UPDATE sync_state SET is_tracking = 1;
            """);

        await new DatabaseMigrator(_database.ConnectionFactory, _database.BackupsDirectory, _clock).MigrateAsync(cancellationToken);

        Assert.Equal(["WORLD", "FR", "US", "US", "WORLD", "WORLD", "WORLD", "WORLD"], await _database.QueryStringsAsync("SELECT region FROM profiles ORDER BY position;"));
        Assert.Equal(["BR", "DE", "ES", "GB", "IT"], await _database.QueryStringsAsync("SELECT record_id FROM sync_outbox ORDER BY record_id;"));
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 1)]
    public async Task MigrateAsync_TurnsAChildProfileIntoANormalOne(int isTracking, int sentProfiles)
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await new DatabaseMigrator(_database.ConnectionFactory, _database.BackupsDirectory, _clock, [.. DatabaseMigration.LoadEmbedded().Where(migration => migration.Version <= 3)])
            .MigrateAsync(cancellationToken);
        await _database.ExecuteAsync(
            $"""
            INSERT INTO profiles (id, name, color, is_child, region, position, created_at, updated_at)
            VALUES ('a', 'Alex', 'red', 0, 'FR', 1, '2026-12-28', '2026-12-28T10:00:00.000Z'), ('l', 'Lou', 'blue', 1, 'FR', 2, '2026-12-28', '2026-12-28T10:00:00.000Z');
            INSERT INTO games (id, profile_id, is_child, started_at) VALUES ('g', 'l', 1, '2026-12-28');
            UPDATE sync_state SET is_tracking = {isTracking};
            """);

        await new DatabaseMigrator(_database.ConnectionFactory, _database.BackupsDirectory, _clock).MigrateAsync(cancellationToken);

        Assert.Equal(["Alex 2026-12-28T10:00:00.000Z", "Lou 2026-12-28T10:00:00.001Z"], await _database.QueryStringsAsync("SELECT name || ' ' || updated_at FROM profiles ORDER BY position;"));
        Assert.Equal(["l 1"], await _database.QueryStringsAsync("SELECT profile_id || ' ' || is_child FROM games;"));
        Assert.Equal(Enumerable.Repeat("l", sentProfiles), await _database.QueryStringsAsync("SELECT record_id FROM sync_outbox;"));

        await _database.ExecuteAsync("DELETE FROM sync_outbox; UPDATE profiles SET color = 'gold' WHERE id = 'l';");
        Assert.Equal(Enumerable.Repeat("l", sentProfiles), await _database.QueryStringsAsync("SELECT record_id FROM sync_outbox;"));
    }

    [Fact]
    public async Task MigrateAsync_WhenTheDatabaseIsNewer_Refuses()
    {
        await _database.ExecuteAsync("PRAGMA user_version = 99;");

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            new DatabaseMigrator(_database.ConnectionFactory, _database.BackupsDirectory, _clock)
                .MigrateAsync(TestContext.Current.CancellationToken));
    }
}
