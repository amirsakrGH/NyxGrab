using System.IO;
using NyxGrab.Services;

namespace NyxGrab.Helpers;

public static class AppLog
{
    public static readonly string Dir = Path.Combine(SettingsService.DataDir, "logs");

    public static void Write(string message)
    {
        try
        {
            Directory.CreateDirectory(Dir);
            File.AppendAllText(Path.Combine(Dir, "nyxgrab.log"), $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {message}\n");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { /* logging must never break a download */ }
    }
}
