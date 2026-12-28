using MooltyZap.Core.Configuration;

namespace MooltyZap.Tests.Configuration;

public sealed class SettingsStoreTests : IDisposable
{
    private readonly DirectoryInfo _directory = Directory.CreateTempSubdirectory("mooltyzap-");

    private string FilePath => Path.Combine(_directory.FullName, SettingsStore.FileName);

    public void Dispose() => _directory.Delete(recursive: true);

    [Fact]
    public void Save_KeepsTheChoices()
    {
        var store = new SettingsStore(FilePath);
        store.Settings.Language = "it";
        store.Settings.Sounds = false;
        store.Save();

        var settings = new SettingsStore(FilePath).Settings;

        Assert.Equal("it", settings.Language);
        Assert.False(settings.Sounds);
        Assert.True(settings.Animations);
    }

    [Fact]
    public void ADamagedFile_GivesDefaultSettings()
    {
        File.WriteAllText(FilePath, "{ oops");

        Assert.True(new SettingsStore(FilePath).Settings.Sounds);
    }
}
