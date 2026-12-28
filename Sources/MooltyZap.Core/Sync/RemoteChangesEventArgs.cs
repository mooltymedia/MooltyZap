namespace MooltyZap.Core.Sync;

public sealed class RemoteChangesEventArgs(
    IReadOnlyList<string> profileIds,
    IReadOnlyDictionary<string, string>? replacedProfileIds = null) : EventArgs
{
    public IReadOnlyList<string> ProfileIds { get; } = profileIds;

    public IReadOnlyDictionary<string, string> ReplacedProfileIds { get; } = replacedProfileIds ?? new Dictionary<string, string>();
}
