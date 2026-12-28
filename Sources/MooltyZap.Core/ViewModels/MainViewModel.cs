using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace MooltyZap.Core.ViewModels;

public partial class MainViewModel : ObservableObject
{
    public MainViewModel(
        PlayersViewModel players,
        AppPreferences preferences,
        HomeViewModel home,
        GameViewModel game,
        ScoresViewModel scores,
        SettingsViewModel settings,
        AboutViewModel about)
    {
        ArgumentNullException.ThrowIfNull(players);

        Players = players;
        Preferences = preferences;
        Home = home;
        Game = game;
        Scores = scores;
        Settings = settings;
        About = about;
        Players.ActiveChanged += OnActiveProfileChanged;
    }

    public PlayersViewModel Players { get; }

    public AppPreferences Preferences { get; }

    public HomeViewModel Home { get; }

    public GameViewModel Game { get; }

    public ScoresViewModel Scores { get; }

    public SettingsViewModel Settings { get; }

    public AboutViewModel About { get; }

    [ObservableProperty]
    public partial AppScreen Screen { get; private set; }

    [ObservableProperty]
    public partial bool IsAboutVisible { get; private set; }

    [ObservableProperty]
    public partial bool IsWelcomeVisible { get; private set; }

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        await Players.ReloadAsync(cancellationToken);
        if (Players.Items.Count == 0)
        {
            Settings.Editor.PrepareNew([], RegionInfo.CurrentRegion);
            IsWelcomeVisible = true;
        }

        await RefreshAsync(cancellationToken);
    }

    public async Task RefreshAsync(CancellationToken cancellationToken = default)
    {
        await Home.RefreshAsync(cancellationToken);
        if (Screen == AppScreen.Scores)
        {
            await Scores.RefreshAsync(cancellationToken);
        }
    }

    [RelayCommand]
    public async Task PlayAsync()
    {
        if (Players.Active is not { } profile || !Home.HasPictures)
        {
            return;
        }

        await Game.StartAsync(profile);
        Screen = AppScreen.Game;
    }

    [RelayCommand]
    public async Task NavigateAsync(AppScreen screen)
    {
        if (screen == AppScreen.Game)
        {
            await PlayAsync();
            return;
        }

        await Game.QuitAsync();
        Settings.Close();
        Screen = screen;
        await RefreshAsync();
    }

    [RelayCommand]
    public void OpenAbout() => IsAboutVisible = true;

    [RelayCommand]
    public void CloseAbout() => IsAboutVisible = false;

    private async void OnActiveProfileChanged(object? sender, EventArgs e)
    {
        IsWelcomeVisible = IsWelcomeVisible && Players.Items.Count == 0;
        await RefreshAsync();
    }
}
