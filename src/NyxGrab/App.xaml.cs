using System.IO;
using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using NyxGrab.Services;
using NyxGrab.ViewModels;
using NyxGrab.Views;

namespace NyxGrab;

public partial class App : Application
{
    public static IServiceProvider Services { get; private set; } = null!;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        DispatcherUnhandledException += (_, ev) =>
        {
            NyxGrab.Helpers.AppLog.Write("unhandled: " + ev.Exception);
            MessageBox.Show(ev.Exception.Message, "NyxGrab", MessageBoxButton.OK, MessageBoxImage.Error);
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
        Services.GetRequiredService<DownloadQueueService>().Shutdown();
        Services.GetRequiredService<TrayService>().Dispose();
        base.OnExit(e);
    }
}
