using System.Drawing;
using System.IO;
using System.Windows;
using System.Windows.Forms;
using QuickNote.Data;
using QuickNote.Helpers;
using QuickNote.Services;
using QuickNote.ViewModels;
using QuickNote.Views;
using Application = System.Windows.Application;

namespace QuickNote;

public partial class App : Application
{
    private NotifyIcon? _trayIcon;
    private HotkeyManager? _hotkeyManager;
    private ClipboardMonitor? _clipboardMonitor;

    public static NotesDbContext NotesDb { get; private set; } = null!;
    public static VaultDbContext VaultDb { get; private set; } = null!;
    public static EncryptionService Encryption { get; private set; } = null!;
    public static NoteService NoteService { get; private set; } = null!;
    public static TranslationService TranslationService { get; private set; } = null!;
    public static FloatingWindow FloatingWindow { get; private set; } = null!;

    public static string DataDir => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "QuickNote");

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        if (!Directory.Exists(DataDir)) Directory.CreateDirectory(DataDir);

        // Init databases
        NotesDb = new NotesDbContext(Path.Combine(DataDir, "notes.db"));
        VaultDb = new VaultDbContext(Path.Combine(DataDir, "vault.db"));

        // Init encryption (key derived from machine)
        var key = Convert.ToBase64String(
            System.Security.Cryptography.SHA256.HashData(
                System.Text.Encoding.UTF8.GetBytes(Environment.MachineName + "QuickNote_Salt")));
        Encryption = new EncryptionService(key);

        NoteService = new NoteService(NotesDb, VaultDb, Encryption);

        // Init translation service
        TranslationService = new TranslationService(NotesDb);
        _ = TranslationService.InitializeAsync();

        // Create system tray
        CreateSystemTray();

        // Create floating window
        FloatingWindow = new FloatingWindow();
        FloatingWindow.EnableDrag();

        // Set FloatingViewModel services
        if (FloatingWindow.DataContext is FloatingViewModel fvm)
            fvm.SetServices(NoteService);

        // Position floating window
        var settings = SettingsService.Load();
        var screen = Screen.PrimaryScreen;
        if (screen != null)
        {
            if (settings.FloatingBallX > 0 && settings.FloatingBallY > 0)
            {
                FloatingWindow.Left = settings.FloatingBallX;
                FloatingWindow.Top = settings.FloatingBallY;
            }
            else
            {
                FloatingWindow.Left = screen.WorkingArea.Right - 60;
                FloatingWindow.Top = screen.WorkingArea.Height / 2 - 22;
            }
        }
        FloatingWindow.Show();

        // Register global hotkey
        _hotkeyManager = new HotkeyManager();
        _hotkeyManager.Initialize(
            new System.Windows.Interop.WindowInteropHelper(FloatingWindow).Handle);
        _hotkeyManager.Register(
            System.Windows.Input.ModifierKeys.Control | System.Windows.Input.ModifierKeys.Shift,
            System.Windows.Input.Key.T,
            OnTranslationHotkey);

        // Optional clipboard monitor
        if (settings.ClipboardMonitorEnabled)
        {
            _clipboardMonitor = new ClipboardMonitor(TranslationService, OnTextTranslated);
            _clipboardMonitor.Start();
        }

        // Create and show main window with ViewModel
        var mainWindow = new MainWindow();
        mainWindow.DataContext = new MainViewModel(NoteService);
        MainWindow = mainWindow;
        mainWindow.Show();
    }

    private void CreateSystemTray()
    {
        _trayIcon = new NotifyIcon
        {
            Icon = SystemIcons.Application,
            Visible = true,
            Text = "QuickNote"
        };

        var contextMenu = new ContextMenuStrip();
        contextMenu.Items.Add("打开主窗口", null, (_, _) =>
        {
            MainWindow?.Show();
            MainWindow?.Activate();
        });
        contextMenu.Items.Add("显示悬浮窗", null, (_, _) =>
        {
            FloatingWindow?.Show();
        });
        contextMenu.Items.Add(new ToolStripSeparator());
        contextMenu.Items.Add("设置", null, (_, _) =>
        {
            var settingsWindow = new SettingsWindow();
            settingsWindow.Owner = MainWindow;
            settingsWindow.ShowDialog();
        });
        contextMenu.Items.Add(new ToolStripSeparator());
        contextMenu.Items.Add("退出", null, (_, _) =>
        {
            ExitApplication();
        });

        _trayIcon.ContextMenuStrip = contextMenu;
        _trayIcon.DoubleClick += (_, _) =>
        {
            MainWindow?.Show();
            MainWindow?.Activate();
        };
    }

    private void OnTranslationHotkey()
    {
        Dispatcher.Invoke(() =>
        {
            try
            {
                // Send Ctrl+C to get selected text
                // Since WPF can't directly get selected text from other apps,
                // we first simulate copy, then read clipboard
                // The user must first select text and press Ctrl+C, then Ctrl+Shift+T
                if (System.Windows.Clipboard.ContainsText())
                {
                    var text = System.Windows.Clipboard.GetText();
                    if (!string.IsNullOrEmpty(text) && TranslationService.IsEnglish(text))
                    {
                        var translated = TranslationService.Translate(text);
                        if (FloatingWindow.DataContext is FloatingViewModel fvm)
                        {
                            fvm.AddTranslation(text, translated);
                            FloatingWindow.Dispatcher.Invoke(() =>
                            {
                                FloatingWindow.SetExpandedSize();
                            });
                            if (!FloatingWindow.IsVisible)
                                FloatingWindow.Show();
                            FloatingWindow.Activate();
                        }
                    }
                }
            }
            catch { /* clipboard error */ }
        });
    }

    private void OnTextTranslated(string source, string translated)
    {
        Dispatcher.Invoke(() =>
        {
            if (FloatingWindow.DataContext is FloatingViewModel fvm)
                fvm.AddTranslation(source, translated);
        });
    }

    private void ExitApplication()
    {
        _trayIcon!.Visible = false;
        _trayIcon.Dispose();
        _hotkeyManager?.Dispose();
        _clipboardMonitor?.Dispose();

        var settings = SettingsService.Load();
        settings.FloatingBallX = FloatingWindow.Left;
        settings.FloatingBallY = FloatingWindow.Top;
        SettingsService.Save(settings);

        Shutdown();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _trayIcon?.Dispose();
        _hotkeyManager?.Dispose();
        _clipboardMonitor?.Dispose();

        var settings = SettingsService.Load();
        settings.FloatingBallX = FloatingWindow.Left;
        settings.FloatingBallY = FloatingWindow.Top;
        SettingsService.Save(settings);

        base.OnExit(e);
    }
}
