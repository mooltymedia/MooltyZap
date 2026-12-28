using System.Globalization;
using MooltyZap.Core.Catalog;
using MooltyZap.Core.Cloud;
using MooltyZap.Core.Configuration;
using MooltyZap.Core.Data;
using MooltyZap.Core.Data.Migrations;
using MooltyZap.Core.Game;
using MooltyZap.Core.Localization;
using MooltyZap.Core.Profiles;
using MooltyZap.Core.Sounds;
using MooltyZap.Core.Stats;
using MooltyZap.Core.Sync;
using MooltyZap.Core.ViewModels;
using MooltyZap.Mobile.Services;

namespace MooltyZap.Mobile;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder.UseMauiApp<App>();
#if ANDROID || IOS
        builder.ConfigureMauiHandlers(handlers => handlers.AddHandler<Controls.QrScannerView, Controls.QrScannerHandler>());
#endif

        Microsoft.Maui.Handlers.EntryHandler.Mapper.AppendToMapping("Borderless", (handler, _) =>
        {
#if ANDROID
            handler.PlatformView.Background = null;
#elif IOS
            handler.PlatformView.BorderStyle = UIKit.UITextBorderStyle.None;
#elif WINDOWS
            handler.PlatformView.BorderThickness = new Microsoft.UI.Xaml.Thickness(0);
#endif
        });
        Microsoft.Maui.Handlers.PickerHandler.Mapper.AppendToMapping("Borderless", (handler, _) =>
        {
#if ANDROID
            handler.PlatformView.Background = null;
#elif IOS
            handler.PlatformView.BorderStyle = UIKit.UITextBorderStyle.None;
#elif WINDOWS
            handler.PlatformView.BorderThickness = new Microsoft.UI.Xaml.Thickness(0);
#endif
        });

#if IOS
        Microsoft.Maui.Handlers.ButtonHandler.Mapper.AppendToMapping("RoundedGradient", (handler, _) =>
            handler.PlatformView.ClipsToBounds = true);
#endif

        var paths = new MooltyZapPaths(DataDirectory);
        paths.EnsureDirectoriesExist();
        var store = new SettingsStore(paths.SettingsPath);
        TextFormat.Use(AppLanguages.Resolve(store.Settings.Language, hasExistingData: false, CultureInfo.CurrentUICulture));

        var services = builder.Services;
        services.AddSingleton<ISettingsStore>(store);
        services.AddSingleton(paths);
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton(Random.Shared);
        services.AddSingleton(MovieCatalog.Embedded);
        services.AddSingleton(_ => PictureFiles.Find());
        services.AddSingleton<ISqliteConnectionFactory>(new SqliteConnectionFactory(paths.DatabasePath));
        services.AddSingleton<IDatabaseMigrator>(provider => new DatabaseMigrator(
            provider.GetRequiredService<ISqliteConnectionFactory>(),
            paths.BackupsDirectory,
            provider.GetRequiredService<TimeProvider>()));
        services.AddSingleton<IProfileRepository, ProfileRepository>();
        services.AddSingleton<IStatsService, StatsService>();
        services.AddSingleton<IGameService, GameService>();
        services.AddSingleton<ISoundPlayer, MobileSoundPlayer>();
        services.AddSingleton<IShellLauncher, MobileShellLauncher>();
        services.AddSingleton(new AppDetails(MobileApp.Name, MobileApp.Version, MobileApp.Author, MobileApp.Copyright, MobileApp.Runtime));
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
        AddCloudBackup(services, paths);

        return builder.Build();
    }

    private static void AddSync(IServiceCollection services, MooltyZapPaths paths)
    {
        if (HttpSyncServer.ParseAddress(MobileApp.SyncServer) is { } address)
        {
            services.AddSingleton<ISyncServer>(_ =>
            {
                var client = new HttpClient { BaseAddress = address, Timeout = TimeSpan.FromMinutes(1) };
                client.DefaultRequestHeaders.UserAgent.ParseAdd($"{MobileApp.Name}/{MobileApp.Version}");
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

    private static void AddCloudBackup(IServiceCollection services, MooltyZapPaths paths)
    {
#if IOS
        services.AddSingleton<ICloudStore, ICloudKeyValueStore>();
        services.AddSingleton<IBackupKeyring, ICloudKeychain>();
#else
        services.AddSingleton<ICloudStore, NoCloudStore>();
        services.AddSingleton<IBackupKeyring, NoKeyring>();
#endif
        services.AddSingleton(provider => new CloudBackup(
            provider.GetRequiredService<ICloudStore>(),
            provider.GetRequiredService<IBackupKeyring>(),
            provider.GetRequiredService<ISqliteConnectionFactory>(),
            provider.GetRequiredService<IDatabaseMigrator>(),
            provider.GetRequiredService<ISettingsStore>(),
            Installation.Id,
            FileSystem.CacheDirectory,
            paths.BackupsDirectory,
            provider.GetRequiredService<TimeProvider>()));
        services.AddSingleton<CloudRestoreViewModel>();
        services.AddSingleton<CloudBackupViewModel>();
    }

#if WINDOWS
    private static string DataDirectory =>
        Environment.GetEnvironmentVariable("MooltyZap__DataDirectory") is { Length: > 0 } directory
            ? directory
            : Path.Combine(AppContext.BaseDirectory, "data");
#else
    private static string DataDirectory => FileSystem.AppDataDirectory;
#endif
}
