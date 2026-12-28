using System.Diagnostics;

namespace MooltyZap.Core.Updates;

public interface IAppUpdater
{
    Task<AppUpdate?> FindAsync(CancellationToken cancellationToken);

    Task<ProcessStartInfo> PrepareAsync(AppUpdate update, IProgress<double> progress, CancellationToken cancellationToken);
}
