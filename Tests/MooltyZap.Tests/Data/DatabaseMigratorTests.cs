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
            ["games", "profiles", "rounds"],
            await _database.QueryStringsAsync(
                "SELECT name FROM sqlite_schema WHERE type = 'table' AND name NOT LIKE 'sqlite_%' ORDER BY name;"));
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
