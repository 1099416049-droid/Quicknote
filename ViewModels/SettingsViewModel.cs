using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using QuickNote.Models;
using QuickNote.Services;

namespace QuickNote.ViewModels;

public partial class SettingsViewModel : ObservableObject
{
    private readonly AppSettings _settings;

    public SettingsViewModel()
    {
        _settings = SettingsService.Load();
        TranslationHotkey = _settings.TranslationHotkey;
        ClipboardMonitorEnabled = _settings.ClipboardMonitorEnabled;
        IsDarkTheme = _settings.IsDarkTheme;
    }

    [ObservableProperty] private string _translationHotkey = string.Empty;
    [ObservableProperty] private bool _clipboardMonitorEnabled;
    [ObservableProperty] private bool _isDarkTheme;
    [ObservableProperty] private string _oldPassword = string.Empty;
    [ObservableProperty] private string _newPassword = string.Empty;
    [ObservableProperty] private string _confirmPassword = string.Empty;
    [ObservableProperty] private string _passwordMessage = string.Empty;

    public event Action? OnSettingsSaved;

    [RelayCommand]
    private void SaveSettings()
    {
        _settings.TranslationHotkey = TranslationHotkey;
        _settings.ClipboardMonitorEnabled = ClipboardMonitorEnabled;
        _settings.IsDarkTheme = IsDarkTheme;
        SettingsService.Save(_settings);
        OnSettingsSaved?.Invoke();
    }

    [RelayCommand]
    private void SetMasterPassword()
    {
        if (string.IsNullOrEmpty(NewPassword))
        {
            PasswordMessage = "密码不能为空";
            return;
        }
        if (NewPassword != ConfirmPassword)
        {
            PasswordMessage = "两次输入的密码不一致";
            return;
        }
        if (NewPassword.Length < 4)
        {
            PasswordMessage = "密码至少 4 位";
            return;
        }

        _settings.MasterPasswordHash = BCrypt.Net.BCrypt.HashPassword(NewPassword);
        _settings.HasMasterPassword = true;
        SettingsService.Save(_settings);

        OldPassword = NewPassword = ConfirmPassword = string.Empty;
        PasswordMessage = "✓ 主密码设置成功";
    }
}
