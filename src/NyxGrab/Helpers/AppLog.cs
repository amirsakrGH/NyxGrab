using System.Globalization;
using System.IO;
using NyxGrab.Services;

namespace NyxGrab.Helpers;

public static class AppLog
{
    public static readonly string Dir = Path.Combine(SettingsService.DataDir, "logs");
    const long MaxBytes = 1024 * 1024;
    static readonly Lock Gate = new(); // the unobserved-task handler writes from the finalizer thread

    /// <summary>The tests point this at a temp file so they never write into the user's real log.</summary>
    public static string FilePath { get; set; } = Path.Combine(Dir, "nyxgrab.log");

    public static void Write(string message) => Append(FilePath, message, MaxBytes);

    /// <summary>
    /// Appends one line. Past <paramref name="maxBytes"/> the file becomes "&lt;name&gt;.old" (replacing the
    /// previous one) and a new file starts, so the logs never take more than about twice that.
    /// </summary>
    public static void Append(string path, string message, long maxBytes)
    {
        lock (Gate)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                if (new FileInfo(path) is { Exists: true } f && f.Length > maxBytes)
                    File.Move(path, path + ".old", overwrite: true);
                File.AppendAllText(path, string.Create(CultureInfo.InvariantCulture, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {message}\n"));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { /* logging must never break a download */ }
        }
    }
}
