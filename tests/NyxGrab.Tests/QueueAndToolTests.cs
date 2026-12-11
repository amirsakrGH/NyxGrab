using System.IO;
using NyxGrab.Helpers;
using NyxGrab.Models;
using NyxGrab.Services;
using NyxGrab.ViewModels;

namespace NyxGrab.Tests;

public class QueueAndToolTests
{
    static DownloadItemViewModel Item(DownloadState s, string url = "u") =>
        new(new DownloadRequest(url, "t", null, DownloadMode.Video, 0, "mp4", "mp3", 320), null!, null!) { State = s };

    [Fact]
    public void Starts_from_the_top_of_the_list()
    {
        var items = new[] { Item(DownloadState.Done, "1"), Item(DownloadState.Running, "2"), Item(DownloadState.Queued, "3"),
                            Item(DownloadState.Queued, "4"), Item(DownloadState.Queued, "5") };
        Assert.Equal(["3", "4"], DownloadQueueService.NextToStart(items, 3).Select(i => i.Request.Url)); // 1 running + 2 free slots
        Assert.Empty(DownloadQueueService.NextToStart(items, 1));
    }

    [Fact]
    public void Pause_all_and_clear_completed()
    {
        var q = new DownloadQueueService(new SettingsService(), null!, null!, null!, null!);
        foreach (var s in new[] { DownloadState.Done, DownloadState.Queued, DownloadState.Paused, DownloadState.Done, DownloadState.Failed })
            q.Items.Add(new DownloadItemViewModel(new DownloadRequest("u", "t", null, DownloadMode.Video, 0, "mp4", "mp3", 320), q, null!) { State = s });

        q.PauseAll();
        Assert.Equal(DownloadState.Paused, q.Items[1].State); // queued -> paused, nothing starts

        q.ClearDone();
        Assert.Equal([DownloadState.Paused, DownloadState.Paused, DownloadState.Failed], q.Items.Select(i => i.State));
    }

    [Theory]
    [InlineData("ERROR: unable to download video data: HTTP Error 403: Forbidden", true)]
    [InlineData("ERROR: [download] Got error: HTTP Error 403: Forbidden", true)]
    [InlineData("ERROR: [youtube] x: Private video", false)]   // retrying cannot help
    [InlineData("HTTP Error 429: Too Many Requests", false)]   // retrying at once makes it worse
    public void Only_a_403_is_retried_by_itself(string error, bool expected) =>
        Assert.Equal(expected, DownloadEngineService.IsTransient(error));

    [Theory]
    [InlineData(DownloadState.Done, DownloadState.Done, true)]
    [InlineData(DownloadState.Failed, DownloadState.Done, true)]       // last one failed: still run shutdown/open folder
    [InlineData(DownloadState.Failed, DownloadState.Paused, true)]     // a paused item does not hold the batch open
    [InlineData(DownloadState.Done, DownloadState.Running, false)]
    [InlineData(DownloadState.Done, DownloadState.Queued, false)]
    [InlineData(DownloadState.Canceled, DownloadState.Done, false)]    // the user is at the computer
    [InlineData(DownloadState.Paused, DownloadState.Done, false)]
    public void Batch_ends_only_on_a_natural_last_end(DownloadState ended, DownloadState other, bool expected)
    {
        var e = Item(ended);
        Assert.Equal(expected, DownloadQueueService.IsBatchOver(e, [e, Item(other)]));
    }

    [Fact]
    public void Picks_the_copy_with_the_higher_file_version()
    {
        var versioned = typeof(QueueAndToolTests).Assembly.Location; // has a file version (1.0.0.0)
        var plain = Path.Combine(Path.GetTempPath(), $"nyx-{Guid.NewGuid():N}.exe"); // no version info: 0.0.0.0
        var plain2 = plain + "2.exe";
        File.WriteAllText(plain, "x");
        File.WriteAllText(plain2, "x");
        try
        {
            Assert.Equal(plain, ToolPaths.Pick(Path.Combine(Path.GetTempPath(), "missing.exe"), plain)); // never updated
            Assert.Equal(versioned, ToolPaths.Pick(plain, versioned)); // newer app install bundles a newer copy
            Assert.Equal(versioned, ToolPaths.Pick(versioned, plain)); // updated copy is newer
            Assert.Equal(plain, ToolPaths.Pick(plain, plain2));        // same version: keep the updated copy
        }
        finally { File.Delete(plain); File.Delete(plain2); }
    }
}
