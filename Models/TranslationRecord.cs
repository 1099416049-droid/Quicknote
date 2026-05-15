namespace QuickNote.Models;

public class TranslationRecord
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string SourceText { get; set; } = string.Empty;
    public string TranslatedText { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}
