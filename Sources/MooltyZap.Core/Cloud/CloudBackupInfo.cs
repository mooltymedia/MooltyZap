namespace MooltyZap.Core.Cloud;

public sealed record CloudBackupInfo(DateTimeOffset SavedAt, int SchemaVersion, int ProfileCount, int MovieCount, string Fingerprint);
