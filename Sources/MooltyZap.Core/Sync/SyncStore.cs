using System.Data.Common;
using Dapper;
using Microsoft.Data.Sqlite;
using MooltyZap.Core.Catalog;
using MooltyZap.Core.Data;

namespace MooltyZap.Core.Sync;

public sealed class SyncStore(ISqliteConnectionFactory connectionFactory, TimeProvider timeProvider) : ISyncStore
{
    public const string BackupLabel = "avant-liaison";

    private const string ForgetLinkSql =
        """
        UPDATE sync_state
        SET group_id = NULL, group_key = NULL, cursor = 0, cursor_proof = NULL, is_tracking = 0, last_synced_at = NULL;
        DELETE FROM sync_outbox;
        """;

    private const string SelectProfilesSql =
        "SELECT 'profile' AS entity, id, name, color, 0 AS is_child, region, updated_at FROM profiles";

    private const string SelectDeletedProfilesSql = "SELECT 'profile' AS entity, id, 1 AS is_deleted FROM deleted_profiles";

    private const string SelectRoundsSql =
        """
        SELECT 'round' AS entity, r.game_id || ':' || r.position AS id, g.profile_id, g.is_child, g.started_at, g.finished_at,
               r.movie_id, r.stars, r.outcome, r.attempts, r.points, r.played_at
        FROM rounds r
        JOIN games g ON g.id = r.game_id
        """;

    private const string EnqueueEverythingSql =
        """
        DELETE FROM sync_outbox;
        INSERT INTO sync_outbox (entity, record_id) SELECT 'profile', id FROM profiles ORDER BY position, id;
        INSERT INTO sync_outbox (entity, record_id) SELECT 'profile', id FROM deleted_profiles;
        INSERT INTO sync_outbox (entity, record_id)
        SELECT 'round', r.game_id || ':' || r.position
        FROM rounds r JOIN games g ON g.id = r.game_id
        ORDER BY g.started_at, g.id, r.position;
        """;

    private const string MergeProfileSql =
        """
        INSERT INTO profiles (id, name, color, region, position, created_at, updated_at)
        VALUES (@Id, @Name, @Color, @Region, (SELECT COALESCE(MAX(position), 0) + 1 FROM profiles), @UpdatedAt, @UpdatedAt)
        ON CONFLICT (id) DO UPDATE
        SET name = excluded.name, color = excluded.color, region = excluded.region, updated_at = excluded.updated_at
        WHERE (excluded.updated_at, excluded.name, excluded.color, excluded.region)
            > (profiles.updated_at, profiles.name, profiles.color, profiles.region);
        """;

    private const string MergeGameSql =
        """
        INSERT INTO games (id, profile_id, is_child, started_at, finished_at)
        SELECT @GameId, @ProfileId, COALESCE(@IsChild, 0), @StartedAt, @FinishedAt
        WHERE EXISTS (SELECT 1 FROM profiles WHERE id = @ProfileId)
        ON CONFLICT (id) DO UPDATE SET finished_at = COALESCE(games.finished_at, excluded.finished_at);
        """;

    private const string MergeRoundSql =
        """
        INSERT INTO rounds (game_id, position, movie_id, stars, outcome, attempts, points, played_at)
        SELECT @GameId, @Position, @MovieId, @Stars, @Outcome, @Attempts, @Points, @PlayedAt
        WHERE EXISTS (SELECT 1 FROM games WHERE id = @GameId AND profile_id = @ProfileId)
        ON CONFLICT (game_id, position) DO NOTHING;
        """;

    private const string MoveProfileSql =
        """
        INSERT OR IGNORE INTO profiles (id, name, color, region, position, created_at, updated_at)
        SELECT @NewId, name, color, region, position, created_at, COALESCE(@UpdatedAt, updated_at) FROM profiles WHERE id = @OldId;
        UPDATE games SET profile_id = @NewId WHERE profile_id = @OldId;
        DELETE FROM profiles WHERE id = @OldId;
        """;

