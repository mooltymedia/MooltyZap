using MooltyZap.Core.Configuration;

namespace MooltyZap.Tests.Configuration;

public sealed class DataLocationTests : IDisposable
{
    private readonly string _home = Directory.CreateTempSubdirectory("mooltyzap-tests-").FullName;

    public void Dispose() => Directory.Delete(_home, recursive: true);

    [Fact]
    public void Find_StaysNextToTheAppByDefault() => Assert.Equal(_home, DataLocation.Find(_home, null));

    [Fact]
    public void Find_FollowsTheInstallerSettings()
    {
        File.WriteAllText(Path.Combine(_home, SettingsStore.FileName), """{ "DataDirectory": "%TEMP%\\MooltyZap" }""");

        Assert.Equal(Path.Combine(Path.GetFullPath(Environment.ExpandEnvironmentVariables("%TEMP%")), "MooltyZap"), DataLocation.Find(_home, null));
        Assert.Equal(Path.Combine(_home, "Ailleurs"), DataLocation.Find(_home, "Ailleurs"));
    }

    [Fact]
    public void Save_KeepsTheChosenDirectory()
    {
        var path = Path.Combine(_home, SettingsStore.FileName);
        File.WriteAllText(path, """{ "DataDirectory": "Jeu" }""");

        var store = new SettingsStore(path);
        store.Settings.Sounds = false;
        store.Save();

        Assert.Equal(Path.Combine(_home, "Jeu"), DataLocation.Find(_home, null));
    }
}
