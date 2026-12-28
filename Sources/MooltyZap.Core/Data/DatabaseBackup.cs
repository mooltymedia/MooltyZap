using System.Globalization;
using Microsoft.Data.Sqlite;

namespace MooltyZap.Core.Data;

internal static class DatabaseBackup
{
    public static string Create(SqliteConnection connection, string directory, string label, TimeProvider timeProvider)
    {
        Directory.CreateDirectory(directory);

        var timestamp = timeProvider.GetLocalNow().ToString("yyyy-MM-dd-HHmmss", CultureInfo.InvariantCulture);
        var path = Path.Combine(directory, $"mooltyzap-{label}-{timestamp}.db");

        using var backup = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = path, Pooling = false }.ToString());
        backup.Open();
        connection.BackupDatabase(backup);
        return path;
    }
}
