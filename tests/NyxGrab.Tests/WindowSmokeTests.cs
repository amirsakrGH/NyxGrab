using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Extensions.DependencyInjection;
using NyxGrab.Models;
using NyxGrab.Services;
using NyxGrab.ViewModels;
using NyxGrab.Views;

namespace NyxGrab.Tests;

/// <summary>Builds the real windows on an STA thread and fails on XAML or binding errors.</summary>
public class WindowSmokeTests
{
    class Collector : TraceListener
    {
        public List<string> Errors { get; } = [];
        public override void Write(string? m) { }
        public override void WriteLine(string? m) { if (m != null) Errors.Add(m); }
    }

    static void RunSta(Action<IServiceProvider> body)
    {
        Exception? failure = null;
        var listener = new Collector();
        var t = new Thread(() =>
        {
            try
            {
                var app = new Application { ThemeMode = ThemeMode.Dark };
                foreach (var f in new[] { "Styles", "Theme.Dark", "Strings.ar" })
                    app.Resources.MergedDictionaries.Add(new ResourceDictionary
                    { Source = new Uri($"pack://application:,,,/NyxGrab;component/Resources/{f}.xaml") });
                app.Resources["BoolToVis"] = new BooleanToVisibilityConverter();
                PresentationTraceSources.DataBindingSource.Listeners.Add(listener);
                PresentationTraceSources.DataBindingSource.Switch.Level = SourceLevels.Error;

                var sp = new ServiceCollection()
                    .AddSingleton<SettingsService>().AddSingleton<ThemeService>().AddSingleton<LocalizationService>()
                    .AddSingleton<MediaInfoService>().AddSingleton<DownloadEngineService>().AddSingleton<DownloadQueueService>()
                    .AddSingleton<EngineService>().AddSingleton<UpdateCheckService>().AddSingleton<HistoryService>().AddSingleton<PostActionService>().AddSingleton<TrayService>().AddTransient<HistoryViewModel>().AddSingleton<MainViewModel>().AddTransient<SettingsViewModel>()
                    .BuildServiceProvider();
                body(sp);
            }
            catch (Exception e) { failure = e; }
        });
        t.SetApartmentState(ApartmentState.STA);
        t.Start();
        t.Join();
        Assert.Null(failure);
        Assert.Empty(listener.Errors);
    }

