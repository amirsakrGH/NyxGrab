using System.IO;
using NyxGrab.Helpers;
using NyxGrab.Models;
using NyxGrab.Services;

namespace NyxGrab.Tests;

public class ClearTempTests
{
    [Fact]
    public async Task Removes_only_nyxgrabs_own_temp_folder()
    {
        var dir = Path.Combine(Path.GetTempPath(), $"nyx-clear-{Guid.NewGuid():N}");
        var temp = Directory.CreateDirectory(ArgsBuilder.TempDir(dir)).FullName;
        File.WriteAllText(Path.Combine(temp, "a.mp4.part"), "x");
        File.WriteAllText(Path.Combine(temp, "a.mp4.ytdl"), "x");
        File.WriteAllText(Path.Combine(dir, "keep.mp4"), "x");
        File.WriteAllText(Path.Combine(dir, "browser.zip.part"), "x"); // another app's download in the same folder: must survive
        try
        {
            var settings = new SettingsService(); // in-memory change only, never saved
            settings.Current.VideoDir = settings.Current.AudioDir = dir;

            Assert.Equal(2, await new EngineService(settings).ClearTempAsync());
            Assert.False(Directory.Exists(temp));
            Assert.True(File.Exists(Path.Combine(dir, "keep.mp4")));
            Assert.True(File.Exists(Path.Combine(dir, "browser.zip.part")));
        }
        finally { Directory.Delete(dir, true); }
    }

    [Fact]
    public void Downloads_go_through_the_temp_folder()
    {
        var s = new AppSettings { VideoDir = @"D:\Videos" };
        var a = ArgsBuilder.Build(new DownloadRequest("https://www.youtube.com/watch?v=x", "t", null, DownloadMode.Video, 1080, "mp4", "mp3", 192), s, "x.path");
        Assert.Contains(@"home:D:\Videos", a);
        Assert.Contains(@"temp:D:\Videos\.nyxgrab-temp", a);
        Assert.Equal(s.FileTemplate, a[a.IndexOf("-o") + 1]);
    }

    [Fact]
    public void Unknown_language_falls_back_to_english()
    {
        var settings = new SettingsService();
        settings.Current.Language = "fr";
        var loc = new LocalizationService(settings);
        try { loc.Apply(); } catch (NullReferenceException) { } // no WPF Application in tests; only the fallback is checked
        Assert.Equal("en", settings.Current.Language);
    }
}
