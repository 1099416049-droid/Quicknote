using System.Runtime.InteropServices;
using System.Windows.Input;
using System.Windows.Interop;

namespace QuickNote.Services;

public class HotkeyManager : IDisposable
{
    [DllImport("user32.dll")]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll")]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    private IntPtr _hwnd;
    private HwndSource? _source;
    private readonly Dictionary<int, Action> _handlers = new();
    private int _nextId = 1;

    private const int WM_HOTKEY = 0x0312;

    public void Initialize(IntPtr hwnd)
    {
        _hwnd = hwnd;
        _source = HwndSource.FromHwnd(hwnd);
        _source?.AddHook(WndProc);
    }

    public int Register(ModifierKeys modifiers, Key key, Action handler)
    {
        var id = _nextId++;
        uint mod = 0;
        if ((modifiers & ModifierKeys.Alt) != 0) mod |= 0x0001;
        if ((modifiers & ModifierKeys.Control) != 0) mod |= 0x0002;
        if ((modifiers & ModifierKeys.Shift) != 0) mod |= 0x0004;
        if ((modifiers & ModifierKeys.Windows) != 0) mod |= 0x0008;

        RegisterHotKey(_hwnd, id, mod, (uint)KeyInterop.VirtualKeyFromKey(key));
        _handlers[id] = handler;
        return id;
    }

    public void Unregister(int id)
    {
        UnregisterHotKey(_hwnd, id);
        _handlers.Remove(id);
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WM_HOTKEY)
        {
            var id = wParam.ToInt32();
            if (_handlers.TryGetValue(id, out var handler))
            {
                handler?.Invoke();
                handled = true;
            }
        }
        return IntPtr.Zero;
    }

    public void Dispose()
    {
        foreach (var id in _handlers.Keys.ToList())
            UnregisterHotKey(_hwnd, id);
        _handlers.Clear();
        _source?.RemoveHook(WndProc);
    }
}
