using MooltyZap.Core.Catalog;
using MooltyZap.Core.Data.Migrations;
using MooltyZap.Core.Profiles;
using MooltyZap.Tests.Data;

namespace MooltyZap.Tests.Profiles;

public sealed class ProfileRepositoryTests : IAsyncLifetime
{
    private readonly TemporaryDatabase _database = new();
    private readonly MutableTimeProvider _clock = new(new DateTimeOffset(2026, 12, 28, 10, 0, 0, TimeSpan.Zero));

    public async ValueTask InitializeAsync() =>
        await new DatabaseMigrator(_database.ConnectionFactory, _database.BackupsDirectory, _clock).MigrateAsync();

    public ValueTask DisposeAsync()
    {
        _database.Dispose();
        return ValueTask.CompletedTask;
    }

    [Fact]
    public async Task AddUpdateRemove_KeepTheList()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var repository = new ProfileRepository(_database.ConnectionFactory, _clock);

        var alex = await repository.AddAsync(new ProfileDraft(" Alex ", "red", false, MovieRegions.France), cancellationToken);
        var lou = await repository.AddAsync(new ProfileDraft("Lou", "blue", true, MovieRegions.Brazil), cancellationToken);
        await repository.UpdateAsync(alex.Id, new ProfileDraft("Alexis", "gold", false, MovieRegions.Italy), cancellationToken);

        var profiles = await repository.GetAllAsync(cancellationToken);
        Assert.Equal([("Alexis", "gold", false, "IT", 1), ("Lou", "blue", true, "BR", 2)],
            profiles.Select(profile => (profile.Name, profile.Color, profile.IsChild, profile.Region, profile.Position)));

        await repository.RemoveAsync(alex.Id, cancellationToken);
        Assert.Equal([lou.Id], (await repository.GetAllAsync(cancellationToken)).Select(profile => profile.Id));
    }

    [Theory]
    [InlineData(" ", "red", "FR")]
    [InlineData("Un prénom vraiment beaucoup trop long", "red", "FR")]
    [InlineData("Alex", "beige", "FR")]
    [InlineData("Alex", "red", "XX")]
    public async Task AddAsync_RefusesInvalidProfiles(string name, string color, string region) =>
        await Assert.ThrowsAnyAsync<ArgumentException>(() => new ProfileRepository(_database.ConnectionFactory, _clock)
            .AddAsync(new ProfileDraft(name, color, false, region), TestContext.Current.CancellationToken));
}
