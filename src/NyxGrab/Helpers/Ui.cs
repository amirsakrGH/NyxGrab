using System.Diagnostics;
using System.Windows;

namespace NyxGrab.Helpers;

public static class Ui
{
    /// <summary>The string for <paramref name="key"/> in the current language, or the key itself when missing.</summary>
    public static string Str(string key) => Application.Current.TryFindResource(key) as string ?? key;

    /// <summary>Opens Explorer with <paramref name="path"/> selected.</summary>
    public static void ShowInFolder(string path) => Process.Start("explorer.exe", $"/select,\"{path}\"");
}