    public async Task<SyncState> GetStateAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken);

        var row = await connection.QuerySingleAsync<StateRow>(new CommandDefinition(
            "SELECT device_id, group_id, group_key, cursor, cursor_proof, last_synced_at FROM sync_state;",
            cancellationToken: cancellationToken));
        return new SyncState(row.DeviceId, row.GroupId, row.GroupKey, row.Cursor, row.CursorProof, row.LastSyncedAt);
    }

    public Task IdentifyDeviceAsync(string location, CancellationToken cancellationToken = default) => ExecuteAsync(
        """
        UPDATE sync_state
        SET device_id = CASE WHEN device_location IS NULL THEN device_id ELSE lower(hex(randomblob(16))) END,
            device_location = @Location
        WHERE device_location IS NOT @Location;
        """,
        new { Location = location },
        cancellationToken);

    public async Task<IReadOnlyList<LocalProfile>> ReadLocalProfilesAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken);

        return await ReadLocalProfilesAsync(connection, null, cancellationToken);
    }

    public async Task<int> CountPendingAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken);

        return await connection.ExecuteScalarAsync<int>(new CommandDefinition("SELECT COUNT(*) FROM sync_outbox;", cancellationToken: cancellationToken));
    }

    public async Task BackUpAsync(string backupsDirectory, CancellationToken cancellationToken = default)
    {
        await using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken);

        DatabaseBackup.Create(connection, backupsDirectory, BackupLabel, timeProvider);
    }

    public Task StartAsync(string groupId, byte[] groupKey, CancellationToken cancellationToken = default) => InTransactionAsync(
        async (connection, transaction) =>
        {
            await connection.ExecuteAsync(new CommandDefinition(
                "UPDATE sync_state SET is_tracking = 0; DELETE FROM deleted_profiles;" + EnqueueEverythingSql,
                transaction: transaction,
                cancellationToken: cancellationToken));
            await SaveLinkAsync(connection, transaction, groupId, groupKey, 0, null, cancellationToken);
            return true;
        },
        cancellationToken);

    public Task<bool> RestartAsync(string groupId, CancellationToken cancellationToken = default) => InTransactionAsync(
        async (connection, transaction) =>
        {
            var isCurrent = await connection.ExecuteAsync(new CommandDefinition(
                "UPDATE sync_state SET cursor = 0, cursor_proof = NULL WHERE group_id = @GroupId;",
                new { GroupId = groupId },
                transaction,
                cancellationToken: cancellationToken)) > 0;
            if (isCurrent)
            {
                await connection.ExecuteAsync(new CommandDefinition(EnqueueEverythingSql, transaction: transaction, cancellationToken: cancellationToken));
            }

            return isCurrent;
        },
        cancellationToken);

    public Task<IReadOnlyDictionary<string, string>> JoinAsync(
        GroupJoin group,
        IReadOnlyDictionary<string, string> sharedProfileIds,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(group);
        ArgumentNullException.ThrowIfNull(sharedProfileIds);

        return InTransactionAsync(
            async (connection, transaction) =>
            {
                await connection.ExecuteAsync(new CommandDefinition(
                    "UPDATE sync_state SET is_tracking = 0; DELETE FROM sync_outbox; DELETE FROM deleted_profiles;",
                    transaction: transaction,
                    cancellationToken: cancellationToken));

                var replaced = await PlaceProfilesAsync(connection, transaction, group, sharedProfileIds, cancellationToken);
                await MergeAsync(connection, transaction, group.Records, cancellationToken);
                await EnqueueMissingAsync(connection, transaction, group.Records, cancellationToken);
                await SaveLinkAsync(connection, transaction, group.GroupId, group.GroupKey, group.Cursor, timeProvider.GetUtcNow(), cancellationToken);
                return replaced;
            },
            cancellationToken);
    }

    public Task LeaveAsync(CancellationToken cancellationToken = default) => ExecuteAsync(ForgetLinkSql, null, cancellationToken);

    public async Task<OutboxBatch> ReadOutboxAsync(int limit, CancellationToken cancellationToken = default)
    {
        await using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

        var entries = (await connection.QueryAsync<OutboxRow>(new CommandDefinition(
            "SELECT seq, entity, record_id FROM sync_outbox ORDER BY seq LIMIT @Limit;",
            new { Limit = limit },
            transaction,
            cancellationToken: cancellationToken))).ToList();
        if (entries.Count == 0)
        {
            return new OutboxBatch(0, []);
        }

        var ids = entries.ToLookup(entry => entry.Entity, entry => entry.RecordId, StringComparer.Ordinal);
        var profileIds = ids[SyncRecord.Profile].Distinct(StringComparer.Ordinal).ToList();
        var roundIds = ids[SyncRecord.Round].ToHashSet(StringComparer.Ordinal);
        var gameIds = roundIds.Select(id => id.Split(':')[0]).Distinct(StringComparer.Ordinal).ToList();

        var records = new List<SyncRecord>();
        if (profileIds.Count > 0)
        {
            records.AddRange(await QueryAsync(connection, transaction, SelectProfilesSql + " WHERE id IN @Ids;", profileIds, cancellationToken));
            records.AddRange(await QueryAsync(connection, transaction, SelectDeletedProfilesSql + " WHERE id IN @Ids;", profileIds, cancellationToken));
        }

        if (gameIds.Count > 0)
        {
            var rounds = await QueryAsync(connection, transaction, SelectRoundsSql + " WHERE r.game_id IN @Ids;", gameIds, cancellationToken);
            records.AddRange(rounds.Where(round => roundIds.Contains(round.Id)));
        }

        return new OutboxBatch(entries[^1].Seq, records);
    }

    public Task AcknowledgeAsync(long lastSeq, CancellationToken cancellationToken = default) =>
        ExecuteAsync("DELETE FROM sync_outbox WHERE seq <= @LastSeq;", new { LastSeq = lastSeq }, cancellationToken);

    public Task SaveCursorProofAsync(string groupId, long cursor, byte[] proof, CancellationToken cancellationToken = default) => ExecuteAsync(
        "UPDATE sync_state SET cursor_proof = @Proof WHERE group_id = @GroupId AND cursor = @Cursor;",
        new { GroupId = groupId, Cursor = cursor, Proof = proof },
        cancellationToken);

    public Task<IReadOnlyList<string>> ApplyAsync(
        string groupId,
        IReadOnlyList<SyncRecord> records,
        long cursor,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(records);

        return InTransactionAsync<IReadOnlyList<string>>(
            async (connection, transaction) =>
            {
                var isCurrent = await connection.ExecuteAsync(new CommandDefinition(
                    "UPDATE sync_state SET is_tracking = 0 WHERE group_id = @GroupId;",
                    new { GroupId = groupId },
                    transaction,
                    cancellationToken: cancellationToken)) > 0;
                if (!isCurrent)
                {
                    return [];
                }

                var changedProfileIds = await MergeAsync(connection, transaction, records, cancellationToken);
                await connection.ExecuteAsync(new CommandDefinition(
                    """
                    UPDATE sync_state
                    SET is_tracking = 1,
                        cursor_proof = CASE WHEN @Cursor > cursor THEN NULL ELSE cursor_proof END,
                        cursor = MAX(cursor, @Cursor),
                        last_synced_at = @Now;
                    """,
                    new { Cursor = cursor, Now = timeProvider.GetUtcNow() },
                    transaction,
                    cancellationToken: cancellationToken));
                return changedProfileIds;
            },
            cancellationToken);
    }

    private static async Task<IReadOnlyList<string>> MergeAsync(
        SqliteConnection connection,
        DbTransaction transaction,
        IReadOnlyList<SyncRecord> records,
        CancellationToken cancellationToken)
    {
        var changed = new HashSet<string>(StringComparer.Ordinal);
        var valid = records.Where(record => record.IsValid).ToList();
        var profiles = valid
            .Where(record => record.Entity == SyncRecord.Profile)
            .Select(record => record with { Region = MovieRegions.FromCode(record.Region) })
            .ToList();

        foreach (var profile in profiles.Where(profile => profile.IsDeleted == true))
        {
            await RunAsync("INSERT OR IGNORE INTO deleted_profiles (id) VALUES (@Id);", profile);
            if (await RunAsync("DELETE FROM profiles WHERE id = @Id;", profile) > 0)
            {
                changed.Add(profile.Id);
            }
        }

        var deleted = (await connection.QueryAsync<string>(new CommandDefinition(
            "SELECT id FROM deleted_profiles;", transaction: transaction, cancellationToken: cancellationToken))).ToHashSet(StringComparer.Ordinal);

        foreach (var profile in profiles.Where(profile => !deleted.Contains(profile.Id)))
        {
            if (await RunAsync(MergeProfileSql, profile) > 0)
            {
                changed.Add(profile.Id);
            }
        }

        foreach (var round in valid.Where(record => record.Entity == SyncRecord.Round && !deleted.Contains(record.ProfileId!)))
        {
            await RunAsync(MergeGameSql, round);
            if (await RunAsync(MergeRoundSql, round) > 0)
            {
                changed.Add(round.ProfileId!);
            }
        }

        return [.. changed];

        Task<int> RunAsync(string sql, SyncRecord record) =>
            connection.ExecuteAsync(new CommandDefinition(sql, record, transaction, cancellationToken: cancellationToken));
    }

    private static async Task<IReadOnlyList<LocalProfile>> ReadLocalProfilesAsync(
        SqliteConnection connection,
        DbTransaction? transaction,
        CancellationToken cancellationToken)
    {
        var profiles = await connection.QueryAsync<LocalProfile>(new CommandDefinition(
            """
            SELECT p.id, p.name,
                   (SELECT COUNT(*) FROM rounds r JOIN games g ON g.id = r.game_id WHERE g.profile_id = p.id) AS movie_count
            FROM profiles p
            ORDER BY p.position, p.id;
            """,
            transaction: transaction,
            cancellationToken: cancellationToken));

        return [.. profiles];
    }

    private static async Task<IReadOnlyDictionary<string, string>> PlaceProfilesAsync(
        SqliteConnection connection,
        DbTransaction transaction,
        GroupJoin group,
        IReadOnlyDictionary<string, string> sharedProfileIds,
        CancellationToken cancellationToken)
    {
        var replaced = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var profile in await ReadLocalProfilesAsync(connection, transaction, cancellationToken))
        {
            var sharedProfileId = sharedProfileIds.GetValueOrDefault(profile.Id);
            if (sharedProfileId is null && !group.IsDeleted(profile.Id))
            {
                continue;
            }

            var newId = sharedProfileId ?? Guid.NewGuid().ToString("N");
            await connection.ExecuteAsync(new CommandDefinition(
                MoveProfileSql,
                new { OldId = profile.Id, NewId = newId, UpdatedAt = sharedProfileId is null ? null : DapperConfiguration.FormatUtc(DateTimeOffset.UnixEpoch) },
                transaction,
                cancellationToken: cancellationToken));
            replaced[profile.Id] = newId;
        }

        return replaced;
    }

    private static async Task EnqueueMissingAsync(
        SqliteConnection connection,
        DbTransaction transaction,
        IReadOnlyList<SyncRecord> received,
        CancellationToken cancellationToken)
    {
        var knownProfiles = received.Where(record => record.Entity == SyncRecord.Profile).Select(record => record with { IsChild = false }).ToHashSet();
        var knownRounds = received.Where(record => record.Entity == SyncRecord.Round).Select(record => (record.Id, record.ProfileId)).ToHashSet();
        var profiles = await QueryAsync(connection, transaction, SelectProfilesSql + " ORDER BY position, id;", null, cancellationToken);
        var rounds = await QueryAsync(connection, transaction, SelectRoundsSql + " ORDER BY g.started_at, g.id, r.position;", null, cancellationToken);

        await connection.ExecuteAsync(new CommandDefinition(
            "INSERT INTO sync_outbox (entity, record_id) VALUES (@Entity, @Id);",
            profiles.Where(profile => !knownProfiles.Contains(profile)).Concat(rounds.Where(round => !knownRounds.Contains((round.Id, round.ProfileId)))),
            transaction,
            cancellationToken: cancellationToken));
    }

    private static Task<IEnumerable<SyncRecord>> QueryAsync(
        SqliteConnection connection,
        DbTransaction transaction,
        string sql,
        IReadOnlyList<string>? recordIds,
        CancellationToken cancellationToken) => connection.QueryAsync<SyncRecord>(new CommandDefinition(
            sql, recordIds is null ? null : new { Ids = recordIds }, transaction, cancellationToken: cancellationToken));

    private static Task<int> SaveLinkAsync(
        SqliteConnection connection,
        DbTransaction transaction,
        string groupId,
        byte[] groupKey,
        long cursor,
        DateTimeOffset? syncedAt,
        CancellationToken cancellationToken) => connection.ExecuteAsync(new CommandDefinition(
            """
            UPDATE sync_state
            SET group_id = @GroupId, group_key = @GroupKey, cursor = @Cursor, cursor_proof = NULL, is_tracking = 1, last_synced_at = @SyncedAt;
            """,
            new { GroupId = groupId, GroupKey = groupKey, Cursor = cursor, SyncedAt = syncedAt },
            transaction,
            cancellationToken: cancellationToken));

    private async Task ExecuteAsync(string sql, object? parameters, CancellationToken cancellationToken)
    {
        await using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken);

        await connection.ExecuteAsync(new CommandDefinition(sql, parameters, cancellationToken: cancellationToken));
    }

    private async Task<T> InTransactionAsync<T>(Func<SqliteConnection, DbTransaction, Task<T>> action, CancellationToken cancellationToken)
    {
        await using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

        var result = await action(connection, transaction);
        await transaction.CommitAsync(cancellationToken);
        return result;
    }

    private sealed class StateRow
    {
        public required string DeviceId { get; init; }

        public string? GroupId { get; init; }

        public byte[]? GroupKey { get; init; }

        public long Cursor { get; init; }

        public byte[]? CursorProof { get; init; }

        public DateTimeOffset? LastSyncedAt { get; init; }
    }

    private sealed class OutboxRow
    {
        public long Seq { get; init; }

        public required string Entity { get; init; }

        public required string RecordId { get; init; }
    }
}
