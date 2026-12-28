namespace MooltyZap.Core.Configuration;

public sealed class MooltyZapSettings
{
    public string? DataDirectory { get; set; }

    public string Language { get; set; } = string.Empty;

    public bool Sounds { get; set; } = true;

    public bool Animations { get; set; } = true;

    public bool CheckForUpdates { get; set; } = true;

    public string ActiveProfileId { get; set; } = string.Empty;

    public bool IsBackupAnswered { get; set; }

    public bool IsBackupPaused { get; set; }

    public bool IsBackupRefused { get; set; }

    public OpenRound? OpenRound { get; set; }
}
