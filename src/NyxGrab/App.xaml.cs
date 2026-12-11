using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using NyxGrab.Services;
using NyxGrab.ViewModels;
using NyxGrab.Views;

namespace NyxGrab;

public partial class App : Application
{
    public static IServiceProvider Services { get; private set; } = null!;

    // Same name as AppMutex in installer\NyxGrab.iss. A second copy would restore the saved queue
    // and download the same files at the same time as the first one.
    const string InstanceName = "NyxGrab-B6C4F2A1-7E3D-4C59-9A18-5D0E2F7A9B31";
    static Mutex? _instance; // kept in a field so it lives as long as the process
    static EventWaitHandle? _showSignal;

    /// <summary>A verified installer to start once the app has saved its state and let go of its lock.</summary>
    public static string? InstallerOnExit { get; set; }

    [DllImport("user32.dll")]
    static extern bool AllowSetForegroundWindow(int processId);

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _instance = new Mutex(true, InstanceName, out bool first);
        _showSignal = new EventWaitHandle(false, EventResetMode.AutoReset, InstanceName + "-show");
        if (!first)
        {
            AllowSetForegroundWindow(-1); // let the running copy bring its window to the front
            _showSignal.Set();
            Shutdown();
            return;
        }
        ThreadPool.RegisterWaitForSingleObject(_showSignal,
            (_, _) => Dispatcher.BeginInvoke(TrayService.ShowMainWindow), null, Timeout.Infinite, false);
        UpdateCheckService.DeleteDownloadedSetup();

        DispatcherUnhandledException += (_, ev) =>
        {
            NyxGrab.Helpers.AppLog.Write("unhandled: " + ev.Exception);
            NyxGrab.Helpers.Ui.Message(ev.Exception.Message, MessageBoxButton.OK, MessageBoxImage.Error);
            // keep running only if the main window is up; a startup failure would leave an invisible process
            ev.Handled = MainWindow?.IsLoaded == true;
        };
        TaskScheduler.UnobservedTaskException += (_, ev) => NyxGrab.Helpers.AppLog.Write("unobserved: " + ev.Exception);

        Services = new ServiceCollection()
            .AddSingleton<SettingsService>()
            .AddSingleton<ThemeService>()
            .AddSingleton<LocalizationService>()
            .AddSingleton<MediaInfoService>()
            .AddSingleton<DownloadEngineService>()
            .AddSingleton<DownloadQueueService>()
            .AddSingleton<EngineService>()
            .AddSingleton<UpdateCheckService>()
            .AddSingleton<HistoryService>()
            .AddSingleton<PostActionService>()
            .AddSingleton<TrayService>()
            .AddTransient<HistoryViewModel>()
            .AddTransient<HistoryWindow>()
            .AddSingleton<MainViewModel>()
            .AddTransient<SettingsViewModel>()
            .AddTransient<SettingsWindow>()
            .AddTransient<MainWindow>()
            .BuildServiceProvider();

        Services.GetRequiredService<ThemeService>().Apply();
        Services.GetRequiredService<LocalizationService>().Apply();
        Services.GetRequiredService<TrayService>(); // creates the tray icon (needs the language resources loaded)
        MainWindow = Services.GetRequiredService<MainWindow>();
        MainWindow.Show();
        Services.GetRequiredService<DownloadQueueService>().Restore();

        if (Services.GetRequiredService<SettingsService>().Current.CheckAppUpdates)
            _ = Services.GetRequiredService<MainViewModel>().CheckForUpdateAsync();

        if (Services.GetRequiredService<SettingsService>().Current.AutoUpdateEngine)
            _ = UpdateEngineQuietlyAsync();
    }

    // Offline or a locked file must never bother the user: failures only go to the log.
    static async Task UpdateEngineQuietlyAsync()
    {
        try { await Services.GetRequiredService<EngineService>().UpdateYtDlpAsync(); }
        catch (Exception ex) when (ex is IOException or System.ComponentModel.Win32Exception)
        { NyxGrab.Helpers.AppLog.Write("auto-update failed: " + ex.Message); }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        if (Services == null) { base.OnExit(e); return; } // the second copy that only woke up the first one
        Services.GetRequiredService<DownloadQueueService>().Shutdown();
        Services.GetRequiredService<TrayService>().Dispose();
        if (InstallerOnExit is { } setup)
        {
            // setup checks this lock (AppMutex) and would refuse to run while it is held
            _instance?.ReleaseMutex();
            // /CLOSEAPPLICATIONS: if this process is still exiting, setup waits for it instead of failing on locked files
            var psi = new System.Diagnostics.ProcessStartInfo(setup) { ArgumentList = { "/SILENT", "/CLOSEAPPLICATIONS", "/relaunch=1" } };
            try { System.Diagnostics.Process.Start(psi); }
            catch (System.ComponentModel.Win32Exception ex) { NyxGrab.Helpers.AppLog.Write("could not start the update: " + ex.Message); }
        }
        base.OnExit(e);
    }
}
