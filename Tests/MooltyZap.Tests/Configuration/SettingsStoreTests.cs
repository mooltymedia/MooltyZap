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
        store.Settings.OpenRound = new OpenRound("g1", 3, "Q42", 2, new DateTimeOffset(2026, 12, 28, 22, 0, 0, TimeSpan.Zero));
        store.Save();

        var settings = new SettingsStore(FilePath).Settings;

        Assert.Equal("it", settings.Language);
        Assert.False(settings.Sounds);
        Assert.True(settings.Animations);
        Assert.Equal(store.Settings.OpenRound, settings.OpenRound);
    }

    [Fact]
    public void ADamagedFile_GivesDefaultSettings()
    {
        File.WriteAllText(FilePath, "{ oops");

        Assert.True(new SettingsStore(FilePath).Settings.Sounds);
    }
}
