using System.Text.Json.Serialization;

namespace MooltyZap.Core.Cloud;

[JsonSerializable(typeof(CloudBackupInfo))]
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
internal sealed partial class CloudBackupJsonContext : JsonSerializerContext;
