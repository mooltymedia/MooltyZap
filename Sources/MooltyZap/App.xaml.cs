using System.ComponentModel;
using System.Globalization;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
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
using MooltyZap.Core.Sync;
using MooltyZap.Core.Updates;
using MooltyZap.Core.ViewModels;
using MooltyZap.Services;

namespace MooltyZap;

public partial class App : Application
{
    private const string DataDirectoryVariable = "MooltyZap__DataDirectory";
    private const string CaptureOption = "--capture=";
    private const string LanguageOption = "--language=";

    private static readonly TimeSpan LastSyncTimeout = TimeSpan.FromSeconds(6);

    private static readonly TimeSpan InstanceTimeout = TimeSpan.FromSeconds(12);

    private static readonly TimeSpan UpdateLockTimeout = TimeSpan.FromSeconds(5);

    private InstanceLock? _instanceLock;
    private ServiceProvider? _services;
    private MooltyZapPaths? _paths;
    private MainViewModel? _main;
    private UpdateViewModel? _update;
    private MainWindow? _window;
    private bool _isCapturing;

    protected override async void OnStartup(StartupEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnStartup(e);
        DispatcherUnhandledException += OnUnhandledException;

        try
        {
            if (UpdateCommand.Parse(e.Args) is { } updateCommand)
            {
                await InstallUpdateAsync(updateCommand);
                return;
            }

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
        if (_services is not null)
        {
            var restarter = _services.GetRequiredService<AppRestarter>();
            var sync = _services.GetRequiredService<DeviceSync>();
            Task.Run(sync.PauseAsync).Wait(LastSyncTimeout);
            _services.Dispose();
            _instanceLock?.Dispose();
            restarter.StartNextIfRequested();
        }

        _instanceLock?.Dispose();
        base.OnExit(e);
    }

    private async Task InstallUpdateAsync(UpdateCommand command)
    {
        TextFormat.Use(AppLanguages.Resolve(null, hasExistingData: false, CultureInfo.CurrentUICulture));

        using (await Task.Run(() => InstanceLock.Acquire(AppInfo.InstanceName, UpdateLockTimeout)))
        {
            await ReplaceFilesAsync(command);
        }

        Process.Start(new ProcessStartInfo(command.ExecutablePath, command.Arguments))?.Dispose();
        Shutdown();
    }

    private static async Task ReplaceFilesAsync(UpdateCommand command)
    {
        try
        {
            await command.InstallAsync(AppContext.BaseDirectory);
        }
        catch (Exception exception)
        {
            MessageBox.Show(TextFormat.Fill(Strings.Update_InstallFailed, exception.Message), AppInfo.Name, MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private async Task<bool> AcquireInstanceLockAsync()
    {
        ForegroundWindow.AllowOtherProcesses();
        var result = await Task.Run(() => InstanceLock.AcquireOrShowExisting(AppInfo.InstanceName, InstanceTimeout));
        _instanceLock = result.Lock;
        if (_instanceLock is null && !result.ExistingWasShown)
        {
            var settings = new SettingsStore(new MooltyZapPaths(FindDataDirectory()).SettingsPath).Settings;
            TextFormat.Use(AppLanguages.Resolve(settings.Language, hasExistingData: false, CultureInfo.CurrentUICulture));
            MessageBox.Show(Strings.Startup_AlreadyOpen, AppInfo.Name, MessageBoxButton.OK, MessageBoxImage.Information);
        }

        return _instanceLock is not null;
    }

    private void ShowOnRequest() => _instanceLock?.OnShowRequested(confirm => Dispatcher.BeginInvoke(() =>
    {
        ForegroundWindow.Show(_window!);
        confirm();
    }));

    private static HttpClient CreateUpdateHttpClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromMinutes(1) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd(AppInfo.UserAgent);
        return client;
    }

    private static string? ReadOption(string[] arguments, string option) =>
        arguments.FirstOrDefault(argument => argument.StartsWith(option, StringComparison.OrdinalIgnoreCase))?[option.Length..];

    private static string FindDataDirectory() =>
        StorePackage.DataDirectory
        ?? DataLocation.Find(AppContext.BaseDirectory, Environment.GetEnvironmentVariable(DataDirectoryVariable));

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
        services.AddSingleton<IUpdateClient>(_ => new UpdateClient(CreateUpdateHttpClient()));
        services.AddSingleton<IAppUpdater, AppUpdater>();
        services.AddSingleton<AppRestarter>();
        services.AddSingleton<IAppRestarter>(provider => provider.GetRequiredService<AppRestarter>());
        services.AddSingleton<UpdateViewModel>();
        services.AddSingleton<AppPreferences>();
        services.AddSingleton<PlayersViewModel>();
        services.AddSingleton<ProfileEditorViewModel>();
        services.AddSingleton<HomeViewModel>();
        services.AddSingleton<GameViewModel>();
        services.AddSingleton<ScoresViewModel>();
        services.AddSingleton<SettingsViewModel>();
        services.AddSingleton<AboutViewModel>();
        services.AddSingleton<MainViewModel>();
        AddSync(services, paths);
        return services.BuildServiceProvider();
    }

    private static void AddSync(ServiceCollection services, MooltyZapPaths paths)
    {
        if (HttpSyncServer.ParseAddress(AppInfo.SyncServer) is { } address)
        {
            services.AddSingleton<ISyncServer>(_ =>
            {
                var client = new HttpClient(new SocketsHttpHandler { PooledConnectionLifetime = TimeSpan.FromMinutes(15) })
                {
                    BaseAddress = address,
                    Timeout = TimeSpan.FromMinutes(1),
                };
                client.DefaultRequestHeaders.UserAgent.ParseAdd(AppInfo.UserAgent);
                return new HttpSyncServer(client);
            });
        }

        services.AddSingleton<ISyncStore, SyncStore>();
        services.AddSingleton(provider => new SyncService(
            provider.GetRequiredService<ISyncStore>(),
            provider.GetService<ISyncServer>(),
            paths.BackupsDirectory,
            provider.GetRequiredService<TimeProvider>()));
        services.AddSingleton<SyncRunner>();
        services.AddSingleton<DeviceSync>();
        services.AddSingleton<DeviceLinkViewModel>();
    }

    private async Task StartAsync(string[] arguments)
    {
        var captureDirectory = ReadOption(arguments, CaptureOption);
        _isCapturing = captureDirectory is not null;
        if (!_isCapturing && !await AcquireInstanceLockAsync())
        {
            Shutdown();
            return;
        }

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
        _update = _services.GetRequiredService<UpdateViewModel>();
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
            return;
        }

        ShowOnRequest();
        await _services.GetRequiredService<DeviceSync>().StartAsync($"{Environment.MachineName}|{_paths.DatabasePath}");
        await _update.CheckAsync(CancellationToken.None);
    }

    private MainWindow ShowWindow()
    {
        var previous = _window;
        var window = new MainWindow(_main!, _update!);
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
