using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace NyxGrab.Helpers;

public static class Ui
{
    /// <summary>The string for <paramref name="key"/> in the current language, or the key itself when missing.</summary>
    public static string Str(string key) => Application.Current.TryFindResource(key) as string ?? key;

    /// <summary>Opens Explorer with <paramref name="path"/> selected.</summary>
    public static void ShowInFolder(string path) => Process.Start("explorer.exe", $"/select,\"{path}\"");

    /// <summary>MessageBox that reads right-to-left in Arabic. Its buttons follow the Windows display language.</summary>
    public static MessageBoxResult Message(string text, MessageBoxButton buttons, MessageBoxImage icon)
    {
        var rtl = Application.Current.TryFindResource("AppFlowDirection") is FlowDirection.RightToLeft;
        return MessageBox.Show(text, "NyxGrab", buttons, icon, MessageBoxResult.None,
            rtl ? MessageBoxOptions.RtlReading | MessageBoxOptions.RightAlign : MessageBoxOptions.None);
    }

    /// <summary>Removes minimize/maximize from a dialog's title bar; it stays resizable by its edges.</summary>
    public static void HideMinMax(Window w) => w.SourceInitialized += (_, _) =>
    {
        const int GWL_STYLE = -16, WS_MINIMIZEBOX = 0x20000, WS_MAXIMIZEBOX = 0x10000;
        var h = new WindowInteropHelper(w).Handle;
        SetWindowLong(h, GWL_STYLE, GetWindowLong(h, GWL_STYLE) & ~(WS_MINIMIZEBOX | WS_MAXIMIZEBOX));
    };

    [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h, int i);
    [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr h, int i, int v);
}
