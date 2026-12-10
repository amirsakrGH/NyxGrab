using System.IO;
using NyxGrab.Services;

namespace NyxGrab.Tests;

public class ClearTempTests
{
    [Fact]
    public async Task Removes_top_level_parts_only()
    {
        var dir = Path.Combine(Path.GetTempPath(), $"nyx-clear-{Guid.NewGuid():N}");
        var sub = Directory.CreateDirectory(Path.Combine(dir, "other-app")).FullName;
        File.WriteAllText(Path.Combine(dir, "a.mp4.part"), "x");
        File.WriteAllText(Path.Combine(dir, "a.mp4.ytdl"), "x");
        File.WriteAllText(Path.Combine(dir, "keep.mp4"), "x");
        File.WriteAllText(Path.Combine(sub, "browser.zip.part"), "x"); // another app's download: must survive
        try
        {
            var settings = new SettingsService(); // in-memory change only, never saved
            settings.Current.VideoDir = settings.Current.AudioDir = dir;

            Assert.Equal(2, await new EngineService(settings).ClearTempAsync());
            Assert.True(File.Exists(Path.Combine(dir, "keep.mp4")));
            Assert.True(File.Exists(Path.Combine(sub, "browser.zip.part")));
        }
        finally { Directory.Delete(dir, true); }
    }
}
