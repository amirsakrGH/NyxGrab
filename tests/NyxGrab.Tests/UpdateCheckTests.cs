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

    [Fact, Trait("Category", "Network")]
    public async Task Can_reach_github_and_parse_latest_release()
    {
        // v1.0.0 is the latest release and this build is 1.0.0, so no update is expected
        Assert.Null(await new UpdateCheckService().CheckAsync());
    }
}
