using Microsoft.Data.Sqlite;

namespace QuickNote.Data;

public class NotesDbContext
{
    private readonly string _connectionString;

    public NotesDbContext(string dbPath)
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
                IsEncrypted INTEGER NOT NULL DEFAULT 0,
                CreatedAt TEXT NOT NULL,
                UpdatedAt TEXT NOT NULL
            );
            CREATE TABLE IF NOT EXISTS TranslationRecords (
                Id TEXT PRIMARY KEY,
                SourceText TEXT NOT NULL,
                TranslatedText TEXT NOT NULL,
                CreatedAt TEXT NOT NULL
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
