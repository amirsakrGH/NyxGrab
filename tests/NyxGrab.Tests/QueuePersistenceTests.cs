using System.IO;
using Microsoft.Data.Sqlite;
using NyxGrab.Models;
using NyxGrab.Services;
using NyxGrab.ViewModels;

namespace NyxGrab.Tests;

public class QueuePersistenceTests : IDisposable
{
    readonly string _db = Path.Combine(Path.GetTempPath(), $"nyx-queue-{Guid.NewGuid():N}.db");

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        File.Delete(_db);
    }

    static DownloadRequest Req(string id, DownloadMode mode = DownloadMode.Video) =>
        new($"https://www.youtube.com/watch?v={id}", $"title {id}", null, mode, 1080, "mkv", "flac", 256);

    static DownloadItemViewModel Item(string id, DownloadState s) => new(Req(id), null!, null!) { State = s };

    [Fact]
    public void Snapshot_keeps_unfinished_items_in_order()
    {
        var snap = DownloadQueueService.Snapshot(
        [
            Item("a", DownloadState.Running), Item("b", DownloadState.Done), Item("c", DownloadState.Paused),
            Item("d", DownloadState.Failed), Item("e", DownloadState.Queued), Item("f", DownloadState.Canceled),
            Item("g", DownloadState.Processing),
        ]);

        Assert.Equal(["a", "c", "e", "g"], snap.Select(s => s.Request.Url[^1..]));
        Assert.Equal([false, true, false, false], snap.Select(s => s.Paused)); // running/processing resume next time
    }

    [Fact]
    public void Queue_round_trips_through_the_database()
    {
        var h = new HistoryService(_db);
        h.SaveQueue([(Req("a"), false), (Req("b", DownloadMode.Audio), true)]);
        h.SaveQueue([(Req("a"), false), (Req("b", DownloadMode.Audio), true)]); // saving again replaces, not appends

        var loaded = new HistoryService(_db).LoadQueue(); // a new instance = after a restart
        Assert.Equal(2, loaded.Count);
        Assert.Equal(Req("a"), loaded[0].Request);       // every field survives (records compare by value)
        Assert.False(loaded[0].Paused);
        Assert.Equal(Req("b", DownloadMode.Audio), loaded[1].Request);
        Assert.True(loaded[1].Paused);

        h.SaveQueue([]);
        Assert.Empty(h.LoadQueue());
    }

    [Fact]
    public void Broken_rows_are_skipped()
    {
        var h = new HistoryService(_db);
        h.SaveQueue([(Req("a"), false)]);
        using (var c = new SqliteConnection($"Data Source={_db}"))
        {
            c.Open();
            using var cmd = c.CreateCommand();
            cmd.CommandText = "INSERT INTO queue (pos, request, paused) VALUES (1, 'not json', 0), (2, '{}', 0)";
            cmd.ExecuteNonQuery();
        }

        var loaded = Assert.Single(h.LoadQueue()); // bad JSON and a row without a URL are dropped
        Assert.Equal(Req("a"), loaded.Request);
    }

    [Fact]
    public void Restore_brings_back_items_and_exit_saves_running_as_resumable()
    {
        var h = new HistoryService(_db);
        h.SaveQueue([(Req("a"), true), (Req("b"), true)]);

        // all saved items are paused, so Restore starts nothing and no yt-dlp process is needed
        var q = new DownloadQueueService(new SettingsService(), null!, h, null!, null!);
        q.Restore();
        Assert.Equal(["a", "b"], q.Items.Select(i => i.Request.Url[^1..]));
        Assert.All(q.Items, i => Assert.Equal(DownloadState.Paused, i.State));

        q.Items[1].State = DownloadState.Canceled;  // a state change is saved right away
        Assert.Single(h.LoadQueue());

        q.Items[0].State = DownloadState.Running;   // as if it were downloading when the app closes
        q.Shutdown();
        var saved = Assert.Single(h.LoadQueue());
        Assert.False(saved.Paused);                  // comes back queued, so it continues by itself
    }
}
