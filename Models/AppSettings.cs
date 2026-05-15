namespace QuickNote.Models;

public class AppSettings
{
    public string TranslationHotkey { get; set; } = "Ctrl+Shift+T";
    public bool ClipboardMonitorEnabled { get; set; } = false;
    public double FloatingBallX { get; set; }
    public double FloatingBallY { get; set; }
    public bool IsDarkTheme { get; set; } = false;
    public bool HasMasterPassword { get; set; } = false;
    public string MasterPasswordHash { get; set; } = string.Empty;
}
