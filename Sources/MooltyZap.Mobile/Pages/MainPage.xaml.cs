using System.ComponentModel;
using MooltyZap.Core.Cloud;
using MooltyZap.Core.ViewModels;

namespace MooltyZap.Mobile.Pages;

public partial class MainPage : ContentPage
{
    private readonly MainViewModel _main;
    private readonly CloudBackupViewModel _backup;

    public MainPage(MainViewModel main, CloudRestoreViewModel restore, CloudBackupViewModel backup)
    {
        ArgumentNullException.ThrowIfNull(main);
        ArgumentNullException.ThrowIfNull(backup);

        _main = main;
        _backup = backup;
        InitializeComponent();
        BindingContext = main;
        RestoreSheet.BindingContext = restore;
        LockedPanel.BindingContext = restore;
        BackupSheet.BindingContext = backup;
        SettingsScreen.ShowDevices(main.Devices);
        SettingsScreen.ShowBackup(backup);
        main.PropertyChanged += OnMainChanged;
        ShowScreen();
    }

    public void Pause()
    {
        Film.Pause();
        GameScreen.Pause();
        DevicesScreen.Pause();
    }

    public void Resume()
    {
        MoveFilm();
        GameScreen.Resume();
        DevicesScreen.Resume();
    }

    public void Detach()
    {
        Film.Detach();
        _main.PropertyChanged -= OnMainChanged;
        GameScreen.Detach();
        SettingsScreen.Detach();
        DevicesScreen.Detach();
    }

    protected override bool OnBackButtonPressed()
    {
        if (_main.Devices.IsOpen)
        {
            _main.Devices.Close();
        }
        else if (_main.IsAboutVisible)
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
        else if (e.PropertyName == nameof(MainViewModel.IsWelcomeVisible))
        {
            MoveFilm();
        }
    }

    private void MoveFilm()
    {
        if (_main.Screen == AppScreen.Home && !_main.IsWelcomeVisible)
        {
            Film.Play();
        }
        else
        {
            Film.Pause();
        }
    }

    private void ShowScreen()
    {
        HomeScreen.IsVisible = _main.Screen == AppScreen.Home;
        Backdrop.IsVisible = HomeScreen.IsVisible;
        MoveFilm();
        GameScreen.IsVisible = _main.Screen == AppScreen.Game;
        ScoresScreen.IsVisible = _main.Screen == AppScreen.Scores;
        SettingsScreen.IsVisible = _main.Screen == AppScreen.Settings;
        if (SettingsScreen.IsVisible)
        {
            _ = _backup.RefreshAsync();
        }
    }
}
