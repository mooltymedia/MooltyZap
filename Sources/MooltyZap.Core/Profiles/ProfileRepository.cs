using Dapper;
using MooltyZap.Core.Catalog;
using MooltyZap.Core.Data;

namespace MooltyZap.Core.Profiles;

public sealed class ProfileRepository(ISqliteConnectionFactory connectionFactory, TimeProvider timeProvider) : IProfileRepository
{
    public const int MaxNameLength = 30;

    public async Task<IReadOnlyList<Profile>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken);

        var profiles = await connection.QueryAsync<Profile>(new CommandDefinition(
            "SELECT id, name, color, is_child, region, position FROM profiles ORDER BY position, id;",
            cancellationToken: cancellationToken));

        return [.. profiles];
    }

    public async Task<Profile> AddAsync(ProfileDraft draft, CancellationToken cancellationToken = default)
    {
        var clean = Clean(draft);
        await using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken);

        return await connection.QuerySingleAsync<Profile>(new CommandDefinition(
            """
            INSERT INTO profiles (id, name, color, is_child, region, position, created_at, updated_at)
            VALUES (@Id, @Name, @Color, @IsChild, @Region, (SELECT COALESCE(MAX(position), 0) + 1 FROM profiles), @Timestamp, @Timestamp)
            RETURNING id, name, color, is_child, region, position;
            """,
            new { Id = Guid.NewGuid().ToString("N"), clean.Name, clean.Color, clean.IsChild, clean.Region, Timestamp = timeProvider.GetUtcNow() },
            cancellationToken: cancellationToken));
    }

    public async Task UpdateAsync(string profileId, ProfileDraft draft, CancellationToken cancellationToken = default)
    {
        var clean = Clean(draft);
        await using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken);

        await connection.ExecuteAsync(new CommandDefinition(
            """
            UPDATE profiles
            SET name = @Name, color = @Color, is_child = @IsChild, region = @Region,
                updated_at = MAX(@Timestamp, strftime('%Y-%m-%dT%H:%M:%fZ', updated_at, '+0.001 seconds'))
            WHERE id = @ProfileId;
            """,
            new { ProfileId = profileId, clean.Name, clean.Color, clean.IsChild, clean.Region, Timestamp = timeProvider.GetUtcNow() },
            cancellationToken: cancellationToken));
    }

    public async Task RemoveAsync(string profileId, CancellationToken cancellationToken = default)
    {
        await using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken);

        await connection.ExecuteAsync(new CommandDefinition(
            "DELETE FROM profiles WHERE id = @ProfileId;",
            new { ProfileId = profileId },
            cancellationToken: cancellationToken));
    }

    private static ProfileDraft Clean(ProfileDraft draft)
    {
        ArgumentNullException.ThrowIfNull(draft);
        ArgumentException.ThrowIfNullOrWhiteSpace(draft.Name);

        var clean = draft with { Name = draft.Name.Trim() };
        if (clean.Name.Length > MaxNameLength)
        {
            throw new ArgumentException($"A profile name cannot exceed {MaxNameLength} characters.", nameof(draft));
        }

        if (!ProfileColors.IsKnown(clean.Color))
        {
            throw new ArgumentException($"Unknown profile color '{clean.Color}'.", nameof(draft));
        }

        return MovieRegions.IsKnown(clean.Region)
            ? clean
            : throw new ArgumentException($"Unknown movie region '{clean.Region}'.", nameof(draft));
    }
}
