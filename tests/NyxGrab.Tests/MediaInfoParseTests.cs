using NyxGrab.Services;

namespace NyxGrab.Tests;

/// <summary>Offline: JSON in the shape yt-dlp prints for -J --flat-playlist.</summary>
public class MediaInfoParseTests
{
    [Fact]
    public void Single_video()
    {
        var info = MediaInfoService.Parse("https://youtu.be/abc", """
            {"id":"abc","title":"Song","channel":"Chan","duration":65.0,
             "thumbnail":"https://i.ytimg.com/abc.jpg","webpage_url":"https://www.youtube.com/watch?v=abc"}
            """);

        Assert.False(info.IsPlaylist);
        Assert.Equal("Song", info.Title);
        Assert.Equal(65.0, info.Duration);
        var e = Assert.Single(info.Entries);
        Assert.Equal("https://www.youtube.com/watch?v=abc", e.Url); // canonical URL, not the short link
        Assert.Equal("https://i.ytimg.com/abc.jpg", e.Thumbnail);
    }

    [Fact]
    public void Playlist_entries_fallbacks_and_thumbnail_choice()
    {
        var info = MediaInfoService.Parse("https://www.youtube.com/playlist?list=PL1", """
            {"_type":"playlist","title":"My list","uploader":"Up","entries":[
              {"id":"a1","title":"A","url":"https://www.youtube.com/watch?v=a1","duration":10,
               "thumbnails":[{"url":"small","width":120},{"url":"big","width":1280},{"url":"mid","width":320}]},
              {"id":"b2","thumbnails":[{"url":"t1","width":90},{"url":"t2","width":120}]},
              null
            ]}
            """);

        Assert.True(info.IsPlaylist);
        Assert.Equal("Up", info.Channel);                 // no "channel": falls back to uploader
        Assert.Equal(2, info.Entries.Count);              // the null entry (deleted video) is skipped
        Assert.Equal("mid", info.Entries[0].Thumbnail);   // smallest one that is still >= 160px
        Assert.Equal("mid", info.Thumbnail);              // playlist cover = first entry's
        Assert.Equal("https://www.youtube.com/watch?v=b2", info.Entries[1].Url); // built from the id
        Assert.Equal("(بدون عنوان)", info.Entries[1].Title);
        Assert.Equal("t2", info.Entries[1].Thumbnail);    // all too small: take the last
        Assert.Null(info.Entries[1].Duration);
        Assert.False(info.HasCurrentVideo);
        Assert.False(info.IsMix);
    }

    [Theory]
    [InlineData("https://www.youtube.com/watch?v=abc&list=PL1", true, false)]
    [InlineData("https://www.youtube.com/watch?v=abc&list=RDabc", true, true)]
    [InlineData("https://www.youtube.com/playlist?list=RDabc", false, true)]
    public void Playlist_link_flags(string url, bool hasCurrent, bool isMix)
    {
        var info = MediaInfoService.Parse(url, """{"_type":"playlist","title":"L"}""");
        Assert.Empty(info.Entries); // no "entries" key at all
        Assert.Equal(hasCurrent, info.HasCurrentVideo);
        Assert.Equal(isMix, info.IsMix);
    }
}
