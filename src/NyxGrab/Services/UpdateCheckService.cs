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
        var tag = Str(doc.RootElement, "tag_name") ?? "";
        return IsNewer(tag, CurrentVersion) ? new UpdateInfo(tag, SafeReleaseUrl(Str(doc.RootElement, "html_url"))) : null;
    }

    /// <summary>
    /// The URL is opened with the shell, so only an https page of this repo's releases is used;
    /// anything else (a bad response, a proxy rewriting the body) falls back to the releases page.
    /// </summary>
    public static string SafeReleaseUrl(string? url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var u)
        && u.Scheme == Uri.UriSchemeHttps && u.IsDefaultPort && u.UserInfo.Length == 0
        && u.Host.Equals("github.com", StringComparison.OrdinalIgnoreCase)
        && u.AbsolutePath.StartsWith($"/{Repo}/releases/", StringComparison.OrdinalIgnoreCase)
            ? u.AbsoluteUri
            : $"https://github.com/{Repo}/releases/latest";

    static string? Str(JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

    public static bool IsNewer(string tag, Version current) =>
        Version.TryParse(tag.TrimStart('v', 'V'), out var latest) && Normalize(latest) > Normalize(current);

    // 1.0 / 1.0.0 / 1.0.0.0 must compare equal (a missing part counts as -1 otherwise)
    static Version Normalize(Version v) => new(v.Major, v.Minor, Math.Max(v.Build, 0));
}
