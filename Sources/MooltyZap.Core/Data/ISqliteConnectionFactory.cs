using Microsoft.Data.Sqlite;

namespace MooltyZap.Core.Data;

public interface ISqliteConnectionFactory
{
    Task<SqliteConnection> OpenConnectionAsync(CancellationToken cancellationToken = default);
}
