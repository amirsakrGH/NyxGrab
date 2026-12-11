using System.IO;
using NyxGrab.Models;

namespace NyxGrab.Helpers;

public static class ArgsBuilder
{
    public const string ProgressPrefix = "NYXP|";

    /// <summary>yt-dlp's partial files go here, so clearing temp files never touches another app's files.</summary>
    public static string TempDir(string saveDir) => Path.Combine(saveDir, ".nyxgrab-temp");

    /// <param name="pathFile">yt-dlp writes the final file path here (UTF-8); stdout is unreliable for non-ASCII on Windows.</param>
    public static List<string> Build(DownloadRequest r, AppSettings s, string pathFile)
    {
        var retries = s.Retries > 0 ? s.Retries.ToString() : "infinite";
        var dir = r.Mode == DownloadMode.Audio ? s.AudioDir : s.VideoDir;
        var a = new List<string>
        {
            "--ignore-config", "--newline", "--no-playlist", "--continue",
            "--retries", retries, "--fragment-retries", retries, "--retry-sleep", "linear=1::5",
            "--concurrent-fragments", Math.Clamp(s.ConcurrentFragments, 1, 16).ToString(),
            "--ffmpeg-location", Path.GetDirectoryName(ToolPaths.Ffmpeg)!,
            "--progress-template",
            $"download:{ProgressPrefix}%(progress.status)s|%(progress.downloaded_bytes)s|%(progress.total_bytes)s|%(progress.total_bytes_estimate)s|%(progress.speed)s|%(progress.eta)s",
            "--print-to-file", "after_move:%(filepath)s", pathFile, "--no-quiet",
            // yt-dlp ignores -P when the template is an absolute path; then temp files land next to the output as before
            "-P", "home:" + dir, "-P", "temp:" + TempDir(dir), "-o", s.FileTemplate,
        };

        if (r.Mode == DownloadMode.Video)
        {
            var sort = r.MaxHeight > 0 ? $"res:{r.MaxHeight}" : "res";
            if (r.VideoFormat == "mp4") sort += ",ext:mp4:m4a"; // prefer streams mp4 can hold without re-encoding
            a.AddRange(["-f", "bv*+ba/b", "-S", sort, "--merge-output-format", r.VideoFormat]);
            // cover art: supported by mp4/mkv, not by webm
            if (s.EmbedMetadata && r.VideoFormat is "mp4" or "mkv") a.AddRange(["--embed-metadata", "--embed-thumbnail"]);
        }
        else
        {
            a.AddRange(["-f", "ba/b", "-x", "--audio-format", r.AudioFormat]);
            if (r.AudioFormat is "mp3" or "m4a" or "opus") a.AddRange(["--audio-quality", $"{r.AudioBitrate}K"]);
            if (s.EmbedMetadata && r.AudioFormat != "wav") a.AddRange(["--embed-metadata", "--embed-thumbnail"]);
        }

        if (r.Mode == DownloadMode.Video && s.Subtitles != SubtitleMode.None)
        {
            var langs = string.Join(',', new[] { s.SubtitleArabic ? "ar" : null, s.SubtitleEnglish ? "en" : null }.OfType<string>());
            if (langs.Length > 0)
            {
                a.AddRange(["--write-subs", "--write-auto-subs", "--sub-langs", langs]);
                a.AddRange(s.Subtitles == SubtitleMode.Embed ? ["--embed-subs"] : ["--convert-subs", "srt"]);
            }
        }
        if (s.SponsorBlock) a.AddRange(["--sponsorblock-remove", "sponsor,selfpromo,interaction"]);
        if (s.Duplicates == DuplicateMode.Overwrite) a.Add("--force-overwrites");
        if (s.UseAria2c && ToolPaths.Aria2c is { } aria)
            a.AddRange(["--downloader", aria, "--downloader-args", "aria2c:-x 16 -s 16 -k 1M"]);
        if (s.SpeedLimitKBps > 0) a.AddRange(["--limit-rate", $"{s.SpeedLimitKBps}K"]);
        if (s.ForceIPv4) a.Add("--force-ipv4");
        if (!string.IsNullOrWhiteSpace(s.Proxy)) a.AddRange(["--proxy", s.Proxy]);
        switch (s.Cookies)
        {
            case CookieSource.Chrome: a.AddRange(["--cookies-from-browser", "chrome"]); break;
            case CookieSource.Edge: a.AddRange(["--cookies-from-browser", "edge"]); break;
            case CookieSource.Firefox: a.AddRange(["--cookies-from-browser", "firefox"]); break;
            case CookieSource.File when !string.IsNullOrWhiteSpace(s.CookiesFile): a.AddRange(["--cookies", s.CookiesFile]); break;
        }

        a.Add("--");
        a.Add(r.Url);
        return a;
    }
}
