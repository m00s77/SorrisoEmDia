using SQLite;

namespace SorrisoEmDia.Infrastructure;

/// <summary>
/// The app's SQLCipher database: the whole file is encrypted, not only some columns.
/// Each table holds a single row with one JSON document, so plain SQL is enough and there is nothing to map.
/// One instance per app: the repositories share its connection.
/// </summary>
public sealed class EncryptedDatabase(string databasePath, IDatabaseKeyProvider keys) : IAsyncDisposable
{
    private const SQLiteOpenFlags Flags = SQLiteOpenFlags.ReadWrite | SQLiteOpenFlags.Create | SQLiteOpenFlags.FullMutex;

    // Fixed names only: they are put in the SQL text, so they must never come from outside.
    internal const string TreatmentTable = "treatment";
    internal const string ContactsTable = "contacts";

    private readonly SemaphoreSlim _gate = new(1, 1);
    private SQLiteAsyncConnection? _connection;

    internal async Task<string?> ReadAsync(string table, CancellationToken cancellationToken)
    {
        var connection = await ConnectAsync(cancellationToken);
        return await connection.ExecuteScalarAsync<string>($"SELECT json FROM {table} WHERE id = 1");
    }

    internal async Task WriteAsync(string table, string json, CancellationToken cancellationToken)
    {
        var connection = await ConnectAsync(cancellationToken);
        await connection.ExecuteAsync(
            $"INSERT OR REPLACE INTO {table} (id, json, updated_at) VALUES (1, ?, ?)",
            json,
            DateTime.UtcNow.ToString("O"));
    }

    public async ValueTask DisposeAsync()
    {
        if (_connection is { } connection)
        {
            _connection = null;
            await connection.CloseAsync();
        }

        _gate.Dispose();
    }

    private async Task<SQLiteAsyncConnection> ConnectAsync(CancellationToken cancellationToken)
    {
        if (_connection is { } open) return open;

        await _gate.WaitAsync(cancellationToken);
        try
        {
            if (_connection is { } opened) return opened;

            // A byte[] key is used as is. A text key would first go through a slow key derivation.
            var key = await keys.GetOrCreateKeyAsync(cancellationToken);
            var connection = new SQLiteAsyncConnection(new SQLiteConnectionString(databasePath, Flags, storeDateTimeAsTicks: true, key: key));

            // The first statement is also what fails when the key is wrong.
            // Close the connection then, or the file stays locked until the app ends.
            try
            {
                foreach (var table in (string[])[TreatmentTable, ContactsTable])
                {
                    await connection.ExecuteAsync(
                        $"CREATE TABLE IF NOT EXISTS {table} (id INTEGER PRIMARY KEY CHECK (id = 1), json TEXT NOT NULL, updated_at TEXT NOT NULL)");
                }
            }
            catch
            {
                await connection.CloseAsync();
                throw;
            }

            _connection = connection;
            return connection;
        }
        finally
        {
            _gate.Release();
        }
    }
}
