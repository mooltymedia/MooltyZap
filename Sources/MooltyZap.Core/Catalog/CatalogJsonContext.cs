using System.Text.Json.Serialization;

namespace MooltyZap.Core.Catalog;

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(List<Movie>))]
internal sealed partial class CatalogJsonContext : JsonSerializerContext;
