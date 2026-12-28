using System.ComponentModel;
using System.Diagnostics;
using MooltyZap.Core.Configuration;
using MooltyZap.Core.Data.Migrations;
using MooltyZap.Core.Localization;
using MooltyZap.Core.ViewModels;
using MooltyZap.Mobile.Controls;
using MooltyZap.Mobile.Pages;

namespace MooltyZap.Mobile;

public partial class App : Application
{
    private const double PhoneWidth = 412;
    private const double PhoneHeight = 860;

    private readonly IServiceProvider _services;
    private readonly MooltyZapPaths _paths;
    private Task<MainViewModel>? _startup;
    private MainViewModel? _main;
    private Window? _window;

    public App(IServiceProvider services)
    {
        ArgumentNullException.ThrowIfNull(services);

        _services = services;
        _paths = services.GetRequiredService<MooltyZapPaths>();
        InitializeComponent();
        UserAppTheme = AppTheme.Dark;
        Motion.IsEnabled = services.GetRequiredService<ISettingsStore>().Settings.Animations;
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        var window = new Window(_main is null ? new StartPage() : new MainPage(_main)) { Title = MobileApp.Name };
        if (DeviceInfo.Platform == DevicePlatform.WinUI)
        {
            window.Width = PhoneWidth;
            window.Height = PhoneHeight;
        }

        window.Stopped += (_, _) => (window.Page as MainPage)?.Pause();
        window.Resumed += (_, _) => (window.Page as MainPage)?.Resume();
        _window = window;

        if (_main is null)
        {
            _ = ShowAsync(window);
        }

        return window;
    }

    private async Task ShowAsync(Window window)
    {
        try
        {
            _startup ??= StartAsync();
            window.Page = new MainPage(await _startup);
        }
        catch (Exception exception)
        {
            _startup = null;
            WriteLog(exception);
            (window.Page as StartPage)?.ShowError(TextFormat.Fill(Strings.Startup_Failed, exception.Message));
        }
    }

    private async Task<MainViewModel> StartAsync()
    {
        await Task.Run(() => _services.GetRequiredService<IDatabaseMigrator>().MigrateAsync());
        var main = _services.GetRequiredService<MainViewModel>();
        await main.InitializeAsync();
        main.Preferences.PropertyChanged += OnPreferencesChanged;
        _main = main;
        return main;
    }

    private async void OnPreferencesChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (_main is null)
        {
            return;
        }

        if (e.PropertyName == nameof(AppPreferences.Animations))
        {
            Motion.IsEnabled = _main.Preferences.Animations;
        }
        else if (e.PropertyName == nameof(AppPreferences.Language))
        {
            await ShowLanguageAsync(_main);
        }
    }

    private async Task ShowLanguageAsync(MainViewModel main)
    {
        try
        {
            await main.RefreshAsync();
            if (_window is { } window)
            {
                (window.Page as MainPage)?.Detach();
                window.Page = new MainPage(main);
            }
        }
        catch (Exception exception)
        {
            WriteLog(exception);
        }
    }

    private void WriteLog(Exception exception)
    {
        Debug.WriteLine(exception);

        try
        {
            Directory.CreateDirectory(_paths.LogsDirectory);
            var now = DateTimeOffset.Now;
            File.AppendAllText(
                Path.Combine(_paths.LogsDirectory, $"{now:yyyy-MM-dd}.log"),
                $"{now:O} {MobileApp.Name} {MobileApp.Version}{Environment.NewLine}{exception}{Environment.NewLine}{Environment.NewLine}");
        }
        catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
        {
            Debug.WriteLine(failure);
        }
    }
}
