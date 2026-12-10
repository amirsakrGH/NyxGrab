using System.IO;
using NyxGrab.Services;

namespace NyxGrab.Helpers;

public static class ToolPaths
{
    // Updated copies live in %LocalAppData% (writable without admin); the bundled ones are the fallback.
    static string Resolve(string name)
    {
        var updated = Path.Combine(SettingsService.DataDir, "bin", name);
        return File.Exists(updated) ? updated : Path.Combine(AppContext.BaseDirectory, "Tools", name);
    }

    public static string YtDlp => Resolve("yt-dlp.exe");
    /// <summary>aria2c from PATH, or null when not installed.</summary>
    public static string? Aria2c =>
        (Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator)
            .Select(d => { try { return Path.Combine(d.Trim(), "aria2c.exe"); } catch (ArgumentException) { return null; } })
            .FirstOrDefault(f => f != null && File.Exists(f));

    public static string Ffmpeg => Resolve("ffmpeg.exe");
}
