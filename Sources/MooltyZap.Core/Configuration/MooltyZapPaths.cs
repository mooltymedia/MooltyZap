namespace MooltyZap.Core.Configuration;

public sealed class MooltyZapPaths
{
    public const string DatabaseFileName = "mooltyzap.db";

    public MooltyZapPaths(string dataDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(dataDirectory);

        DataDirectory = Path.GetFullPath(dataDirectory);
        DatabasePath = Path.Combine(DataDirectory, DatabaseFileName);
        BackupsDirectory = Path.Combine(DataDirectory, "Sauvegardes");
        SettingsPath = Path.Combine(DataDirectory, SettingsStore.FileName);
        LogsDirectory = Path.Combine(DataDirectory, "Journaux");
    }

    public string DataDirectory { get; }

    public string DatabasePath { get; }

    public string BackupsDirectory { get; }

    public string SettingsPath { get; }

    public string LogsDirectory { get; }

    public void EnsureDirectoriesExist()
    {
        Directory.CreateDirectory(DataDirectory);
        Directory.CreateDirectory(BackupsDirectory);
        Directory.CreateDirectory(LogsDirectory);
    }
}
