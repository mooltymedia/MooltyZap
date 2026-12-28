namespace MooltyZap.Core.Profiles;

public sealed record Profile
{
    public required string Id { get; init; }

    public required string Name { get; init; }

    public required string Color { get; init; }

    public bool IsChild { get; init; }

    public required string Region { get; init; }

    public int Position { get; init; }
}