    // Set NYX_SHOT=<dir> to dump window screenshots (README images).
    static void Shot(Window w, string name)
    {
        var dir = Environment.GetEnvironmentVariable("NYX_SHOT");
        if (dir == null) return;
        // Render the window itself (rendering its content alone comes out mirrored for RTL), drawn 2x through a brush.
        var bounds = System.Windows.Media.VisualTreeHelper.GetDescendantBounds(w);
        var dv = new System.Windows.Media.DrawingVisual();
        using (var dc = dv.RenderOpen())
            dc.DrawRectangle(new System.Windows.Media.VisualBrush(w), null, new Rect(0, 0, bounds.Width * 2, bounds.Height * 2));
        var bmp = new System.Windows.Media.Imaging.RenderTargetBitmap((int)(bounds.Width * 2), (int)(bounds.Height * 2), 96, 96, System.Windows.Media.PixelFormats.Pbgra32);
        bmp.Render(dv);
        var enc = new System.Windows.Media.Imaging.PngBitmapEncoder();
        enc.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bmp));
        using var f = System.IO.File.Create(System.IO.Path.Combine(dir, name + ".png"));
        enc.Save(f);
    }

    /// <summary>Lets async image downloads finish before a screenshot.</summary>
    static void Pump(int ms)
    {
        var frame = new System.Windows.Threading.DispatcherFrame();
        var t = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(ms) };
        t.Tick += (_, _) => { t.Stop(); frame.Continue = false; };
        t.Start();
        System.Windows.Threading.Dispatcher.PushFrame(frame);
    }

    // README screenshots: real metadata/thumbnails of the CC-BY Blender open movies. Needs network.
    static void Scenes(IServiceProvider sp, MainViewModel vm, MainWindow m)
    {
        var svc = sp.GetRequiredService<MediaInfoService>();
        string[] ids = ["aqz-KE-bpKQ", "eRsGyueVLvQ", "R6MlUcmOul8", "TLkA0RELQ1g", "WhWc3b3KhnY"];
        var infos = ids.Select(id => svc.FetchAsync("https://www.youtube.com/watch?v=" + id, CancellationToken.None).GetAwaiter().GetResult()).ToList();
        var entries = infos.Select(i => i.Entries[0]).ToList();

        vm.Update = null; // keep the README screenshots free of the banner
        m.Width = 860; m.Height = 700;
        vm.Url = "https://www.youtube.com/watch?v=aqz-KE-bpKQ";
        foreach (var e in entries) vm.Entries.Add(new EntryViewModel(e));
        vm.Info = new NyxGrab.Models.MediaInfo
        {
            SourceUrl = vm.Url, Title = "Blender Open Movies", Channel = "Blender", IsPlaylist = true,
            Thumbnail = entries[0].Thumbnail, Entries = entries,
        };
        m.UpdateLayout(); Pump(7000); m.UpdateLayout();
        Shot(m, "preview");

        vm.Info = null; vm.Entries.Clear(); vm.Url = "";
        var queue = sp.GetRequiredService<DownloadQueueService>();
        var engine = sp.GetRequiredService<DownloadEngineService>();
        NyxGrab.Models.DownloadRequest Req(NyxGrab.Models.MediaEntry e, NyxGrab.Models.DownloadMode mode) =>
            new(e.Url, e.Title, e.Thumbnail, mode, 1080, "mp4", "mp3", 320);
        var items = new[]
        {
            (entries[1], NyxGrab.Models.DownloadMode.Video, NyxGrab.Models.DownloadState.Running, 63.0, "4.2 MB/s", "148 MB", "0:12"),
            (entries[2], NyxGrab.Models.DownloadMode.Audio, NyxGrab.Models.DownloadState.Processing, 100.0, "", "9.4 MB", ""),
            (entries[0], NyxGrab.Models.DownloadMode.Video, NyxGrab.Models.DownloadState.Done, 100.0, "", "", ""),
            (entries[3], NyxGrab.Models.DownloadMode.Video, NyxGrab.Models.DownloadState.Queued, 0.0, "", "", ""),
        };
        foreach (var (e, mode, state, pct, speed, size, eta) in items)
            queue.Items.Add(new DownloadItemViewModel(Req(e, mode), queue, engine)
            { State = state, Percent = pct, SpeedText = speed, SizeText = size, EtaText = eta });
        m.Height = 600;
        m.UpdateLayout(); Pump(4000); m.UpdateLayout();
        Shot(m, "downloads");
    }

    // The playlist header checkbox: some -> all -> none, and Download is off with nothing ticked.
    static void SelectAllCycles(MainViewModel vm)
    {
        var entries = Enumerable.Range(0, 3).Select(n => new NyxGrab.Models.MediaEntry($"id{n}", $"t{n}", null, null, null, $"https://www.youtube.com/watch?v=x{n}")).ToList();
        vm.SetEntries(entries);
        vm.Info = new NyxGrab.Models.MediaInfo { SourceUrl = "u", Title = "list", IsPlaylist = true, Entries = entries };
        Assert.Equal(true, vm.AllSelected);
        vm.Entries[1].IsSelected = false;
        Assert.Null(vm.AllSelected);                      // some
        Assert.Equal("2 / 3", vm.SelectionText);
        vm.AllSelected = false;                           // what WPF sends when the "some" box is clicked
        Assert.Equal(true, vm.AllSelected);               // -> all
        vm.AllSelected = false;
        Assert.Equal(false, vm.AllSelected);              // -> none
        Assert.False(vm.DownloadCommand.CanExecute(null));
        vm.WholePlaylist = false;                         // "current video only" needs no ticks
        Assert.True(vm.DownloadCommand.CanExecute(null));
        vm.WholePlaylist = true;
        vm.SetEntries([]);
    }

    // One test: WPF allows a single Application instance per process.
    [Fact]
    public void Both_windows_build_without_binding_errors() => RunSta(sp =>
    {
        var vm = sp.GetRequiredService<MainViewModel>();
        vm.Info = new NyxGrab.Models.MediaInfo { SourceUrl = "u", Title = "عنوان تجريبي", Channel = "قناة", Duration = 215 };
        vm.Update = new UpdateInfo("v9.9.9", "https://example.com"); // exercise the banner bindings
        var m = new MainWindow(vm, sp.GetRequiredService<SettingsService>());
        m.Show(); m.UpdateLayout();
        SelectAllCycles(vm);
        vm.IsBusy = true; m.UpdateLayout(); vm.IsBusy = false; // the loading card builds and animates
        if (Environment.GetEnvironmentVariable("NYX_SHOT") != null) Scenes(sp, vm, m);
        var h = new HistoryWindow(sp.GetRequiredService<HistoryViewModel>());
        h.Show(); h.UpdateLayout();
        var w = new SettingsWindow(sp.GetRequiredService<SettingsViewModel>());
        w.Show(); w.UpdateLayout();
        if (Environment.GetEnvironmentVariable("NYX_SHOT") != null)
        {
            w.Width = 680; w.Height = 700;
            ((TabControl)w.Content).SelectedIndex = 1; w.UpdateLayout(); Shot(w, "settings");
        }
        w.Close(); h.Close(); m.Close(); // closing the first window ends the app, so close last
    });
}
