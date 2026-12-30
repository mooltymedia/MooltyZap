using System.Diagnostics;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MooltyZap.Core.Configuration;
using MooltyZap.Core.Localization;
using MooltyZap.Core.Sync;
using MooltyZap.Core.ViewModels;

namespace MooltyZap.Core.Cloud;

public sealed partial class CloudRestoreViewModel(
    CloudBackup backup,
    ICloudStore store,
    DeviceSync sync,
    ISettingsStore settings,
    TimeProvider timeProvider) : ObservableObject
{
    private const int NewInstallationMovieCount = 50;

    private static readonly TimeSpan IgnoredTaps = TimeSpan.FromMilliseconds(700);

    private CloudBackupEntry? _entry;
    private long _shownAt;

    private bool IsPlaying => sync.Main.Screen == AppScreen.Game;

    [ObservableProperty]
    public partial bool IsVisible { get; private set; }

    [ObservableProperty]
    public partial bool IsLocked { get; private set; }

    [ObservableProperty]
    public partial string Message { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial string ErrorMessage { get; private set; } = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(AcceptCommand), nameof(DeclineCommand))]
    public partial bool IsBusy { get; private set; }

    public async Task StartAsync()
    {
        var context = SynchronizationContext.Current;
        store.Changed += (_, _) =>
        {
            if (context is null)
            {
                _ = CheckAsync();
            }
            else
            {
                context.Post(_ => _ = CheckAsync(), null);
            }
        };
        sync.Main.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(MainViewModel.Screen) && !IsPlaying)
            {
                _ = CheckAsync();
            }
        };
        await CheckAsync();
    }

    [RelayCommand]
    public async Task CheckAsync()
    {
        if (IsVisible)
        {
            HideMissingCopy();
            return;
        }

        if (settings.Settings.IsBackupAnswered || settings.Settings.IsBackupPaused || sync.IsLinked)
        {
            IsLocked = false;
            return;
        }

        try
        {
            IsLocked = backup.HasLockedCopy();
            if (backup.FindOther() is not { } entry)
            {
                return;
            }

            IsLocked = false;

            var movieCount = await backup.CountMoviesAsync();
            if (!IsPlaying && movieCount < NewInstallationMovieCount && entry.Info.MovieCount > movieCount)
            {
                _entry = entry;
                Message = TextFormat.Fill(
                    backup.IsEncrypted ? Strings.Restore_Message : Strings.Restore_DocumentsMessage,
                    entry.Info.SavedAt.ToLocalTime().ToString("d", TextFormat.Culture),
                    TextFormat.Movies(entry.Info.MovieCount));
                _shownAt = timeProvider.GetTimestamp();
                IsVisible = true;
            }
        }
        catch (Exception exception)
        {
            Trace.TraceError(exception.ToString());
        }
    }

    public async Task SaveAsync()
    {
        try
        {
            await Task.Run(() => backup.SaveAsync()).ConfigureAwait(false);
        }
        catch (Exception exception)
        {
            Trace.TraceError(exception.ToString());
        }
    }

    private void HideMissingCopy()
    {
        try
        {
            if (!IsBusy && _entry is { } entry && store.Read(entry.Key) is null)
            {
                _entry = null;
                ErrorMessage = string.Empty;
                IsVisible = false;
            }
        }
        catch (Exception exception)
        {
            Trace.TraceError(exception.ToString());
        }
    }

    private bool IsReady() => !IsBusy;

    private bool IsJustShown() => timeProvider.GetElapsedTime(_shownAt) < IgnoredTaps;

    [RelayCommand(CanExecute = nameof(IsReady))]
    private async Task AcceptAsync()
    {
        if (IsJustShown())
        {
            return;
        }

        IsBusy = true;
        ErrorMessage = string.Empty;
        try
        {
            await sync.ReplaceDatabaseAsync(() => Task.Run(() => backup.RestoreAsync(_entry!)));
            Close();
        }
        catch (Exception exception)
        {
            ErrorMessage = TextFormat.Fill(Strings.Startup_Failed, exception.Message);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand(CanExecute = nameof(IsReady))]
    private void Decline()
    {
        if (!IsJustShown())
        {
            Close();
        }
    }

    private void Close()
    {
        settings.Settings.IsBackupAnswered = true;
        settings.Save();
        IsVisible = false;
        IsLocked = false;
    }
}
