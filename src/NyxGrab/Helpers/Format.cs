using System.Globalization;

namespace NyxGrab.Helpers;

public static class Format
{
    public static string Duration(double? seconds)
    {
        if (seconds is null) return "";
        var t = TimeSpan.FromSeconds(seconds.Value);
        return t.TotalHours >= 1 ? $"{(int)t.TotalHours}:{t.Minutes:00}:{t.Seconds:00}" : $"{t.Minutes}:{t.Seconds:00}";
    }

    public static string Size(double bytes)
    {
        string[] u = ["B", "KB", "MB", "GB"];
        var i = 0;
        while (bytes >= 1024 && i < u.Length - 1) { bytes /= 1024; i++; }
        return string.Create(CultureInfo.InvariantCulture, $"{bytes:0.#} {u[i]}"); // "1.5 MB", not "1٫5" / "1,5"
    }

    public static string Eta(double? seconds) => seconds is null ? "" : Duration(seconds);
}
