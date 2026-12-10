using System.Diagnostics;
using System.IO;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Win32;
using NyxGrab.Helpers;
using NyxGrab.Models;
using NyxGrab.Services;

namespace NyxGrab.ViewModels;

public partial class SettingsViewModel : ObservableObject
{
    readonly SettingsService _store;
    readonly ThemeService _theme;
    readonly LocalizationService _loc;
    readonly DownloadQueueService _queue;
    readonly EngineService _engine;
    readonly UpdateCheckService _updates;

    public SettingsViewModel(SettingsService store, ThemeService theme, LocalizationService loc,
        DownloadQueueService queue, EngineService engine, UpdateCheckService updates)
    {
        (_store, _theme, _loc, _queue, _engine, _updates) = (store, theme, loc, queue, engine, updates);
        LoadSpeed();
    }

    public AppSettings Settings => _store.Current;
    public QualityOption[] VideoQualities => MediaOptions.VideoQualities;
    public string[] VideoFormats => MediaOptions.VideoFormats;
    public string[] AudioFormats => MediaOptions.AudioFormats;
    public int[] AudioBitrates => MediaOptions.AudioBitrates;
    public bool Aria2cFound => ToolPaths.Aria2c != null;

    // Speed limit is stored in KB/s; the UI edits a number plus a KB/MB unit.
    [ObservableProperty] int _speedValue;
    [ObservableProperty] bool _speedIsMb;
    partial void OnSpeedValueChanged(int value) => PushSpeed();
    partial void OnSpeedIsMbChanged(bool value) => PushSpeed();

    void LoadSpeed()
    {
        var kb = Settings.SpeedLimitKBps;
        SpeedIsMb = kb > 0 && kb % 1024 == 0;
        SpeedValue = SpeedIsMb ? kb / 1024 : kb;
    }

    void PushSpeed() => Settings.SpeedLimitKBps = Math.Max(0, SpeedValue) * (SpeedIsMb ? 1024 : 1);

    // Engine tab
    [ObservableProperty] string _ytDlpVersion = "…";
    [ObservableProperty] string _ffmpegVersion = "…";
    [ObservableProperty] string _engineStatus = "";
    [ObservableProperty, NotifyCanExecuteChangedFor(nameof(UpdateEngineCommand))] bool _isUpdating;
    public string AppVersion => UpdateCheckService.CurrentVersionText;
    [ObservableProperty] string _appUpdateStatus = "";
    [ObservableProperty, NotifyPropertyChangedFor(nameof(HasAppUpdate))] string? _appUpdateUrl;
    public bool HasAppUpdate => AppUpdateUrl != null;

    [RelayCommand]
    async Task CheckAppUpdateAsync()
    {
        AppUpdateStatus = Ui.Str("Str.Checking");
        AppUpdateUrl = null;
        try
        {
            var u = await _updates.CheckAsync();
            AppUpdateUrl = u?.Url;
            AppUpdateStatus = u == null ? Ui.Str("Str.UpToDate") : $"{Ui.Str("Str.UpdateAvailable")}: {u.Tag}";
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException or System.Text.Json.JsonException)
        { AppUpdateStatus = Ui.Str("Str.UpdateCheckFailed"); }
    }

    [RelayCommand]
    void OpenAppUpdate()
    {
        if (AppUpdateUrl != null) Process.Start(new ProcessStartInfo(AppUpdateUrl) { UseShellExecute = true });
    }

    public string YtDlpPath => ToolPaths.YtDlp;
    public string FfmpegPath => ToolPaths.Ffmpeg;

    [RelayCommand]
    public async Task RefreshVersionsAsync()
    {
        YtDlpVersion = await _engine.YtDlpVersionAsync();
        FfmpegVersion = await _engine.FfmpegVersionAsync();
        OnPropertyChanged(nameof(YtDlpPath));
    }

    [RelayCommand(CanExecute = nameof(CanUpdate))]
    async Task UpdateEngineAsync()
    {
        IsUpdating = true;
        EngineStatus = Ui.Str("Str.Updating");
        try { EngineStatus = await _engine.UpdateYtDlpAsync(); }
        catch (Exception ex) when (ex is IOException or System.ComponentModel.Win32Exception) { EngineStatus = ex.Message; }
        finally { IsUpdating = false; }
        await RefreshVersionsAsync();
    }
    bool CanUpdate() => !IsUpdating;

    [RelayCommand]
    async Task ClearTempAsync()
    {
        // paused/queued items resume from their .part files
        if (_queue.Items.Any(i => !i.IsFinished)) { EngineStatus = Ui.Str("Str.ClearTempBusy"); return; }
        var n = await _engine.ClearTempAsync();
        EngineStatus = $"{Ui.Str("Str.Cleared")}: {n}";
    }

    [RelayCommand]
    void OpenLogs()
    {
        Directory.CreateDirectory(AppLog.Dir);
        Process.Start("explorer.exe", $"\"{AppLog.Dir}\"");
    }

    [RelayCommand]
    void ResetDefaults()
    {
        if (MessageBox.Show(Ui.Str("Str.ResetConfirm"), "NyxGrab", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
        _store.Reset();
        LoadSpeed();
        OnPropertyChanged(string.Empty); // rebind every setting to the fresh object
        _ = RefreshVersionsAsync();
    }

    [RelayCommand]
    void BrowseVideoDir()
    {
        if (PickFolder(Settings.VideoDir) is { } d) { Settings.VideoDir = d; OnPropertyChanged(nameof(Settings)); }
    }

    [RelayCommand]
    void BrowseAudioDir()
    {
        if (PickFolder(Settings.AudioDir) is { } d) { Settings.AudioDir = d; OnPropertyChanged(nameof(Settings)); }
    }

    [RelayCommand]
    void BrowseCookies()
    {
        var d = new OpenFileDialog { Filter = "cookies.txt|*.txt|*.*|*.*" };
        if (d.ShowDialog() == true) { Settings.CookiesFile = d.FileName; OnPropertyChanged(nameof(Settings)); }
    }

    static string? PickFolder(string current)
    {
        var d = new OpenFolderDialog { InitialDirectory = Directory.Exists(current) ? current : null };
        return d.ShowDialog() == true ? d.FolderName : null;
    }

    /// <summary>Persist, then apply what needs applying (theme, language, queue limit).</summary>
    public void Commit()
    {
        _store.Save();
        _theme.Apply();
        _loc.Apply();
        _queue.Pump();
    }
}
