using System.Diagnostics;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MooltyZap.Core.Configuration;
using MooltyZap.Core.Localization;

namespace MooltyZap.Core.Cloud;

public sealed partial class CloudBackupViewModel(CloudBackup backup, ICloudStore store, ISettingsStore settings) : ObservableObject
{
    [ObservableProperty]
    public partial bool IsAvailable { get; private set; }

    [ObservableProperty]
    public partial bool HasCopies { get; private set; }

    [ObservableProperty]
    public partial bool IsPaused { get; private set; }

    [ObservableProperty]
    public partial string Status { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial string ErrorMessage { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial bool IsConfirming { get; private set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(AskCommand), nameof(EraseCommand), nameof(CancelCommand), nameof(ResumeCommand))]
    public partial bool IsBusy { get; private set; }

    public void Start()
    {
        var context = SynchronizationContext.Current;
        store.Changed += (_, _) =>
        {
            if (context is null)
            {
                Show();
            }
            else
            {
                context.Post(_ => Show(), null);
            }
        };
        Show();
    }

    public async Task RefreshAsync()
    {
        Show();
        if (!IsAvailable || IsPaused || IsBusy)
        {
            return;
        }

        try
        {
            await SaveAsync();
        }
        catch (Exception exception)
        {
            Trace.TraceError(exception.ToString());
        }

        Show();
    }

    private bool IsReady() => !IsBusy;

    [RelayCommand(CanExecute = nameof(IsReady))]
    private void Ask()
    {
        ErrorMessage = string.Empty;
        IsConfirming = true;
    }

    [RelayCommand(CanExecute = nameof(IsReady))]
    private void Cancel() => IsConfirming = false;

    [RelayCommand(CanExecute = nameof(IsReady))]
    private async Task EraseAsync()
    {
        if (await RunAsync(() => Task.Run(() => backup.EraseAsync())))
        {
            IsConfirming = false;
        }
    }

    [RelayCommand(CanExecute = nameof(IsReady))]
    private async Task ResumeAsync() => await RunAsync(async () =>
    {
        settings.Settings.IsBackupPaused = false;
        settings.Save();
        await SaveAsync();
    });

    private async Task<bool> RunAsync(Func<Task> action)
    {
        IsBusy = true;
        ErrorMessage = string.Empty;
        try
        {
            await action();
            return true;
        }
        catch (Exception exception)
        {
            Trace.TraceError(exception.ToString());
            ErrorMessage = TextFormat.Fill(Strings.Startup_Failed, exception.Message);
            return false;
        }
        finally
        {
            IsBusy = false;
            Show();
        }
    }

    private Task<CloudBackupSaveResult> SaveAsync() => Task.Run(() => backup.SaveAsync());

    private CloudBackupInfo? ReadOwn()
    {
        try
        {
            return backup.FindOwn();
        }
        catch (Exception exception)
        {
            Trace.TraceError(exception.ToString());
            return null;
        }
    }

    private void Show()
    {
        try
        {
            IsAvailable = store.IsSupported;
            IsConfirming = IsConfirming && IsAvailable;
            IsPaused = backup.IsPaused;
            HasCopies = backup.HasCopies;
            Status = IsPaused ? Strings.Backup_Paused
                : backup.IsFull ? Strings.Backup_Full
                : ReadOwn() is { } own ? TextFormat.Fill(backup.IsEncrypted ? Strings.Backup_Date : Strings.Backup_DocumentsDate, own.SavedAt.ToLocalTime().ToString("d", TextFormat.Culture))
                : Strings.Backup_Never;
        }
        catch (Exception exception)
        {
            Trace.TraceError(exception.ToString());
        }
    }
}
