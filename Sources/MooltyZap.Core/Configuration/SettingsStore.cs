using System.Text.Json;
using System.Text.Json.Serialization;

namespace MooltyZap.Core.Configuration;

public interface ISettingsStore
{
    MooltyZapSettings Settings { get; }

    void Save();
}

public sealed class SettingsStore : ISettingsStore
{
    public const string FileName = "config.json";

    private readonly Lock _lock = new();
    private readonly string _filePath;

    public SettingsStore(string filePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);

        _filePath = filePath;
        Settings = Load(filePath);
    }

    public MooltyZapSettings Settings { get; }

    public void Save()
    {
        lock (_lock)
        {
            var temporaryPath = $"{_filePath}.tmp";
            File.WriteAllText(temporaryPath, JsonSerializer.Serialize(Settings, SettingsJsonContext.Default.MooltyZapSettings));
            File.Move(temporaryPath, _filePath, overwrite: true);
        }
    }

    private static MooltyZapSettings Load(string filePath)
    {
        if (!File.Exists(filePath))
        {
            return new MooltyZapSettings();
        }

        try
        {
            return JsonSerializer.Deserialize(File.ReadAllText(filePath), SettingsJsonContext.Default.MooltyZapSettings) ?? new MooltyZapSettings();
        }
        catch (JsonException)
        {
            return new MooltyZapSettings();
        }
    }
}

[JsonSourceGenerationOptions(WriteIndented = true, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(MooltyZapSettings))]
internal sealed partial class SettingsJsonContext : JsonSerializerContext;
