using System.ComponentModel;
using System.Diagnostics;
using MooltyZap.Core.Cloud;
using MooltyZap.Core.Configuration;
using MooltyZap.Core.Data.Migrations;
using MooltyZap.Core.Localization;
using MooltyZap.Core.Sounds;
using MooltyZap.Core.Sync;
using MooltyZap.Core.ViewModels;
using MooltyZap.Mobile.Controls;
using MooltyZap.Mobile.Pages;
using MooltyZap.Mobile.Services;

namespace MooltyZap.Mobile;

public partial class App : Application
{
    private const double PhoneWidth = 412;
    private const double PhoneHeight = 860;

    private readonly IServiceProvider _services;
    private readonly MooltyZapPaths _paths;
    private Task<MainViewModel>? _startup;
    private MainViewModel? _main;
    private DeviceSync? _sync;
    private CloudRestoreViewModel? _restore;
    private CloudBackupViewModel? _backup;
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
        var window = new Window(_main is null ? new StartPage() : CreateMainPage(_main)) { Title = MobileApp.Name };
        if (DeviceInfo.Platform == DevicePlatform.WinUI)
        {
            window.Width = PhoneWidth;
            window.Height = PhoneHeight;
        }

        window.Stopped += async (_, _) =>
        {
            (window.Page as MainPage)?.Pause();
            _services.GetRequiredService<ISoundPlayer>().StopAll();
            if (_window == window && _sync is { } sync && _restore is { } restore)
            {
                await BackgroundWork.RunAsync(() => Task.WhenAll(sync.PauseAsync(), restore.SaveAsync()));
            }
        };
        window.Created += (_, _) => _sync?.Resume();
        window.Resumed += (_, _) =>
        {
            (window.Page as MainPage)?.Resume();
            _sync?.Resume();
            _ = _restore?.CheckAsync();
        };
        _window = window;

        if (_main is null)
        {
            _ = ShowAsync(window);
        }

        return window;
    }

    private MainPage CreateMainPage(MainViewModel main)
    {
        var page = new MainPage(main, _restore!, _backup!);
#if ANDROID
        page.Loaded += (_, _) => (Platform.CurrentActivity as MainActivity)?.ReleaseSplash();
#endif
        return page;
    }

    private async Task ShowAsync(Window window)
    {
        try
        {
            _startup ??= StartAsync();
            window.Page = CreateMainPage(await _startup);
#if TOUR
            await Task.Delay(TimeSpan.FromSeconds(3));
            await ScreenTour.RunAsync(
                _main!,
                _services.GetRequiredService<Core.Catalog.MovieCatalog>(),
                _services.GetRequiredService<Core.Profiles.IProfileRepository>(),
                AnnounceAsync);
            await AnnounceAsync("Fin");
#endif
        }
        catch (Exception exception)
        {
            _startup = null;
            WriteLog(exception);
            (window.Page as StartPage)?.ShowError(TextFormat.Fill(Strings.Startup_Failed, exception.Message));
        }
    }

#if TOUR
    private async Task AnnounceAsync(string name)
    {
        await Task.Delay(TimeSpan.FromSeconds(1.5));
        for (var wait = 0; wait < 30 && _window?.Page is { } page && page.GetVisualTreeDescendants().OfType<Image>().Any(image => image.IsLoading); wait++)
        {
            await Task.Delay(100);
        }

        Console.WriteLine($"MooltyZapTour {name}");
        await File.AppendAllTextAsync(Path.Combine(FileSystem.AppDataDirectory, "tour.txt"), $"{name}\n");
        if (!OperatingSystem.IsIOS())
        {
            await Task.Delay(TimeSpan.FromSeconds(6));
            return;
        }

        _announced++;
        var taken = Path.Combine(FileSystem.AppDataDirectory, "tour-taken.txt");
        for (var wait = 0; wait < 300 && (!File.Exists(taken) || File.ReadAllLines(taken).Length < _announced); wait++)
        {
            await Task.Delay(200);
        }
    }

    private int _announced;
#endif

    private async Task<MainViewModel> StartAsync()
    {
        await Task.Run(() => _services.GetRequiredService<IDatabaseMigrator>().MigrateAsync());
        var main = _services.GetRequiredService<MainViewModel>();
        await main.InitializeAsync();
        main.Preferences.PropertyChanged += OnPreferencesChanged;
        _sync = _services.GetRequiredService<DeviceSync>();
        _restore = _services.GetRequiredService<CloudRestoreViewModel>();
        _backup = _services.GetRequiredService<CloudBackupViewModel>();
        _main = main;
        await _sync.StartAsync($"{Installation.Id}|{_paths.DatabasePath}");
        await _restore.StartAsync();
        _backup.Start();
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
                window.Page = CreateMainPage(main);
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
