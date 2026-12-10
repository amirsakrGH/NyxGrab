using System.Net.Http;
using System.Reflection;
using System.Text.Json;

namespace NyxGrab.Services;

public record UpdateInfo(string Tag, string Url);

/// <summary>Asks GitHub for the latest NyxGrab release. Sends nothing about the user (no ids, no version).</summary>
public class UpdateCheckService
{
    const string Repo = "amirsakrGH/NyxGrab";
    static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(10) };

    public static Version CurrentVersion => Normalize(typeof(UpdateCheckService).Assembly.GetName().Version ?? new Version(1, 0, 0));
    public static string CurrentVersionText => CurrentVersion.ToString(3);

    /// <summary>Newer release, or null when up to date. Throws <see cref="HttpRequestException"/> when offline.</summary>
    public async Task<UpdateInfo?> CheckAsync(CancellationToken ct = default)
    {
        using var req = new HttpRequestMessage(HttpMethod.Get, $"https://api.github.com/repos/{Repo}/releases/latest");
        req.Headers.UserAgent.ParseAdd("NyxGrab-update-check"); // GitHub rejects requests without a User-Agent
        req.Headers.Accept.ParseAdd("application/vnd.github+json");
        using var res = await Http.SendAsync(req, ct);
        res.EnsureSuccessStatusCode();

        using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync(ct));
        var tag = doc.RootElement.GetProperty("tag_name").GetString() ?? "";
        var url = doc.RootElement.TryGetProperty("html_url", out var u) ? u.GetString() : null;
        return IsNewer(tag, CurrentVersion) ? new UpdateInfo(tag, url ?? $"https://github.com/{Repo}/releases/latest") : null;
    }

    public static bool IsNewer(string tag, Version current) =>
        Version.TryParse(tag.TrimStart('v', 'V'), out var latest) && Normalize(latest) > Normalize(current);

    // 1.0 / 1.0.0 / 1.0.0.0 must compare equal (a missing part counts as -1 otherwise)
    static Version Normalize(Version v) => new(v.Major, v.Minor, Math.Max(v.Build, 0));
}
