using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Extensions.DependencyInjection;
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
                    .AddSingleton<EngineService>().AddSingleton<HistoryService>().AddSingleton<PostActionService>().AddSingleton<TrayService>().AddTransient<HistoryViewModel>().AddSingleton<MainViewModel>().AddTransient<SettingsViewModel>()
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

    // Set NYX_SHOT=<dir> to dump window screenshots for a visual check.
    static void Shot(Window w, string name)
    {
        var dir = Environment.GetEnvironmentVariable("NYX_SHOT");
        if (dir == null) return;
        var bmp = new System.Windows.Media.Imaging.RenderTargetBitmap((int)w.ActualWidth, (int)w.ActualHeight, 96, 96, System.Windows.Media.PixelFormats.Pbgra32);
        bmp.Render(w);
        var enc = new System.Windows.Media.Imaging.PngBitmapEncoder();
        enc.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bmp));
        using var f = System.IO.File.Create(System.IO.Path.Combine(dir, name + ".png"));
        enc.Save(f);
    }

    // One test: WPF allows a single Application instance per process.
    [Fact]
    public void Both_windows_build_without_binding_errors() => RunSta(sp =>
    {
        var vm = sp.GetRequiredService<MainViewModel>();
        vm.Info = new NyxGrab.Models.MediaInfo { SourceUrl = "u", Title = "عنوان تجريبي", Channel = "قناة", Duration = 215 };
        var m = new MainWindow(vm, sp.GetRequiredService<SettingsService>());
        m.Show(); m.UpdateLayout(); Shot(m, "main");
        var h = new HistoryWindow(sp.GetRequiredService<HistoryViewModel>());
        h.Show(); h.UpdateLayout(); Shot(h, "history");
        var w = new SettingsWindow(sp.GetRequiredService<SettingsViewModel>());
        w.Show(); w.UpdateLayout(); Shot(w, "settings");
        w.Close(); h.Close(); m.Close(); // closing the first window ends the app, so close last
    });
}
