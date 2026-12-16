using System.Globalization;
using Microsoft.Data.Sqlite;

namespace MeetingNotes.Core.Data;

/// <summary>The SQLite database in the profile folder; migrates to the current schema when created.</summary>
public sealed class Database
{
    private readonly string _connectionString;

    public Database(string profileFolder)
    {
        Directory.CreateDirectory(profileFolder);
        _connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = Path.Combine(profileFolder, "meetingnotes.db"),
            ForeignKeys = true,
        }.ToString();
        Migrate();
    }

    /// <summary>Collation for names: SQLite's NOCASE folds only ASCII, this also Ö/ö and other letters.</summary>
    internal const string NameCollation = "NAME_NOCASE";

    /// <summary>Opens a short-lived connection; dispose it after use.</summary>
    public SqliteConnection Open()
    {
        var connection = new SqliteConnection(_connectionString);
        connection.Open();
        connection.CreateCollation(NameCollation, (a, b) => string.Compare(a, b, StringComparison.OrdinalIgnoreCase));
        return connection;
    }

    /// <summary>Closes the pooled connections; the last one to close writes the WAL into the database file and deletes it.</summary>
    public void Close() => SqliteConnection.ClearPool(new SqliteConnection(_connectionString));

    internal static string ToText(DateTimeOffset value) =>
        value.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture);

    internal static DateTimeOffset FromText(string value) =>
        DateTimeOffset.Parse(value, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);

    private void Migrate()
    {
        using var connection = Open();
        Execute(connection, "PRAGMA journal_mode = WAL");
        var version = Convert.ToInt32(Scalar(connection, "PRAGMA user_version"), CultureInfo.InvariantCulture);
        for (var step = version; step < Migrations.Steps.Count; step++)
        {
            using var transaction = connection.BeginTransaction();
            foreach (var sql in Migrations.Steps[step])
            {
                Execute(connection, sql);
            }

            Execute(connection, $"PRAGMA user_version = {step + 1}");
            transaction.Commit();
        }
    }

    private static void Execute(SqliteConnection connection, string sql)
    {
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }

    private static object? Scalar(SqliteConnection connection, string sql)
    {
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        return command.ExecuteScalar();
    }
}
