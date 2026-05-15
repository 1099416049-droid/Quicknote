using Microsoft.Data.Sqlite;
using Newtonsoft.Json;
using QuickNote.Data;
using QuickNote.Models;

namespace QuickNote.Services;

public class NoteService
{
    private readonly NotesDbContext _notesDb;
    private readonly EncryptionService _encryption;
    private bool _vaultUnlocked;
    private VaultDbContext _vaultDb;

    public NoteService(NotesDbContext notesDb, VaultDbContext vaultDb, EncryptionService encryption)
    {
        _notesDb = notesDb;
        _vaultDb = vaultDb;
        _encryption = encryption;
    }

    // --- Plain Notes ---

    public List<Note> GetNotes(string? tagFilter = null, string? search = null)
    {
        var notes = new List<Note>();
        using var conn = _notesDb.GetConnection();
        var sql = "SELECT * FROM Notes WHERE IsEncrypted = 0";
        if (!string.IsNullOrEmpty(tagFilter))
            sql += " AND Tags LIKE '%\"' || @tag || '\"%'";
        if (!string.IsNullOrEmpty(search))
            sql += " AND (Title LIKE '%' || @search || '%' OR Content LIKE '%' || @search || '%')";
        sql += " ORDER BY IsPinned DESC, UpdatedAt DESC";

        using var cmd = new SqliteCommand(sql, conn);
        if (!string.IsNullOrEmpty(tagFilter))
            cmd.Parameters.AddWithValue("@tag", tagFilter);
        if (!string.IsNullOrEmpty(search))
            cmd.Parameters.AddWithValue("@search", search);

        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            notes.Add(new Note
            {
                Id = reader.GetString(0),
                Title = reader.GetString(1),
                Content = reader.GetString(2),
                Tags = reader.GetString(3),
                IsPinned = reader.GetInt32(4) == 1,
                IsEncrypted = false,
                CreatedAt = DateTime.Parse(reader.GetString(6)),
                UpdatedAt = DateTime.Parse(reader.GetString(7))
            });
        }
        return notes;
    }

    public List<Note> GetPinnedNotes()
    {
        var notes = new List<Note>();
        using var conn = _notesDb.GetConnection();
        using var cmd = new SqliteCommand(
            "SELECT * FROM Notes WHERE IsPinned = 1 AND IsEncrypted = 0 ORDER BY UpdatedAt DESC", conn);
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            notes.Add(new Note
            {
                Id = reader.GetString(0),
                Title = reader.GetString(1),
                Content = reader.GetString(2),
                Tags = reader.GetString(3),
                IsPinned = true,
                IsEncrypted = false,
                CreatedAt = DateTime.Parse(reader.GetString(6)),
                UpdatedAt = DateTime.Parse(reader.GetString(7))
            });
        }
        return notes;
    }

    public Note? GetNoteById(string id)
    {
        using var conn = _notesDb.GetConnection();
        using var cmd = new SqliteCommand("SELECT * FROM Notes WHERE Id = @id", conn);
        cmd.Parameters.AddWithValue("@id", id);
        using var reader = cmd.ExecuteReader();
        if (reader.Read())
        {
            return new Note
            {
                Id = reader.GetString(0),
                Title = reader.GetString(1),
                Content = reader.GetString(2),
                Tags = reader.GetString(3),
                IsPinned = reader.GetInt32(4) == 1,
                IsEncrypted = reader.GetInt32(5) == 1,
                CreatedAt = DateTime.Parse(reader.GetString(6)),
                UpdatedAt = DateTime.Parse(reader.GetString(7))
            };
        }
        return null;
    }

    public void SaveNote(Note note)
    {
        note.UpdatedAt = DateTime.Now;
        using var conn = _notesDb.GetConnection();
        using var cmd = new SqliteCommand(@"
            INSERT INTO Notes (Id, Title, Content, Tags, IsPinned, IsEncrypted, CreatedAt, UpdatedAt)
            VALUES (@id, @title, @content, @tags, @pinned, @encrypted, @created, @updated)
            ON CONFLICT(Id) DO UPDATE SET
                Title = @title, Content = @content, Tags = @tags,
                IsPinned = @pinned, UpdatedAt = @updated", conn);
        cmd.Parameters.AddWithValue("@id", note.Id);
        cmd.Parameters.AddWithValue("@title", note.Title);
        cmd.Parameters.AddWithValue("@content", note.Content);
        cmd.Parameters.AddWithValue("@tags", note.Tags);
        cmd.Parameters.AddWithValue("@pinned", note.IsPinned ? 1 : 0);
        cmd.Parameters.AddWithValue("@encrypted", note.IsEncrypted ? 1 : 0);
        cmd.Parameters.AddWithValue("@created", note.CreatedAt.ToString("O"));
        cmd.Parameters.AddWithValue("@updated", note.UpdatedAt.ToString("O"));
        cmd.ExecuteNonQuery();
    }

    public void DeleteNote(string id)
    {
        using var conn = _notesDb.GetConnection();
        using var cmd = new SqliteCommand("DELETE FROM Notes WHERE Id = @id", conn);
        cmd.Parameters.AddWithValue("@id", id);
        cmd.ExecuteNonQuery();
    }

    public List<string> GetAllTags()
    {
        var tags = new HashSet<string>();
        using var conn = _notesDb.GetConnection();
        using var cmd = new SqliteCommand("SELECT Tags FROM Notes WHERE IsEncrypted = 0", conn);
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            var tagList = JsonConvert.DeserializeObject<List<string>>(reader.GetString(0)) ?? new();
            foreach (var t in tagList) tags.Add(t);
        }
        return new List<string>(tags);
    }

    // --- Vault (encrypted notes) ---

    public bool UnlockVault(string masterPassword)
    {
        var settings = SettingsService.Load();
        if (!settings.HasMasterPassword) return false;
        _vaultUnlocked = BCrypt.Net.BCrypt.Verify(masterPassword, settings.MasterPasswordHash);
        return _vaultUnlocked;
    }

    public void LockVault() { _vaultUnlocked = false; }
    public bool IsVaultUnlocked => _vaultUnlocked;

    public List<Note> GetVaultNotes()
    {
        if (!_vaultUnlocked) return new List<Note>();
        var notes = new List<Note>();
        using var conn = _vaultDb.GetConnection();
        using var cmd = new SqliteCommand("SELECT * FROM Notes ORDER BY UpdatedAt DESC", conn);
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            notes.Add(new Note
            {
                Id = reader.GetString(0),
                Title = _encryption.Decrypt(reader.GetString(1)),
                Content = _encryption.Decrypt(reader.GetString(2)),
                Tags = _encryption.Decrypt(reader.GetString(3)),
                IsPinned = reader.GetInt32(4) == 1,
                IsEncrypted = true,
                CreatedAt = DateTime.Parse(reader.GetString(6)),
                UpdatedAt = DateTime.Parse(reader.GetString(7))
            });
        }
        return notes;
    }

    public void SaveVaultNote(Note note)
    {
        if (!_vaultUnlocked) return;
        note.UpdatedAt = DateTime.Now;
        using var conn = _vaultDb.GetConnection();
        using var cmd = new SqliteCommand(@"
            INSERT INTO Notes (Id, Title, Content, Tags, IsPinned, IsEncrypted, CreatedAt, UpdatedAt)
            VALUES (@id, @title, @content, @tags, @pinned, 1, @created, @updated)
            ON CONFLICT(Id) DO UPDATE SET
                Title = @title, Content = @content, Tags = @tags,
                IsPinned = @pinned, UpdatedAt = @updated", conn);
        cmd.Parameters.AddWithValue("@id", note.Id);
        cmd.Parameters.AddWithValue("@title", _encryption.Encrypt(note.Title));
        cmd.Parameters.AddWithValue("@content", _encryption.Encrypt(note.Content));
        cmd.Parameters.AddWithValue("@tags", _encryption.Encrypt(note.Tags));
        cmd.Parameters.AddWithValue("@pinned", note.IsPinned ? 1 : 0);
        cmd.Parameters.AddWithValue("@created", note.CreatedAt.ToString("O"));
        cmd.Parameters.AddWithValue("@updated", note.UpdatedAt.ToString("O"));
        cmd.ExecuteNonQuery();
    }

    // --- Translation Records ---

    public void SaveTranslation(TranslationRecord record)
    {
        using var conn = _notesDb.GetConnection();
        using var cmd = new SqliteCommand(@"
            INSERT INTO TranslationRecords (Id, SourceText, TranslatedText, CreatedAt)
            VALUES (@id, @src, @tgt, @created)", conn);
        cmd.Parameters.AddWithValue("@id", record.Id);
        cmd.Parameters.AddWithValue("@src", record.SourceText);
        cmd.Parameters.AddWithValue("@tgt", record.TranslatedText);
        cmd.Parameters.AddWithValue("@created", record.CreatedAt.ToString("O"));
        cmd.ExecuteNonQuery();
    }

    public List<TranslationRecord> GetTranslationHistory(int limit = 20)
    {
        var records = new List<TranslationRecord>();
        using var conn = _notesDb.GetConnection();
        using var cmd = new SqliteCommand(
            "SELECT * FROM TranslationRecords ORDER BY CreatedAt DESC LIMIT @limit", conn);
        cmd.Parameters.AddWithValue("@limit", limit);
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            records.Add(new TranslationRecord
            {
                Id = reader.GetString(0),
                SourceText = reader.GetString(1),
                TranslatedText = reader.GetString(2),
                CreatedAt = DateTime.Parse(reader.GetString(3))
            });
        }
        return records;
    }
}
