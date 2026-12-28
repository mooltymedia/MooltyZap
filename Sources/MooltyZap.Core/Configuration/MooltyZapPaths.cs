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
    }

    public string DataDirectory { get; }

    public string DatabasePath { get; }

    public string BackupsDirectory { get; }

    public void EnsureDirectoriesExist()
    {
        Directory.CreateDirectory(DataDirectory);
        Directory.CreateDirectory(BackupsDirectory);
    }
}
