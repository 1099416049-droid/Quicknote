using System.IO;
using Newtonsoft.Json;
using QuickNote.Models;

namespace QuickNote.Services;

public static class SettingsService
{
    private static readonly string SettingsPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "QuickNote", "settings.json");

    private static AppSettings? _cached;

    public static AppSettings Load()
    {
        if (_cached != null) return _cached;
        try
        {
            if (File.Exists(SettingsPath))
            {
                var json = File.ReadAllText(SettingsPath);
                _cached = JsonConvert.DeserializeObject<AppSettings>(json) ?? new AppSettings();
            }
            else
            {
                _cached = new AppSettings();
            }
        }
        catch { _cached = new AppSettings(); }
        return _cached;
    }

    public static void Save(AppSettings settings)
    {
        _cached = settings;
        var dir = Path.GetDirectoryName(SettingsPath)!;
        if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
        File.WriteAllText(SettingsPath, JsonConvert.SerializeObject(settings, Formatting.Indented));
    }

    public static void Save()
    {
        Save(_cached ?? new AppSettings());
    }
}
