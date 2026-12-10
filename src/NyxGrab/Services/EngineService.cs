using System.Diagnostics;
using System.IO;
using System.Text;
using NyxGrab.Helpers;
using NyxGrab.Models;

namespace NyxGrab.Services;

/// <summary>Version info, self-update and cleanup for yt-dlp / ffmpeg.</summary>
public class EngineService(SettingsService settings)
{
    static string WritableYtDlp => Path.Combine(SettingsService.DataDir, "bin", "yt-dlp.exe");

    public async Task<string> VersionAsync(string exe, params string[] args)
    {
        try
        {
            var (code, text) = await RunAsync(exe, args);
            return code == 0 ? text.Trim().Split('\n')[0].Trim() : "?";
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or IOException) { return "?"; }
    }

    public Task<string> YtDlpVersionAsync() => VersionAsync(ToolPaths.YtDlp, "--version");

    /// <summary>"ffmpeg version 9.1-essentials..." -> "9.1-essentials..."</summary>
    public async Task<string> FfmpegVersionAsync()
    {
        var line = await VersionAsync(ToolPaths.Ffmpeg, "-version");
        var parts = line.Split(' ');
        return parts.Length > 2 && parts[1] == "version" ? parts[2] : line;
    }

    /// <summary>Updates yt-dlp in %LocalAppData% (the bundled copy under Program Files-like paths may be read-only).</summary>
    public async Task<string> UpdateYtDlpAsync()
    {
        if (!File.Exists(WritableYtDlp))
        {
            Directory.CreateDirectory(Path.GetDirectoryName(WritableYtDlp)!);
            File.Copy(Path.Combine(AppContext.BaseDirectory, "Tools", "yt-dlp.exe"), WritableYtDlp);
        }
        var (_, text) = await RunAsync(WritableYtDlp, ["-U"]);
        AppLog.Write("yt-dlp -U: " + text.Trim());
        return text.Trim().Split('\n').LastOrDefault() ?? "";
    }

    /// <summary>
    /// Removes leftover .part/.ytdl files from the top of both save folders, and yt-dlp's cache.
    /// Top level only: the save folder may be a shared one (e.g. Downloads) holding other apps' files in subfolders.
    /// Callers must not run this while any download can still resume, or its .part files are lost.
    /// </summary>
    public async Task<int> ClearTempAsync()
    {
        var n = 0;
        foreach (var dir in new[] { settings.Current.VideoDir, settings.Current.AudioDir }.Distinct().Where(Directory.Exists))
            foreach (var f in Directory.EnumerateFiles(dir, "*.*", SearchOption.TopDirectoryOnly)
                         .Where(f => f.EndsWith(".part", StringComparison.OrdinalIgnoreCase)
                                  || f.EndsWith(".ytdl", StringComparison.OrdinalIgnoreCase)
                                  || f.Contains(".part-Frag", StringComparison.OrdinalIgnoreCase)))
            {
                try { File.Delete(f); n++; }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
            }
        try { await RunAsync(ToolPaths.YtDlp, ["--rm-cache-dir"]); }
        catch (System.ComponentModel.Win32Exception ex) { AppLog.Write("rm-cache-dir failed: " + ex.Message); }
        return n;
    }

    static async Task<(int Code, string Text)> RunAsync(string exe, IEnumerable<string> args)
    {
        var psi = new ProcessStartInfo(exe)
        {
            RedirectStandardOutput = true, RedirectStandardError = true, CreateNoWindow = true,
            StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8,
        };
        foreach (var a in args) psi.ArgumentList.Add(a);
        using var p = Process.Start(psi)!;
        var o = p.StandardOutput.ReadToEndAsync();
        var e = p.StandardError.ReadToEndAsync();
        await p.WaitForExitAsync();
        return (p.ExitCode, await o + await e);
    }
}
