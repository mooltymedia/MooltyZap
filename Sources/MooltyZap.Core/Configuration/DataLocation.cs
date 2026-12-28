namespace MooltyZap.Core.Configuration;

public static class DataLocation
{
    public static string Find(string homeDirectory, string? chosenDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(homeDirectory);

        var directory = string.IsNullOrWhiteSpace(chosenDirectory)
            ? new SettingsStore(Path.Combine(homeDirectory, SettingsStore.FileName)).Settings.DataDirectory
            : chosenDirectory;

        return string.IsNullOrWhiteSpace(directory)
            ? Path.GetFullPath(homeDirectory)
            : Path.GetFullPath(Environment.ExpandEnvironmentVariables(directory), Path.GetFullPath(homeDirectory));
    }
}
