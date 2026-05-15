using Microsoft.Data.Sqlite;

namespace QuickNote.Data;

public class VaultDbContext
{
    private readonly string _connectionString;

    public VaultDbContext(string dbPath)
    {
        _connectionString = $"Data Source={dbPath}";
        Initialize();
    }

    private void Initialize()
    {
        using var conn = new SqliteConnection(_connectionString);
        conn.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
            CREATE TABLE IF NOT EXISTS Notes (
                Id TEXT PRIMARY KEY,
                Title TEXT NOT NULL,
                Content TEXT NOT NULL DEFAULT '',
                Tags TEXT NOT NULL DEFAULT '[]',
                IsPinned INTEGER NOT NULL DEFAULT 0,
                IsEncrypted INTEGER NOT NULL DEFAULT 1,
                CreatedAt TEXT NOT NULL,
                UpdatedAt TEXT NOT NULL
            );";
        cmd.ExecuteNonQuery();
    }

    public SqliteConnection GetConnection()
    {
        var conn = new SqliteConnection(_connectionString);
        conn.Open();
        return conn;
    }
}
