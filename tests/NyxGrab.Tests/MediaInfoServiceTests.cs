using NyxGrab.Helpers;
using NyxGrab.Services;

namespace NyxGrab.Tests;

public class MediaInfoServiceTests
{
    [Fact, Trait("Category", "Network")]
    public async Task Fetches_single_video()
    {
        var info = await new MediaInfoService().FetchAsync("https://www.youtube.com/watch?v=jNQXAC9IVRw", CancellationToken.None);
        Assert.False(info.IsPlaylist);
        Assert.Equal("Me at the zoo", info.Title);
        Assert.Single(info.Entries);
    }

    [Fact, Trait("Category", "Network")]
    public async Task Fetches_playlist()
    {
        var info = await new MediaInfoService().FetchAsync("https://www.youtube.com/playlist?list=PLFgquLnL59alCl_2TQvOiD5Vgm1hCaGSI", CancellationToken.None);
        Assert.True(info.IsPlaylist);
        Assert.True(info.Entries.Count > 1);
    }

    [Fact, Trait("Category", "Network")]
    public async Task Bad_url_gives_arabic_error()
    {
        var ex = await Assert.ThrowsAsync<MediaInfoException>(() =>
            new MediaInfoService().FetchAsync("not a url", CancellationToken.None));
        Assert.Contains("الرابط", ex.Message);
    }

    [Theory]
    [InlineData(65, "1:05")]
    [InlineData(3725, "1:02:05")]
    public void Formats_duration(double s, string expected) => Assert.Equal(expected, Format.Duration(s));
}
