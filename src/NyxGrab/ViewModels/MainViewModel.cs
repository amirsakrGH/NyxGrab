using System.Collections.ObjectModel;
using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NyxGrab.Helpers;
using NyxGrab.Models;
using NyxGrab.Services;

namespace NyxGrab.ViewModels;

public record QualityOption(string Label, int Height);

public partial class MainViewModel(ThemeService theme, LocalizationService localization, MediaInfoService mediaInfo,
    DownloadQueueService queue, SettingsService settings, UpdateCheckService updates) : ObservableObject
{
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(FetchCommand))]
    string _url = "";

    [ObservableProperty, NotifyPropertyChangedFor(nameof(HasInfo), nameof(DurationText))]
    MediaInfo? _info;

    [ObservableProperty] string? _error;
    [ObservableProperty] bool _isBusy;
    /// <summary>For a watch?v=..&amp;list=.. link: true = whole playlist, false = just that video.</summary>
    [ObservableProperty] bool _wholePlaylist = true;

    // Download options
    [ObservableProperty] bool _audioMode;
    [ObservableProperty] int _maxHeight = settings.Current.DefaultVideoHeight;
    [ObservableProperty] string _videoFormat = settings.Current.DefaultVideoFormat;
    [ObservableProperty] string _audioFormat = settings.Current.DefaultAudioFormat;
    [ObservableProperty] int _audioBitrate = settings.Current.DefaultAudioBitrate;

    public QualityOption[] VideoQualities { get; } =
    [
        new("Best", 0), new("4K", 2160), new("2K", 1440), new("1080p", 1080),
        new("720p", 720), new("480p", 480), new("360p", 360),
    ];
    public string[] VideoFormats { get; } = ["mp4", "mkv", "webm"];
    public string[] AudioFormats { get; } = ["mp3", "m4a", "opus", "wav", "flac"];
    public int[] AudioBitrates { get; } = [320, 256, 192, 128];
    public ObservableCollection<DownloadItemViewModel> Downloads => queue.Items;

    // App update banner
    [ObservableProperty, NotifyPropertyChangedFor(nameof(HasUpdate))] UpdateInfo? _update;
    public bool HasUpdate => Update != null;

    /// <summary>Silent at startup: being offline or rate-limited must never bother the user.</summary>
    public async Task CheckForUpdateAsync()
    {
        try { Update = await updates.CheckAsync(); }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException or System.Text.Json.JsonException)
        { Helpers.AppLog.Write("update check failed: " + ex.Message); }
    }

    [RelayCommand]
    void OpenUpdate()
    {
        if (Update != null) System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(Update.Url) { UseShellExecute = true });
    }

    [RelayCommand] void DismissUpdate() => Update = null;

    public bool HasInfo => Info != null;
    public string DurationText => Format.Duration(Info?.Duration);
    public ObservableCollection<EntryViewModel> Entries { get; } = [];

    [RelayCommand]
    void Paste()
    {
        if (Clipboard.ContainsText()) Url = Clipboard.GetText().Trim();
    }

    [RelayCommand(CanExecute = nameof(CanFetch), IncludeCancelCommand = true)]
    async Task FetchAsync(CancellationToken ct)
    {
        IsBusy = true;
        Error = null;
        try
        {
            var info = await mediaInfo.FetchAsync(Url.Trim(), ct);
            Entries.Clear();
            foreach (var e in info.Entries) Entries.Add(new EntryViewModel(e));
            WholePlaylist = true;
            Info = info;
        }
        catch (OperationCanceledException) { }
        catch (MediaInfoException ex)
        {
            Info = null;
            Error = ex.Message;
        }
        finally { IsBusy = false; }
    }
    bool CanFetch() => !string.IsNullOrWhiteSpace(Url);

    [RelayCommand]
    void Download()
    {
        if (Info is not { } info) return;

        IEnumerable<MediaEntry> picks;
        if (!info.IsPlaylist) picks = info.Entries;
        else if (WholePlaylist) picks = Entries.Where(e => e.IsSelected).Select(e => e.Entry);
        else picks = [CurrentEntry(info)];

        foreach (var e in picks)
            queue.Enqueue(new DownloadRequest(e.Url, e.Title, e.Thumbnail,
                AudioMode ? DownloadMode.Audio : DownloadMode.Video, MaxHeight, VideoFormat, AudioFormat, AudioBitrate));

        Info = null;
        Entries.Clear();
        Url = "";
    }

    // "Current video only" for a watch?v=..&list=.. link: find that video among the playlist entries.
    static MediaEntry CurrentEntry(MediaInfo info)
    {
        var id = System.Text.RegularExpressions.Regex.Match(info.SourceUrl, @"[?&]v=([\w-]{11})").Groups[1].Value;
        return info.Entries.FirstOrDefault(e => e.Id == id)
            ?? new MediaEntry(id, info.SourceUrl, null, null, null, info.SourceUrl);
    }

    [RelayCommand]
    void OpenHistory()
    {
        var w = App.Services.GetRequiredService<NyxGrab.Views.HistoryWindow>();
        w.Owner = Application.Current.MainWindow;
        w.ShowDialog();
    }

    static readonly System.Text.RegularExpressions.Regex YouTubeUrl =
        new(@"^https?://(www\.|m\.|music\.)?(youtube\.com|youtu\.be)/\S+$", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
    string? _lastClip;

    /// <summary>On app activation: if the clipboard holds a new YouTube link, fill the box and fetch it.</summary>
    public void CheckClipboard()
    {
        if (!settings.Current.WatchClipboard || IsBusy || HasInfo || !string.IsNullOrWhiteSpace(Url)) return;
        string text;
        try { if (!Clipboard.ContainsText()) return; text = Clipboard.GetText().Trim(); }
        catch (System.Runtime.InteropServices.COMException) { return; } // clipboard locked by another app
        if (text == _lastClip || !YouTubeUrl.IsMatch(text)) return;
        _lastClip = text;
        Url = text;
        FetchCommand.Execute(null);
    }

    [RelayCommand]
    void OpenSettings()
    {
        var w = App.Services.GetRequiredService<NyxGrab.Views.SettingsWindow>();
        w.Owner = Application.Current.MainWindow;
        w.ShowDialog();
    }

    [RelayCommand] void ToggleTheme() => theme.Toggle();
    [RelayCommand] void ToggleLanguage() => localization.Toggle();
}
