using System.Diagnostics;
using MooltyZap.Core.ViewModels;

namespace MooltyZap.Core.Sync;

public sealed class DeviceSync(SyncService sync, SyncRunner runner, MainViewModel main)
{
    private static readonly TimeSpan LastPushTimeout = TimeSpan.FromSeconds(4);

    private readonly Dictionary<string, string> _replacedProfileIds = new(StringComparer.Ordinal);
    private SynchronizationContext? _context;
    private string _deviceLocation = string.Empty;
    private bool _isStarted;
    private bool _hasChanges;
    private bool _isApplying;

    public bool IsLinked => sync.IsLinked;

    public MainViewModel Main => main;

    public async Task StartAsync(string deviceLocation, CancellationToken cancellationToken = default)
    {
        if (_isStarted || !sync.IsAvailable)
        {
            return;
        }

        _isStarted = true;
        _deviceLocation = deviceLocation;
        _context = SynchronizationContext.Current;
        sync.RemoteChangesApplied += OnRemoteChangesApplied;
        await sync.InitializeAsync(deviceLocation, cancellationToken);
        runner.Start();
    }

    public void Resume()
    {
        if (_isStarted)
        {
            runner.Start();
        }
    }

    public async Task PauseAsync()
    {
        if (!_isStarted)
        {
            return;
        }

        await runner.StopAsync().ConfigureAwait(false);
        using var timeout = new CancellationTokenSource(LastPushTimeout);
        try
        {
            await Task.Run(() => sync.PushAsync(timeout.Token), timeout.Token).ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is OperationCanceledException or SyncServerException)
        {
            Trace.TraceInformation(exception.GetType().Name);
        }
    }

    public async Task ReplaceDatabaseAsync(Func<Task> replace)
    {
        ArgumentNullException.ThrowIfNull(replace);

        await runner.StopAsync();
        try
        {
            await replace();
        }
        finally
        {
            if (_isStarted)
            {
                await sync.InitializeAsync(_deviceLocation);
                runner.Start();
            }

            await main.ApplyRemoteChangesAsync(_replacedProfileIds);
        }
    }

    private void OnRemoteChangesApplied(object? sender, RemoteChangesEventArgs changes)
    {
        if (_context is null)
        {
            Receive(changes);
        }
        else
        {
            _context.Post(_ => Receive(changes), null);
        }
    }

    private void Receive(RemoteChangesEventArgs changes)
    {
        foreach (var (oldId, newId) in changes.ReplacedProfileIds)
        {
            _replacedProfileIds[oldId] = newId;
        }

        _hasChanges = true;
        if (!_isApplying)
        {
            _ = ApplyAsync();
        }
    }

    private async Task ApplyAsync()
    {
        _isApplying = true;
        try
        {
            while (_hasChanges)
            {
                _hasChanges = false;
                await main.ApplyRemoteChangesAsync(_replacedProfileIds);
            }
        }
        catch (Exception exception)
        {
            Trace.TraceError(exception.ToString());
        }
        finally
        {
            _isApplying = false;
        }
    }
}
