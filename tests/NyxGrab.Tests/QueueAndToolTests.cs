using System.IO;
using NyxGrab.Helpers;
using NyxGrab.Models;
using NyxGrab.Services;
using NyxGrab.ViewModels;

namespace NyxGrab.Tests;

public class QueueAndToolTests
{
    static DownloadItemViewModel Item(DownloadState s) =>
        new(new DownloadRequest("u", "t", null, DownloadMode.Video, 0, "mp4", "mp3", 320), null!, null!) { State = s };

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
