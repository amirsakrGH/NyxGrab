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

    [Fact, Trait("Category", "Network")]
    public async Task Can_reach_github_and_parse_latest_release()
    {
        // releases are built from the csproj version (the workflow checks the tag), so main is never older than the latest release
        Assert.Null(await new UpdateCheckService().CheckAsync());
    }
}
