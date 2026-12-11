using System.IO;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text.Json;

namespace NyxGrab.Services;

/// <param name="SetupUrl">The release's installer, with the SHA256 GitHub lists for it; null when it has none.</param>
public record UpdateInfo(string Tag, string Url, string? SetupUrl = null, string? SetupSha256 = null)
{
    /// <summary>Only an installed copy can update itself; the portable one opens the release page instead.</summary>
    public bool CanInstall => SetupUrl != null && UpdateCheckService.IsInstalled;
}

/// <summary>Asks GitHub for the latest NyxGrab release. Sends nothing about the user (no ids, no version).</summary>
public class UpdateCheckService
{
    const string Repo = "amirsakrGH/NyxGrab";
    static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(10) };
    static readonly HttpClient Download = new() { Timeout = TimeSpan.FromHours(1) }; // ~120 MB on a slow line

    static readonly string UpdateDir = Path.Combine(Path.GetTempPath(), "NyxGrab-update");

    /// <summary>
    /// Deletes the installer of the last update (~120 MB). Runs at startup, i.e. after setup has started the new version;
    /// if setup is still finishing, the file is locked and the next start deletes it.
    /// </summary>
    public static void DeleteDownloadedSetup()
    {
        try { if (Directory.Exists(UpdateDir)) Directory.Delete(UpdateDir, true); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }

    /// <summary>Inno Setup puts its uninstaller next to the app; the portable zip has none.</summary>
    public static bool IsInstalled => File.Exists(Path.Combine(AppContext.BaseDirectory, "unins000.exe"));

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

        return Parse(await res.Content.ReadAsStringAsync(ct), CurrentVersion);
    }

    public static UpdateInfo? Parse(string json, Version current)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        var tag = Str(root, "tag_name") ?? "";
        if (!IsNewer(tag, current)) return null;

        string? setupUrl = null, sha = null;
        if (root.TryGetProperty("assets", out var assets) && assets.ValueKind == JsonValueKind.Array)
            foreach (var a in assets.EnumerateArray())
            {
                var name = Str(a, "name") ?? "";
                if (!name.StartsWith("NyxGrab-Setup-", StringComparison.OrdinalIgnoreCase)
                    || !name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) continue;
                var url = Str(a, "browser_download_url");
                var digest = Str(a, "digest") ?? "";
                // without GitHub's hash the file cannot be checked, so it is never run
                if (IsReleaseDownload(url) && digest.StartsWith("sha256:", StringComparison.Ordinal)
                    && digest.Length == 71 && digest[7..].All(Uri.IsHexDigit))
                    (setupUrl, sha) = (url, digest[7..].ToLowerInvariant());
                break;
            }
        return new UpdateInfo(tag, SafeReleaseUrl(Str(root, "html_url")), setupUrl, sha);
    }

    /// <summary>The installer is run, so only an https file of this repo's releases is accepted.</summary>
    public static bool IsReleaseDownload(string? url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var u)
        && u.Scheme == Uri.UriSchemeHttps && u.IsDefaultPort && u.UserInfo.Length == 0
        && u.Host.Equals("github.com", StringComparison.OrdinalIgnoreCase)
        && u.AbsolutePath.StartsWith($"/{Repo}/releases/download/", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Downloads the installer to %TEMP% and returns its path. Throws <see cref="InvalidDataException"/> (and deletes
    /// the file) when its SHA256 differs from the one GitHub listed.
    /// </summary>
    public static async Task<string> DownloadSetupAsync(UpdateInfo u, IProgress<int>? progress, CancellationToken ct = default)
    {
        if (u.SetupUrl == null || u.SetupSha256 == null) throw new InvalidOperationException("no installer in this release");
        var file = Path.Combine(Directory.CreateDirectory(UpdateDir).FullName, "NyxGrab-Setup.exe");

        using var res = await Download.GetAsync(u.SetupUrl, HttpCompletionOption.ResponseHeadersRead, ct);
        res.EnsureSuccessStatusCode();
        var total = res.Content.Headers.ContentLength;
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        await using (var src = await res.Content.ReadAsStreamAsync(ct))
        await using (var dst = File.Create(file))
        {
            var buf = new byte[81920];
            long done = 0;
            int n, last = -1;
            while ((n = await src.ReadAsync(buf, ct)) > 0)
            {
                hash.AppendData(buf, 0, n);
                await dst.WriteAsync(buf.AsMemory(0, n), ct);
                done += n;
                var pct = total > 0 ? (int)(done * 100 / total.Value) : 0;
                if (pct != last) progress?.Report(last = pct);
            }
        }
        if (Convert.ToHexStringLower(hash.GetHashAndReset()) != u.SetupSha256)
        {
            File.Delete(file);
            throw new InvalidDataException("the downloaded installer does not match GitHub's SHA256");
        }
        return file;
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
