using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MooltyZap.Core.Configuration;
using MooltyZap.Core.Localization;

namespace MooltyZap.Core.ViewModels;

public partial class AboutViewModel(AppDetails details, MooltyZapPaths paths, IShellLauncher launcher) : ObservableObject
{
    private const string TmdbAddress = "https://www.themoviedb.org";

    public string Name { get; } = details.Name;

    public string Version => TextFormat.Fill(Strings.About_Version, details.Version);

    public string Author { get; } = details.Author;

    public string Copyright { get; } = details.Copyright;

    public string Runtime { get; } = details.Runtime;

    public string DataDirectory { get; } = paths.DataDirectory;

    [RelayCommand]
    private void OpenTmdb() => launcher.Open(TmdbAddress);

    [RelayCommand]
    private void OpenDataDirectory()
    {
        if (Directory.Exists(DataDirectory))
        {
            launcher.Open(DataDirectory);
        }
    }
}
