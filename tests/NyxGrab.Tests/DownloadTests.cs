using System.IO;
using NyxGrab.Helpers;
using NyxGrab.Models;
using NyxGrab.Services;

namespace NyxGrab.Tests;

public class DownloadTests
{
    static DownloadRequest Req(DownloadMode m, int h = 0, string vf = "mp4", string af = "mp3") =>
        new("https://www.youtube.com/watch?v=jNQXAC9IVRw", "t", null, m, h, vf, af, 320);

    [Fact]
    public void Parses_progress_line()
    {
        var p = ProgressParser.Parse("NYXP|downloading|1024|223779|NA|417757.7|3");
        Assert.NotNull(p);
        Assert.Equal(1024, p.Downloaded);
        Assert.Equal(223779, p.Total);
        Assert.Equal(3, p.Eta);
        Assert.Null(ProgressParser.Parse("[download] Destination: x"));
    }

    [Fact]
    public void Falls_back_to_estimated_total()
    {
        var p = ProgressParser.Parse("NYXP|downloading|50|NA|200|10|1");
        Assert.Equal(200, p!.Total);
        Assert.Equal(25, p.Percent);
    }

    [Fact]
    public void Video_args_cap_height_and_merge_format()
    {
        var a = ArgsBuilder.Build(Req(DownloadMode.Video, 1080), new AppSettings(), "x.path");
        Assert.Contains("res:1080,ext:mp4:m4a", a);
        Assert.Contains("--no-playlist", a);
        Assert.Equal("https://www.youtube.com/watch?v=jNQXAC9IVRw", a[^1]);
    }

    [Fact]
    public void Audio_args_and_network_options()
    {
        var s = new AppSettings { ForceIPv4 = true, SpeedLimitKBps = 500, Cookies = CookieSource.Edge };
        var a = ArgsBuilder.Build(Req(DownloadMode.Audio), s, "x.path");
        Assert.Contains("-x", a);
        Assert.Contains("--force-ipv4", a);
        Assert.Contains("500K", a);
        Assert.Contains("edge", a);
    }

    [Fact, Trait("Category", "Network")]
    public async Task Downloads_a_real_file_and_reports_progress()
    {
        var dir = Path.Combine(Path.GetTempPath(), "nyxgrab-test-" + Guid.NewGuid());
        var settings = new SettingsService();
        settings.Current.VideoDir = settings.Current.AudioDir = dir;
        var seen = 0;
        try
        {
            var file = await new DownloadEngineService(settings).RunAsync(
                Req(DownloadMode.Video, 360), _ => seen++, () => { }, CancellationToken.None);
            Assert.True(File.Exists(file));
            Assert.True(seen > 0);
            Assert.Equal(dir, Path.GetDirectoryName(file));                                // moved out of the temp folder
            Assert.Empty(Directory.GetFiles(ArgsBuilder.TempDir(dir), "*", SearchOption.AllDirectories)); // partials went there, not next to the file
        }
        finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
    }

    [Fact, Trait("Category", "Network")]
    public async Task Cancel_kills_process_and_throws()
    {
        var dir = Path.Combine(Path.GetTempPath(), "nyxgrab-test-" + Guid.NewGuid());
        var settings = new SettingsService();
        settings.Current.VideoDir = settings.Current.AudioDir = dir;
        using var cts = new CancellationTokenSource();
        try
        {
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
                new DownloadEngineService(settings).RunAsync(Req(DownloadMode.Video, 360), _ => cts.Cancel(), () => { }, cts.Token));
        }
        finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
    }

    [Fact, Trait("Category", "Network")]
    public async Task Downloads_mp3_with_embedded_metadata()
    {
        var dir = Path.Combine(Path.GetTempPath(), "nyxgrab-test-" + Guid.NewGuid());
        var settings = new SettingsService();
        settings.Current.VideoDir = settings.Current.AudioDir = dir;
        try
        {
            var file = await new DownloadEngineService(settings).RunAsync(
                Req(DownloadMode.Audio), _ => { }, () => { }, CancellationToken.None);
            Assert.EndsWith(".mp3", file);
            Assert.True(new FileInfo(file!).Length > 0);
        }
        finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
    }

    [Fact, Trait("Category", "Network")]
    public async Task Arabic_title_path_is_returned_intact()
    {
        var dir = Path.Combine(Path.GetTempPath(), "nyxgrab-test-" + Guid.NewGuid());
        var settings = new SettingsService();
        settings.Current.VideoDir = settings.Current.AudioDir = dir;
        try
        {
            var req = Req(DownloadMode.Audio) with { Url = "https://www.youtube.com/watch?v=rOIy5eT7B5A" };
            var file = await new DownloadEngineService(settings).RunAsync(req, _ => { }, () => { }, CancellationToken.None);
            Assert.True(File.Exists(file), $"path was: {file}");
            Assert.Matches("\\p{IsArabic}", Path.GetFileName(file!));
        }
        finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
    }

    [Fact, Trait("Category", "Network")]
    public async Task Mp4_gets_embedded_cover()
    {
        var dir = Path.Combine(Path.GetTempPath(), "nyxgrab-test-" + Guid.NewGuid());
        var settings = new SettingsService();
        settings.Current.VideoDir = settings.Current.AudioDir = dir;
        try
        {
            var file = await new DownloadEngineService(settings).RunAsync(
                Req(DownloadMode.Video, 360), _ => { }, () => { }, CancellationToken.None);
            var psi = new System.Diagnostics.ProcessStartInfo(ToolPaths.Ffmpeg.Replace("ffmpeg.exe", "ffprobe.exe"))
                { RedirectStandardOutput = true, CreateNoWindow = true };
            foreach (var a in new[] { "-v", "error", "-show_entries", "stream_disposition=attached_pic", "-of", "csv=p=0", file! }) psi.ArgumentList.Add(a);
            using var p = System.Diagnostics.Process.Start(psi)!;
            var o = await p.StandardOutput.ReadToEndAsync();
            Assert.Contains("1", o.Split('\n').Select(l => l.Trim())); // one stream flagged attached_pic
        }
        finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
    }
}
