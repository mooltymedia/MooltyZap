using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MooltyZap.Core.Sync;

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
        AboutViewModel about,
        DeviceLinkViewModel devices)
    {
        ArgumentNullException.ThrowIfNull(players);

        Players = players;
        Preferences = preferences;
        Home = home;
        Game = game;
        Scores = scores;
        Settings = settings;
        About = about;
        Devices = devices;
        Players.ActiveChanged += OnActiveProfileChanged;
    }

    public PlayersViewModel Players { get; }

    public AppPreferences Preferences { get; }

    public HomeViewModel Home { get; }

    public GameViewModel Game { get; }

    public ScoresViewModel Scores { get; }

    public SettingsViewModel Settings { get; }

    public AboutViewModel About { get; }

    public DeviceLinkViewModel Devices { get; }

    [ObservableProperty]
    public partial AppScreen Screen { get; private set; }

    [ObservableProperty]
    public partial bool IsAboutVisible { get; private set; }

    [ObservableProperty]
    public partial bool IsWelcomeVisible { get; private set; }

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        await Game.SkipForgottenRoundAsync(cancellationToken);
        await Players.ReloadAsync(cancellationToken);
        WelcomeIfEmpty();
        await RefreshAsync(cancellationToken);
    }

    public async Task ApplyRemoteChangesAsync(IReadOnlyDictionary<string, string> replacedProfileIds, CancellationToken cancellationToken = default)
    {
        Players.Follow(replacedProfileIds);
        await Players.ReloadAsync(cancellationToken);
        WelcomeIfEmpty();
    }

    public async Task RefreshAsync(CancellationToken cancellationToken = default)
    {
        Devices.Refresh();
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
        WelcomeIfEmpty();
        await RefreshAsync();
    }

    [RelayCommand]
    public async Task OpenProfileAsync(ProfileItem? item)
    {
        if (item is { IsActive: false })
        {
            Players.Select(item);
        }
        else if (item is not null)
        {
            await NavigateAsync(AppScreen.Settings);
        }
    }

    [RelayCommand]
    public void OpenAbout() => IsAboutVisible = true;

    [RelayCommand]
    public void CloseAbout() => IsAboutVisible = false;

    private void WelcomeIfEmpty()
    {
        if (Players.Items.Count == 0 && !IsWelcomeVisible && Screen != AppScreen.Game)
        {
            Settings.Editor.PrepareNew([], RegionInfo.CurrentRegion);
            IsWelcomeVisible = true;
        }
    }

    private async void OnActiveProfileChanged(object? sender, EventArgs e)
    {
        IsWelcomeVisible = IsWelcomeVisible && Players.Items.Count == 0;
        await RefreshAsync();
    }
}
