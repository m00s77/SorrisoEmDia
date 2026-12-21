using SorrisoEmDia.Application;
using SorrisoEmDia.Domain;
using SQLite;

namespace SorrisoEmDia.Infrastructure;

/// <summary>
/// Keeps the treatment in a SQLCipher database: the whole file is encrypted, not only some columns.
/// Plain SQL instead of mapped classes, because there is a single row and nothing to map.
/// </summary>
public sealed class SqliteTreatmentRepository(string databasePath, IDatabaseKeyProvider keys) : ITreatmentRepository, IAsyncDisposable
{
    private const SQLiteOpenFlags Flags = SQLiteOpenFlags.ReadWrite | SQLiteOpenFlags.Create | SQLiteOpenFlags.FullMutex;

    private readonly SemaphoreSlim _gate = new(1, 1);
    private SQLiteAsyncConnection? _connection;

    public async Task<Treatment?> LoadAsync(CancellationToken cancellationToken = default)
    {
        var connection = await ConnectAsync(cancellationToken);
        var json = await connection.ExecuteScalarAsync<string>("SELECT json FROM treatment WHERE id = 1");
        return json is null ? null : TreatmentJson.Read(json);
    }

    public async Task SaveAsync(Treatment treatment, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(treatment);

        var json = TreatmentJson.Write(treatment);
        var connection = await ConnectAsync(cancellationToken);
        await connection.ExecuteAsync(
            "INSERT OR REPLACE INTO treatment (id, json, updated_at) VALUES (1, ?, ?)",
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
                await connection.ExecuteAsync(
                    "CREATE TABLE IF NOT EXISTS treatment (id INTEGER PRIMARY KEY CHECK (id = 1), json TEXT NOT NULL, updated_at TEXT NOT NULL)");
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
