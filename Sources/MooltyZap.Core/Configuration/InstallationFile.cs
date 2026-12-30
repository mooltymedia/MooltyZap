namespace MooltyZap.Core.Configuration;

public static class InstallationFile
{
    public const string FileName = "installation.txt";

    public static string ReadOrCreate(string dataDirectory)
    {
        var path = Path.Combine(dataDirectory, FileName);
        if (File.Exists(path) && File.ReadAllText(path).Trim() is { Length: > 0 } known)
        {
            return known;
        }

        var id = Guid.NewGuid().ToString("N");
        Directory.CreateDirectory(dataDirectory);
        File.WriteAllText(path, id);
        return id;
    }
}
