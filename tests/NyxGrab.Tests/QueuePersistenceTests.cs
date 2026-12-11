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

    static DownloadItemViewModel Item(string id, DownloadState s, bool started = false) =>
        new(Req(id), null!, null!) { State = s, HasStarted = started };

    [Fact]
    public void Snapshot_keeps_unfinished_items_in_order()
    {
        var snap = DownloadQueueService.Snapshot(
        [
            Item("a", DownloadState.Running, true), Item("b", DownloadState.Done, true), Item("c", DownloadState.Paused, true),
            Item("d", DownloadState.Failed, true), Item("e", DownloadState.Queued), Item("f", DownloadState.Canceled),
            Item("g", DownloadState.Processing, true),
        ]);

        Assert.Equal(["a", "c", "e", "g"], snap.Select(s => s.Request.Url[^1..]));
        Assert.Equal([true, true, false, true], snap.Select(s => s.Started));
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
        Assert.False(loaded[0].Started);
        Assert.Equal(Req("b", DownloadMode.Audio), loaded[1].Request);
        Assert.True(loaded[1].Started);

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
    public void Restore_brings_everything_back_paused_and_starts_nothing()
    {
        var h = new HistoryService(_db);
        h.SaveQueue([(Req("a"), true), (Req("b"), false), (Req("c"), false)]);

        // no engine is passed: starting anything would crash, so this also proves nothing auto-resumes
        var q = new DownloadQueueService(new SettingsService(), null!, h, null!, null!);
        q.Restore();
        Assert.Equal(["a", "b", "c"], q.Items.Select(i => i.Request.Url[^1..]));
        Assert.All(q.Items, i => Assert.Equal(DownloadState.Paused, i.State));
        Assert.Equal([true, false, false], q.Items.Select(i => i.HasStarted));

        q.Items[2].State = DownloadState.Canceled;  // a state change is saved right away
        Assert.Equal(2, h.LoadQueue().Count);

        q.RemoveNotStarted();                       // "b" never began; "a" keeps its partial file
        Assert.Equal(["a", "c"], q.Items.Select(i => i.Request.Url[^1..]));

        q.Items[0].State = DownloadState.Running;   // as if it were downloading when the app closes
        q.Shutdown();
        Assert.True(Assert.Single(h.LoadQueue()).Started);
    }

    [Fact]
    public void Rows_from_before_the_started_column_count_as_started()
    {
        using (var c = new SqliteConnection($"Data Source={_db}"))
        {
            c.Open();
            using var cmd = c.CreateCommand();
            cmd.CommandText = "CREATE TABLE queue (pos INTEGER PRIMARY KEY, request TEXT NOT NULL, paused INTEGER NOT NULL);" +
                $"INSERT INTO queue VALUES (0, '{System.Text.Json.JsonSerializer.Serialize(Req("a"))}', 0)";
            cmd.ExecuteNonQuery();
        }
        Assert.True(Assert.Single(new HistoryService(_db).LoadQueue()).Started);
    }
}
