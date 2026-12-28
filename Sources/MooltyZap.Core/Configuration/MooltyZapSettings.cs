namespace MooltyZap.Core.Configuration;

public sealed class MooltyZapSettings
{
    public string Language { get; set; } = string.Empty;

    public bool Sounds { get; set; } = true;

    public bool Animations { get; set; } = true;

    public string ActiveProfileId { get; set; } = string.Empty;
}
