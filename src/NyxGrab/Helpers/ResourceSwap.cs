using System.Windows;

namespace NyxGrab.Helpers;

public static class ResourceSwap
{
    /// <summary>Replaces <paramref name="current"/> in the app's merged dictionaries with the one at <paramref name="uri"/>.</summary>
    public static ResourceDictionary Apply(ResourceDictionary? current, string uri)
    {
        var merged = Application.Current.Resources.MergedDictionaries;
        if (current != null) merged.Remove(current);
        var next = new ResourceDictionary { Source = new Uri($"pack://application:,,,/NyxGrab;component/{uri}", UriKind.Absolute) };
        merged.Add(next);
        return next;
    }
}
