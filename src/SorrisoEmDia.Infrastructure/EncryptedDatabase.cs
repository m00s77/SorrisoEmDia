using SQLite;

namespace SorrisoEmDia.Infrastructure;

/// <summary>
/// The app's SQLCipher database: the whole file is encrypted, not only some columns.
/// The treatment and the contacts are each a single row with one JSON document; the documents table
/// holds one row per file, with its content. One instance per app: the repositories share its connection.
/// </summary>
public sealed class EncryptedDatabase(string databasePath, IDatabaseKeyProvider keys) : IAsyncDisposable
{
    private const SQLiteOpenFlags Flags = SQLiteOpenFlags.ReadWrite | SQLiteOpenFlags.Create | SQLiteOpenFlags.FullMutex;

    // Fixed names only: they are put in the SQL text, so they must never come from outside.
    internal const string TreatmentTable = "treatment";
    internal const string ContactsTable = "contacts";
    internal const string DocumentsTable = "documents";

    // sqlite-net-base does not pick a native library by itself.
    static EncryptedDatabase() => SQLitePCL.Batteries_V2.Init();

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

    /// <summary>For the tables that are not a single JSON row.</summary>
    internal Task<SQLiteAsyncConnection> ConnectionAsync(CancellationToken cancellationToken) => ConnectAsync(cancellationToken);

    /// <summary>
    /// The database file as it is, still encrypted, and the key that opens it. The connection is closed first,
    /// so the file is complete; the next query opens it again.
    /// </summary>
    public async Task<(byte[] Key, byte[] File)> ExportAsync(CancellationToken cancellationToken = default)
    {
        await ConnectAsync(cancellationToken); // Makes sure the file exists and opens with the key.
        await _gate.WaitAsync(cancellationToken);
        try
        {
            await CloseAsync();
            var key = await keys.GetOrCreateKeyAsync(cancellationToken);
            return (key, await File.ReadAllBytesAsync(databasePath, cancellationToken));
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <summary>
    /// Puts a database file and its key in place of the current ones. The file is checked first, in a file
    /// of its own: if it does not open with the key, or is not this app's, nothing on the phone changes.
    /// </summary>
    public async Task ImportAsync(byte[] key, byte[] file, CancellationToken cancellationToken = default)
    {
        var incoming = databasePath + ".incoming";
        var previous = databasePath + ".previous";

        await _gate.WaitAsync(cancellationToken);
        try
        {
            // SQLCipher 4 writes whole pages of 4096 bytes: anything else cannot be the app's database.
            if (file.Length < PageSize || file.Length % PageSize != 0)
                throw new UnreadableDatabaseException(new InvalidDataException("The restored file is not a database."));

            await CloseAsync();
            await File.WriteAllBytesAsync(incoming, file, cancellationToken);
            if (!await OpensAsAppDatabaseAsync(incoming, key))
            {
                // A connection that failed while opening is only let go by its finalizer.
                GC.Collect();
                GC.WaitForPendingFinalizers();
                throw new UnreadableDatabaseException(new InvalidDataException("The restored file is not an app database."));
            }

            var oldKey = File.Exists(databasePath) ? await keys.GetOrCreateKeyAsync(cancellationToken) : null;
            if (File.Exists(databasePath)) File.Move(databasePath, previous, overwrite: true);
            try
            {
                File.Move(incoming, databasePath);
                await keys.ReplaceKeyAsync(key, cancellationToken);
            }
            catch
            {
                // Put everything back as it was: the old file with the old key.
                if (File.Exists(previous)) File.Move(previous, databasePath, overwrite: true);
                if (oldKey is not null) await keys.ReplaceKeyAsync(oldKey, CancellationToken.None);
                throw;
            }

            if (File.Exists(previous)) File.Delete(previous);
        }
        finally
        {
            DeleteIfPossible(incoming);
            _gate.Release();
        }
    }

    private const int PageSize = 4096;

    /// <summary>A leftover copy is overwritten by the next restore, so failing to delete it is not an error.</summary>
    private static void DeleteIfPossible(string path)
    {
        try
        {
            if (File.Exists(path)) File.Delete(path);
        }
        catch (IOException)
        {
        }
    }

    private static async Task<bool> OpensAsAppDatabaseAsync(string path, byte[] key)
    {
        // Opened and closed like the main connection: a failed check must not leave the file locked.
        var connection = new SQLiteAsyncConnection(new SQLiteConnectionString(
            path, SQLiteOpenFlags.ReadOnly | SQLiteOpenFlags.FullMutex, storeDateTimeAsTicks: true, key: key, preKeyAction: UseSqlCipherFormat));
        try
        {
            return await connection.ExecuteScalarAsync<int>(
                "SELECT count(*) FROM sqlite_master WHERE type = 'table' AND name = ?", TreatmentTable) == 1;
        }
        catch (SQLiteException)
        {
            return false;
        }
        finally
        {
            await connection.CloseAsync();
        }
    }

    private async Task CloseAsync()
    {
        if (_connection is { } connection)
        {
            _connection = null;
            await connection.CloseAsync();
        }
    }

    /// <summary>
    /// Moves an unreadable file out of the way, so the app can start again with an empty database.
    /// The file is kept beside it, renamed, never deleted: only the latest one, so it cannot pile up.
    /// </summary>
    public async Task SetAsideAsync(CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            await CloseAsync();

            if (File.Exists(databasePath)) File.Move(databasePath, databasePath + ".unreadable", overwrite: true);
            var journal = databasePath + "-journal";
            if (File.Exists(journal)) File.Delete(journal);
        }
        finally
        {
            _gate.Release();
        }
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

    /// <summary>
    /// SQLite3 Multiple Ciphers can write several formats. SQLCipher 4 is the one the app has always used,
    /// so files written before the change of library still open.
    /// </summary>
    private static void UseSqlCipherFormat(SQLiteConnection connection)
    {
        connection.ExecuteScalar<string>("PRAGMA cipher = 'sqlcipher'");
        connection.ExecuteScalar<string>("PRAGMA legacy = 4");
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
            var connection = new SQLiteAsyncConnection(new SQLiteConnectionString(
                databasePath, Flags, storeDateTimeAsTicks: true, key: key, preKeyAction: UseSqlCipherFormat));

            // The first statement is also what fails when the key is wrong.
            // Close the connection then, or the file stays locked until the app ends.
            try
            {
                foreach (var table in (string[])[TreatmentTable, ContactsTable])
                {
                    await connection.ExecuteAsync(
                        $"CREATE TABLE IF NOT EXISTS {table} (id INTEGER PRIMARY KEY CHECK (id = 1), json TEXT NOT NULL, updated_at TEXT NOT NULL)");
                }

                await connection.ExecuteAsync(
                    $"CREATE TABLE IF NOT EXISTS {DocumentsTable} (id TEXT PRIMARY KEY, name TEXT NOT NULL, content_type TEXT NOT NULL, " +
                    "size INTEGER NOT NULL, added_at TEXT NOT NULL, content BLOB NOT NULL)");
            }
            catch (SQLiteException e) when (e.Result == SQLite3.Result.NonDBFile)
            {
                await connection.CloseAsync();
                throw new UnreadableDatabaseException(e);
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
