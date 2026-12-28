using System.ComponentModel;
using MooltyZap.Core.ViewModels;

namespace MooltyZap.Mobile.Pages;

public partial class MainPage : ContentPage
{
    private readonly MainViewModel _main;

    public MainPage(MainViewModel main)
    {
        ArgumentNullException.ThrowIfNull(main);

        _main = main;
        InitializeComponent();
        BindingContext = main;
        main.PropertyChanged += OnMainChanged;
        ShowScreen();
    }

    public void Pause() => GameScreen.Pause();

    public void Resume() => GameScreen.Resume();

    public void Detach()
    {
        _main.PropertyChanged -= OnMainChanged;
        GameScreen.Detach();
        SettingsScreen.Detach();
    }

    protected override bool OnBackButtonPressed()
    {
        if (_main.IsAboutVisible)
        {
            _main.CloseAbout();
        }
        else if (_main.Settings.IsEditing)
        {
            _main.Settings.Close();
        }
        else if (_main.IsWelcomeVisible || _main.Screen == AppScreen.Home)
        {
            return base.OnBackButtonPressed();
        }
        else
        {
            _main.NavigateCommand.Execute(AppScreen.Home);
        }

        return true;
    }

    private void OnMainChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MainViewModel.Screen))
        {
            ShowScreen();
        }
    }

    private void ShowScreen()
    {
        HomeScreen.IsVisible = _main.Screen == AppScreen.Home;
        GameScreen.IsVisible = _main.Screen == AppScreen.Game;
        ScoresScreen.IsVisible = _main.Screen == AppScreen.Scores;
        SettingsScreen.IsVisible = _main.Screen == AppScreen.Settings;
    }
}
