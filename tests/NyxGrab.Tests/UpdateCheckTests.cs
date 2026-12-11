using NyxGrab.Services;

namespace NyxGrab.Tests;

public class UpdateCheckTests
{
    [Theory]
    [InlineData("v1.1.0", "1.0.0", true)]
    [InlineData("1.0.1", "1.0.0", true)]
    [InlineData("v2.0", "1.9.9", true)]
    [InlineData("v1.0.0", "1.0.0", false)]      // same version
    [InlineData("v1.0.0", "1.0.0.0", false)]    // 3 vs 4 part versions are equal
    [InlineData("v0.9.0", "1.0.0", false)]      // older
    [InlineData("nightly", "1.0.0", false)]     // not a version: ignore
    public void Compares_release_tags(string tag, string current, bool expected) =>
        Assert.Equal(expected, UpdateCheckService.IsNewer(tag, Version.Parse(current)));

    const string Fallback = "https://github.com/amirsakrGH/NyxGrab/releases/latest";

    [Theory]
    [InlineData("https://github.com/amirsakrGH/NyxGrab/releases/tag/v1.2.0", "https://github.com/amirsakrGH/NyxGrab/releases/tag/v1.2.0")]
    [InlineData(null, Fallback)]
    [InlineData("", Fallback)]
    [InlineData("http://github.com/amirsakrGH/NyxGrab/releases/tag/v1.2.0", Fallback)]          // not https
    [InlineData("https://github.com.evil.example/amirsakrGH/NyxGrab/releases/tag/v1", Fallback)] // look-alike host
    [InlineData("https://evil.example@github.com/amirsakrGH/NyxGrab/releases/tag/v1", Fallback)] // user info
    [InlineData("https://github.com/someone/else/releases/tag/v1", Fallback)]                     // other repo
    [InlineData("https://github.com/amirsakrGH/NyxGrab/../../evil/releases/x", Fallback)]         // path walks out
    [InlineData("file:///C:/Windows/System32/calc.exe", Fallback)]
    [InlineData("C:\\Windows\\System32\\calc.exe", Fallback)]
    public void Opens_only_this_repos_release_pages(string? url, string expected) =>
        Assert.Equal(expected, UpdateCheckService.SafeReleaseUrl(url));

    const string Sha = "ee9f62d8cede68fd6056b0f7a62c756a536605c2c6293b4e8695d5893423e7e5";

    static string Release(string tag, string url, string? digest) => $$"""
        { "tag_name": "{{tag}}", "html_url": "https://github.com/amirsakrGH/NyxGrab/releases/tag/{{tag}}",
          "assets": [ { "name": "NyxGrab-portable.zip", "browser_download_url": "https://github.com/amirsakrGH/NyxGrab/releases/download/{{tag}}/NyxGrab-portable.zip", "digest": "sha256:{{Sha}}" },
                      { "name": "NyxGrab-Setup-9.0.0.exe", "browser_download_url": "{{url}}" {{(digest == null ? "" : $", \"digest\": \"{digest}\"")}} } ] }
        """;

    const string Good = "https://github.com/amirsakrGH/NyxGrab/releases/download/v9.0.0/NyxGrab-Setup-9.0.0.exe";

    [Fact]
    public void Finds_the_installer_and_its_hash()
    {
        var u = UpdateCheckService.Parse(Release("v9.0.0", Good, "sha256:" + Sha.ToUpperInvariant()), new Version(1, 3, 0))!;
        Assert.Equal("v9.0.0", u.Tag);
        Assert.Equal(Good, u.SetupUrl);
        Assert.Equal(Sha, u.SetupSha256);
    }

    [Fact]
    public void Same_version_is_no_update() =>
        Assert.Null(UpdateCheckService.Parse(Release("v1.3.0", Good, "sha256:" + Sha), new Version(1, 3, 0)));

    [Theory]
    [InlineData(Good, null)]                                   // no hash from GitHub: cannot be checked
    [InlineData(Good, "sha1:abc")]                             // not SHA256
    [InlineData(Good, "sha256:1234")]                          // wrong length
    [InlineData("https://evil.example/NyxGrab-Setup-9.0.0.exe", "sha256:" + Sha)]                                  // other host
    [InlineData("https://github.com/someone/else/releases/download/v9/NyxGrab-Setup-9.0.0.exe", "sha256:" + Sha)] // other repo
    [InlineData("http://github.com/amirsakrGH/NyxGrab/releases/download/v9.0.0/NyxGrab-Setup-9.0.0.exe", "sha256:" + Sha)] // not https
    public void Refuses_an_installer_it_cannot_trust(string url, string? digest)
    {
        var u = UpdateCheckService.Parse(Release("v9.0.0", url, digest), new Version(1, 3, 0))!;
        Assert.Null(u.SetupUrl);   // the banner then opens the release page instead of running anything
        Assert.False(u.CanInstall);
    }

    [Fact, Trait("Category", "Network")]
    public async Task Can_reach_github_and_parse_latest_release()
    {
        // releases are built from the csproj version (the workflow checks the tag), so main is never older than the latest release
        Assert.Null(await new UpdateCheckService().CheckAsync());
    }
}
