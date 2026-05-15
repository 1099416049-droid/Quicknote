using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace QuickNote.Helpers;

public static class NativeMethods
{
    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

    private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
    private const int DWMWA_MICA = 1029;

    public static void EnableMica(Window window)
    {
        var helper = new WindowInteropHelper(window);
        var useMica = 1;
        DwmSetWindowAttribute(helper.Handle, DWMWA_MICA, ref useMica, sizeof(int));
    }

    public static void EnableDarkTitleBar(Window window)
    {
        var helper = new WindowInteropHelper(window);
        var useDark = 1;
        DwmSetWindowAttribute(helper.Handle, DWMWA_USE_IMMERSIVE_DARK_MODE, ref useDark, sizeof(int));
    }
}
