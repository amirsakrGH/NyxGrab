using System.IO;
using NyxGrab.Services;

namespace NyxGrab.Tests;

public class HistoryServiceTests
{
    [Fact]
    public void Add_list_delete_clear()
    {
        var db = Path.Combine(Path.GetTempPath(), $"nyx-{Guid.NewGuid()}.db");
        var h = new HistoryService(db);
        h.Add("أغنية", "https://youtu.be/x", "Audio", @"C:\a.mp3", 1234);
        h.Add("Video", "https://youtu.be/y", "Video", @"C:\b.mp4", 99);

        var list = h.List();
        Assert.Equal(2, list.Count);
        Assert.Equal("Video", list[0].Title);   // newest first
        Assert.Equal("أغنية", list[1].Title);   // Arabic survives the round trip

        h.Delete(list[0].Id);
        Assert.Single(h.List());
        h.Clear();
        Assert.Empty(h.List());
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        File.Delete(db);
    }
}
