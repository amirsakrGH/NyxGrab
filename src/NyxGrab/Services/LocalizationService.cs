using System.Windows;
using NyxGrab.Helpers;

namespace NyxGrab.Services;

public class LocalizationService(SettingsService settings)
{
    ResourceDictionary? _strings;

    public void Apply()
    {
        // a hand-edited settings.json with an unknown language must not stop the app from starting
        if (settings.Current.Language is not ("ar" or "en")) settings.Current.Language = "en";
        _strings = ResourceSwap.Apply(_strings, $"Resources/Strings.{settings.Current.Language}.xaml");
    }

    public void Toggle()
    {
        settings.Current.Language = settings.Current.Language == "ar" ? "en" : "ar";
        settings.Save();
        Apply();
    }
}
