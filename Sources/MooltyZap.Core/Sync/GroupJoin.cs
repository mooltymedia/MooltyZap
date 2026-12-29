namespace MooltyZap.Core.Sync;

public enum JoinOutcome
{
    Ready,
    UnknownCode,
    NoAnswer,
    Offline,
    Failed,
}

public sealed record SharedProfile(string Id, string Name, int MovieCount);

public sealed record LocalProfile
{
    public required string Id { get; init; }

    public required string Name { get; init; }

    public int MovieCount { get; init; }
}

public sealed record JoinResult(JoinOutcome Outcome, GroupJoin? Group = null);

public sealed class GroupJoin
{
    private readonly HashSet<string> _deletedProfileIds;

    internal GroupJoin(string groupId, byte[] groupKey, IReadOnlyList<SyncRecord> records, long cursor, IReadOnlyList<LocalProfile> localProfiles)
    {
        GroupId = groupId;
        GroupKey = groupKey;
        Records = [.. records.Where(record => record.IsValid)];
        Cursor = cursor;

        _deletedProfileIds = Records
            .Where(record => record.Entity == SyncRecord.Profile && record.IsDeleted == true)
            .Select(record => record.Id)
            .ToHashSet(StringComparer.Ordinal);
        SharedProfiles = ReadSharedProfiles();
        AvailableProfiles = [.. SharedProfiles.Where(shared => localProfiles.All(profile => profile.Id != shared.Id))];
        ProfilesToPlace = [.. localProfiles.Where(profile => AvailableProfiles.Count > 0 && SharedProfiles.All(shared => shared.Id != profile.Id))];
    }

    public IReadOnlyList<SharedProfile> SharedProfiles { get; }

    public IReadOnlyList<SharedProfile> AvailableProfiles { get; }

    public IReadOnlyList<LocalProfile> ProfilesToPlace { get; }

    internal string GroupId { get; }

    internal byte[] GroupKey { get; }

    internal IReadOnlyList<SyncRecord> Records { get; }

    internal long Cursor { get; }

    internal bool IsDeleted(string profileId) => _deletedProfileIds.Contains(profileId);

    private List<SharedProfile> ReadSharedProfiles()
    {
        var rounds = Records
            .Where(record => record.Entity == SyncRecord.Round)
            .DistinctBy(record => (record.Id, record.ProfileId))
            .CountBy(record => record.ProfileId!, StringComparer.Ordinal)
            .ToDictionary(StringComparer.Ordinal);

        return [.. Records
            .Where(record => record.Entity == SyncRecord.Profile && !_deletedProfileIds.Contains(record.Id))
            .GroupBy(record => record.Id, StringComparer.Ordinal)
            .Select(versions => versions.MaxBy(record => record.UpdatedAt, StringComparer.Ordinal)!)
            .Select(profile => new SharedProfile(profile.Id, profile.Name!, rounds.GetValueOrDefault(profile.Id)))];
    }
}
