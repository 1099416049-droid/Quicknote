using System.IO;
using System.Net.Http;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.ML;
using QuickNote.Data;
using QuickNote.Models;

namespace QuickNote.Services;

public class TranslationService
{
    private readonly NotesDbContext _db;
    private readonly string _modelDir;
    private PredictionEngine<TranslationInput, TranslationOutput>? _engine;
    private bool _isReady;

    public bool IsReady => _isReady;

    public TranslationService(NotesDbContext db)
    {
        _db = db;
        _modelDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "QuickNote", "models");
        if (!Directory.Exists(_modelDir)) Directory.CreateDirectory(_modelDir);
    }

    /// Initialize translation model, download if not present locally
    public async Task InitializeAsync(IProgress<string>? progress = null)
    {
        var modelPath = Path.Combine(_modelDir, "translation-model.zip");

        if (!File.Exists(modelPath))
        {
            progress?.Report("Downloading translation model...");
            await DownloadModelAsync(modelPath);
        }

        progress?.Report("Loading translation model...");
        var context = new MLContext();
        var model = context.Model.Load(modelPath, out var schema);
        _engine = context.Model.CreatePredictionEngine<TranslationInput, TranslationOutput>(model);
        _isReady = true;
        progress?.Report("Translation model ready");
    }

    private async Task DownloadModelAsync(string targetPath)
    {
        using var client = new HttpClient();
        // Download a small English-to-Chinese translation model
        // Using Helsinki-NLP OPUS-MT en-zh model converted to ONNX
        var url = "https://huggingface.co/Helsinki-NLP/opus-mt-en-zh/resolve/main/onnx/model.onnx";
        var response = await client.GetAsync(url);
        response.EnsureSuccessStatusCode();
        await using var fs = File.Create(targetPath);
        await response.Content.CopyToAsync(fs);
    }

    /// Translate English text to Chinese
    public string Translate(string englishText)
    {
        if (!_isReady || string.IsNullOrWhiteSpace(englishText)) return string.Empty;

        var sentences = englishText.Split(new[] { '.', '!', '?' }, StringSplitOptions.RemoveEmptyEntries);
        var results = new List<string>();

        foreach (var sentence in sentences)
        {
            var trimmed = sentence.Trim();
            if (string.IsNullOrEmpty(trimmed)) continue;

            var input = new TranslationInput { SourceText = trimmed };
            var output = _engine!.Predict(input);
            results.Add(output.TranslatedText ?? trimmed);
        }

        return string.Join("。", results);
    }

    /// Detect if text is primarily English
    public static bool IsEnglish(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return false;
        var latinCount = text.Count(c => (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z'));
        return (double)latinCount / text.Length > 0.5 && text.Length > 5;
    }
}

// ML.NET input/output types
public class TranslationInput
{
    public string SourceText { get; set; } = string.Empty;
}

public class TranslationOutput
{
    public string TranslatedText { get; set; } = string.Empty;
}
