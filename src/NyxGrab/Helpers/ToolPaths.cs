using System.Diagnostics;
using System.IO;
using NyxGrab.Services;

namespace NyxGrab.Helpers;

public static class ToolPaths
{
    // Updated copies live in %LocalAppData% (writable without admin); the bundled ones are the fallback.
    static string Resolve(string name) =>
        Pick(Path.Combine(SettingsService.DataDir, "bin", name), Path.Combine(AppContext.BaseDirectory, "Tools", name));

    /// <summary>
    /// The updated copy, unless the bundled one has a higher file version: installing a newer NyxGrab
    /// (with auto-update off) must not leave the user on the yt-dlp they updated to months ago.
    /// </summary>
    public static string Pick(string updated, string bundled) =>
        !File.Exists(updated) || (File.Exists(bundled) && FileVersion(bundled) > FileVersion(updated)) ? bundled : updated;

    // yt-dlp.exe 2026.12.06 reports 2026.12.6.0; a file without version info counts as 0.0.0.0
    static Version FileVersion(string path)
    {
        var i = FileVersionInfo.GetVersionInfo(path);
        return new Version(i.FileMajorPart, i.FileMinorPart, i.FileBuildPart, i.FilePrivatePart);
    }

    public static string YtDlp => Resolve("yt-dlp.exe");
    /// <summary>aria2c from PATH, or null when not installed.</summary>
    public static string? Aria2c =>
        (Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator)
            .Select(d => { try { return Path.Combine(d.Trim(), "aria2c.exe"); } catch (ArgumentException) { return null; } })
            .FirstOrDefault(f => f != null && File.Exists(f));

    public static string Ffmpeg => Resolve("ffmpeg.exe");
}
