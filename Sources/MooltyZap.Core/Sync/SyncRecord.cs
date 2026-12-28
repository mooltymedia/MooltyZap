using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using MooltyZap.Core.Game;
using MooltyZap.Core.Profiles;

namespace MooltyZap.Core.Sync;

public sealed record SyncRecord
{
    public const string Profile = "profile";
    public const string Round = "round";

    public string Entity { get; init; } = string.Empty;

    public string Id { get; init; } = string.Empty;

    public bool? IsDeleted { get; init; }

    public string? Name { get; init; }

    public string? Color { get; init; }

    public bool? IsChild { get; init; }

    public string? Region { get; init; }

    public string? UpdatedAt { get; init; }

    public string? ProfileId { get; init; }

    public string? StartedAt { get; init; }

    public string? FinishedAt { get; init; }

    public string? MovieId { get; init; }

    public int? Stars { get; init; }

    public string? Outcome { get; init; }

    public int? Attempts { get; init; }

    public int? Points { get; init; }

    public string? PlayedAt { get; init; }

    [JsonIgnore]
    public string GameId => Id.Split(':')[0];

    [JsonIgnore]
    public int Position => Id.Split(':') is [_, var position] && int.TryParse(position, NumberStyles.None, CultureInfo.InvariantCulture, out var value) ? value : 0;

    [JsonIgnore]
    public bool IsValid => Id.Length > 0 && Entity switch
    {
        Profile => IsDeleted == true
            || (Name?.Trim().Length is >= 1 and <= ProfileRepository.MaxNameLength
                && Color is { Length: > 0 }
                && IsChild is not null
                && Region is { Length: > 0 }
                && IsTime(UpdatedAt)),
        Round => GameId.Length > 0
            && Position > 0
            && ProfileId is { Length: > 0 }
            && IsChild is not null
            && IsTime(StartedAt)
            && (FinishedAt is null || IsTime(FinishedAt))
            && MovieId is { Length: > 0 }
            && Stars is >= 1 and <= 3
            && Enum.TryParse<RoundOutcome>(Outcome, out _)
            && Attempts is >= 0 and <= 3
            && Points is not null
            && IsTime(PlayedAt),
        _ => false,
    };

    public static SyncRecord? FromJson(ReadOnlySpan<byte> json)
    {
        try
        {
            return JsonSerializer.Deserialize(json, SyncJsonContext.Default.SyncRecord);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    public byte[] ToJson() => JsonSerializer.SerializeToUtf8Bytes(this, SyncJsonContext.Default.SyncRecord);

    private static bool IsTime(string? value) => DateTimeOffset.TryParse(value, CultureInfo.InvariantCulture, out _);
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(SyncRecord))]
internal sealed partial class SyncJsonContext : JsonSerializerContext;
