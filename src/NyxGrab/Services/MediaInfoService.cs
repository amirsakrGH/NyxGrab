using System.Diagnostics;
using System.Text;
using System.Text.Json;
using NyxGrab.Helpers;
using NyxGrab.Models;

namespace NyxGrab.Services;

public class MediaInfoException(string message) : Exception(message);

public class MediaInfoService
{
    public async Task<MediaInfo> FetchAsync(string url, CancellationToken ct)
    {
        var psi = new ProcessStartInfo(ToolPaths.YtDlp)
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
            CreateNoWindow = true,
        };
        psi.Environment["PYTHONIOENCODING"] = "utf-8"; // otherwise yt-dlp prints Arabic paths in the console codepage
        psi.Environment["PYTHONUTF8"] = "1";
        foreach (var a in new[] { "-J", "--flat-playlist", "--no-warnings", "--", url }) psi.ArgumentList.Add(a);

        using var p = Process.Start(psi) ?? throw new MediaInfoException("تعذّر تشغيل محرك التحميل.");
        using var _ = ct.Register(() => { try { p.Kill(true); } catch (InvalidOperationException) { } });

        var outTask = p.StandardOutput.ReadToEndAsync(ct);
        var errTask = p.StandardError.ReadToEndAsync(ct);
        await p.WaitForExitAsync(ct);
        var json = await outTask;
        var err = await errTask;

        if (p.ExitCode != 0 || string.IsNullOrWhiteSpace(json))
            throw new MediaInfoException(ErrorTranslator.Translate(err));

        return Parse(url, json);
    }

    static MediaInfo Parse(string url, string json)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        var isPlaylist = Str(root, "_type") == "playlist";

        if (!isPlaylist)
        {
            var e = Entry(root, Str(root, "webpage_url") ?? url);
            return new MediaInfo
            {
                SourceUrl = url, Title = e.Title, Channel = e.Channel, Duration = e.Duration,
                Thumbnail = e.Thumbnail, Entries = [e],
            };
        }

        var entries = root.TryGetProperty("entries", out var arr)
            ? arr.EnumerateArray().Where(x => x.ValueKind == JsonValueKind.Object)
                 .Select(x => Entry(x, Str(x, "url") ?? $"https://www.youtube.com/watch?v={Str(x, "id")}")).ToList()
            : [];

        return new MediaInfo
        {
            SourceUrl = url,
            Title = Str(root, "title") ?? "Playlist",
            Channel = Str(root, "channel") ?? Str(root, "uploader"),
            Thumbnail = entries.FirstOrDefault()?.Thumbnail,
            IsPlaylist = true,
            Entries = entries,
            HasCurrentVideo = url.Contains("v=") && url.Contains("list="),
            IsMix = System.Text.RegularExpressions.Regex.IsMatch(url, @"[?&]list=RD"),
        };
    }

    static MediaEntry Entry(JsonElement e, string url) => new(
        Str(e, "id") ?? "", Str(e, "title") ?? "(بدون عنوان)",
        Str(e, "channel") ?? Str(e, "uploader"),
        e.TryGetProperty("duration", out var d) && d.ValueKind == JsonValueKind.Number ? d.GetDouble() : null,
        Str(e, "thumbnail") ?? LastThumb(e), url);

    // Prefer the smallest thumbnail that is still >= 160px wide (cheap to load in a long list); else the largest.
    static string? LastThumb(JsonElement e)
    {
        if (!e.TryGetProperty("thumbnails", out var t) || t.ValueKind != JsonValueKind.Array || t.GetArrayLength() == 0) return null;
        var all = t.EnumerateArray().Where(x => Str(x, "url") != null).ToList();
        var small = all.Where(x => x.TryGetProperty("width", out var w) && w.ValueKind == JsonValueKind.Number && w.GetInt32() >= 160)
                       .OrderBy(x => x.GetProperty("width").GetInt32()).FirstOrDefault();
        return Str(small.ValueKind == JsonValueKind.Object ? small : all[^1], "url");
    }

    static string? Str(JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
}
