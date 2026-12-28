namespace MooltyZap.Core.Configuration;

public sealed class MemorySettingsStore(MooltyZapSettings settings) : ISettingsStore
{
    public MooltyZapSettings Settings { get; } = settings;

    public void Save()
    {
    }
}
