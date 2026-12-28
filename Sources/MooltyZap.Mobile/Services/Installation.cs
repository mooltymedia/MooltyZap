namespace MooltyZap.Mobile.Services;

public static class Installation
{
    private const string Key = "installation";

    public static string Id { get; } = Read();

#if ANDROID
    private static string Read()
    {
        var path = Path.Combine(Platform.AppContext.NoBackupFilesDir!.AbsolutePath, Key);
        if (File.Exists(path) && File.ReadAllText(path) is { Length: > 0 } value)
        {
            return value;
        }

        value = Guid.NewGuid().ToString("N");
        File.WriteAllText(path, value);
        return value;
    }
#elif IOS
    private static string Read()
    {
        var value = Preferences.Default.Get(Key, string.Empty);
        if (value.Length == 0)
        {
            value = Guid.NewGuid().ToString("N");
            Preferences.Default.Set(Key, value);
        }

        return value;
    }
#else
    private static string Read() => Environment.MachineName;
#endif
}
