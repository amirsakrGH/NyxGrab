using System.Windows;
using Microsoft.Win32;
using NyxGrab.Helpers;
using NyxGrab.Models;

namespace NyxGrab.Services;

public class ThemeService(SettingsService settings)
{
    ResourceDictionary? _palette;

    public void Apply()
    {
        var choice = settings.Current.Theme;
        var dark = choice == ThemeChoice.Dark || (choice == ThemeChoice.System && SystemUsesDark());
        _palette = ResourceSwap.Apply(_palette, dark ? "Resources/Theme.Dark.xaml" : "Resources/Theme.Light.xaml");
        // Fluent control styles follow the same choice
        Application.Current.ThemeMode = dark ? ThemeMode.Dark : ThemeMode.Light;
    }

    public void Toggle()
    {
        var dark = Application.Current.ThemeMode == ThemeMode.Dark;
        settings.Current.Theme = dark ? ThemeChoice.Light : ThemeChoice.Dark;
        settings.Save();
        Apply();
    }

    static bool SystemUsesDark() =>
        Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize",
            "AppsUseLightTheme", 1) is int v && v == 0;
}
