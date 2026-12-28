using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Threading;
using Microsoft.Extensions.DependencyInjection;
using MooltyZap.Core.Catalog;
using MooltyZap.Core.Configuration;
using MooltyZap.Core.Data;
using MooltyZap.Core.Data.Migrations;
using MooltyZap.Core.Game;
using MooltyZap.Core.Localization;
using MooltyZap.Core.Pictures;
using MooltyZap.Core.Profiles;
using MooltyZap.Core.Sounds;
using MooltyZap.Core.Stats;
using MooltyZap.Core.ViewModels;
using MooltyZap.Services;

namespace MooltyZap;

public partial class App : Application
{
    private const string DataDirectoryVariable = "MooltyZap__DataDirectory";
    private const string CaptureOption = "--capture=";
    private const string LanguageOption = "--language=";

    private ServiceProvider? _services;
    private MooltyZapPaths? _paths;
    private MainViewModel? _main;
    private MainWindow? _window;
    private bool _isCapturing;

    protected override async void OnStartup(StartupEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnStartup(e);
        DispatcherUnhandledException += OnUnhandledException;

        try
        {
            await StartAsync(e.Args);
        }
        catch (Exception exception)
        {
            Report(exception);
            Shutdown(1);
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _services?.Dispose();
        base.OnExit(e);
    }

    private static string? ReadOption(string[] arguments, string option) =>
        arguments.FirstOrDefault(argument => argument.StartsWith(option, StringComparison.OrdinalIgnoreCase))?[option.Length..];

    private static string FindDataDirectory()
    {
        if (StorePackage.DataDirectory is { } storeDirectory)
        {
            return storeDirectory;
        }

        var chosen = Environment.GetEnvironmentVariable(DataDirectoryVariable);
        return string.IsNullOrWhiteSpace(chosen) ? AppContext.BaseDirectory : Path.Combine(AppContext.BaseDirectory, chosen);
    }

    private static ServiceProvider CreateServices(MooltyZapPaths paths, ISettingsStore store)
    {
        var services = new ServiceCollection();
        services.AddSingleton(store);
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton(Random.Shared);
        services.AddSingleton(MovieCatalog.Embedded);
        services.AddSingleton<IMoviePictures>(new PictureDirectory(Path.Combine(AppContext.BaseDirectory, "Images")));
        services.AddSingleton<ISqliteConnectionFactory>(new SqliteConnectionFactory(paths.DatabasePath));
        services.AddSingleton<IDatabaseMigrator>(provider => new DatabaseMigrator(
            provider.GetRequiredService<ISqliteConnectionFactory>(),
            paths.BackupsDirectory,
            provider.GetRequiredService<TimeProvider>()));
        services.AddSingleton<IProfileRepository, ProfileRepository>();
        services.AddSingleton<IStatsService, StatsService>();
        services.AddSingleton<IGameService, GameService>();
        services.AddSingleton<ISoundPlayer, WaveSoundPlayer>();
        services.AddSingleton<IShellLauncher, ShellLauncher>();
        services.AddSingleton(paths);
        services.AddSingleton(new AppDetails(AppInfo.Name, AppInfo.Version, AppInfo.Author, AppInfo.Copyright, AppInfo.Runtime));
        services.AddSingleton<AppPreferences>();
        services.AddSingleton<PlayersViewModel>();
        services.AddSingleton<ProfileEditorViewModel>();
        services.AddSingleton<HomeViewModel>();
        services.AddSingleton<GameViewModel>();
        services.AddSingleton<ScoresViewModel>();
        services.AddSingleton<SettingsViewModel>();
        services.AddSingleton<AboutViewModel>();
        services.AddSingleton<MainViewModel>();
        return services.BuildServiceProvider();
    }

    private async Task StartAsync(string[] arguments)
    {
        var captureDirectory = ReadOption(arguments, CaptureOption);
        _isCapturing = captureDirectory is not null;

        using var temporary = _isCapturing ? new TemporaryDirectory() : null;
        _paths = new MooltyZapPaths(temporary?.Path ?? FindDataDirectory());
        _paths.EnsureDirectoriesExist();

        ISettingsStore store = _isCapturing
            ? new MemorySettingsStore(new MooltyZapSettings { Sounds = false, Animations = false })
            : new SettingsStore(_paths.SettingsPath);
        TextFormat.Use(AppLanguages.Resolve(
            ReadOption(arguments, LanguageOption) ?? store.Settings.Language,
            hasExistingData: false,
            CultureInfo.CurrentUICulture));

        _services = CreateServices(_paths, store);
        await _services.GetRequiredService<IDatabaseMigrator>().MigrateAsync();

        _main = _services.GetRequiredService<MainViewModel>();
        Motion.IsEnabled = _main.Preferences.Animations;
        _main.Preferences.PropertyChanged += OnPreferencesChanged;
        await _main.InitializeAsync();

        ThemeMode = ThemeMode.Dark;
        var window = ShowWindow();
        if (captureDirectory is not null)
        {
            await ScreenCapture.RunAsync(window, _services, captureDirectory);
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            Shutdown();
        }
    }

    private MainWindow ShowWindow()
    {
        var previous = _window;
        var window = new MainWindow(_main!);
        if (previous is not null)
        {
            window.WindowStartupLocation = WindowStartupLocation.Manual;
            window.Left = previous.Left;
            window.Top = previous.Top;
            window.Width = previous.Width;
            window.Height = previous.Height;
            window.WindowState = previous.WindowState;
        }

        window.Closed += (_, _) =>
        {
            if (ReferenceEquals(window, _window))
            {
                Shutdown();
            }
        };
        _window = window;
        MainWindow = window;
        window.Show();
        previous?.Close();
        return window;
    }

    private async void OnPreferencesChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(AppPreferences.Animations))
        {
            Motion.IsEnabled = _main!.Preferences.Animations;
        }
        else if (e.PropertyName == nameof(AppPreferences.Language))
        {
            await _main!.RefreshAsync();
            ShowWindow();
        }
    }

    private void OnUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        Report(e.Exception);
        e.Handled = true;
        if (_isCapturing || _window is null)
        {
            Shutdown(1);
        }
    }

    private void Report(Exception exception)
    {
        if (_isCapturing)
        {
            Console.Error.WriteLine(exception);
            return;
        }

        var logPath = WriteLog(exception);
        var message = TextFormat.Fill(Strings.Startup_Failed, exception.Message);
        MessageBox.Show(logPath is null ? message : $"{message}\n\n{logPath}", AppInfo.Name, MessageBoxButton.OK, MessageBoxImage.Error);
    }

    private string? WriteLog(Exception exception)
    {
        try
        {
            var directory = _paths?.LogsDirectory ?? Path.Combine(FindDataDirectory(), "Journaux");
            Directory.CreateDirectory(directory);
            var now = DateTimeOffset.Now;
            var logPath = Path.Combine(directory, $"{now:yyyy-MM-dd}.log");
            File.AppendAllText(logPath, $"{now:O} {AppInfo.Name} {AppInfo.Version}{Environment.NewLine}{exception}{Environment.NewLine}{Environment.NewLine}");
            return logPath;
        }
        catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }
}
