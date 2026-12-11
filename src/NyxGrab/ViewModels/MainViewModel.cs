using System.Collections.ObjectModel;
using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NyxGrab.Helpers;
using NyxGrab.Models;
using NyxGrab.Services;

namespace NyxGrab.ViewModels;

public partial class MainViewModel(ThemeService theme, LocalizationService localization, MediaInfoService mediaInfo,
    DownloadQueueService queue, SettingsService settings, UpdateCheckService updates) : ObservableObject
{
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(FetchCommand))]
    string _url = "";

    [ObservableProperty, NotifyPropertyChangedFor(nameof(HasInfo), nameof(DurationText), nameof(ShowMixNote))]
    [NotifyCanExecuteChangedFor(nameof(DownloadCommand))]
    MediaInfo? _info;

    [ObservableProperty] string? _error;
    [ObservableProperty] bool _isBusy;
    /// <summary>For a watch?v=..&amp;list=.. link: true = whole playlist, false = just that video.</summary>
    [ObservableProperty, NotifyCanExecuteChangedFor(nameof(DownloadCommand))] bool _wholePlaylist = true;

    // Download options
    [ObservableProperty] bool _audioMode;
    [ObservableProperty] int _maxHeight = settings.Current.DefaultVideoHeight;
    [ObservableProperty] string _videoFormat = settings.Current.DefaultVideoFormat;
    [ObservableProperty] string _audioFormat = settings.Current.DefaultAudioFormat;
    [ObservableProperty] int _audioBitrate = settings.Current.DefaultAudioBitrate;

    public QualityOption[] VideoQualities => MediaOptions.VideoQualities;
    public string[] VideoFormats => MediaOptions.VideoFormats;
    public string[] AudioFormats => MediaOptions.AudioFormats;
    public int[] AudioBitrates => MediaOptions.AudioBitrates;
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

    [ObservableProperty] string _updateStatus = "";
    CancellationTokenSource? _updateCts;

    [RelayCommand]
    async Task OpenUpdateAsync()
    {
        if (Update is not { } u) return;
        using var cts = _updateCts = new CancellationTokenSource();
        try { await ApplyUpdateAsync(u, s => UpdateStatus = s, cts.Token); }
        finally { _updateCts = null; } // never leave a disposed source for DismissUpdate to cancel
    }

    /// <summary>
    /// Installed copy: downloads and checks the installer, then closes; setup installs silently and starts NyxGrab again.
    /// Unfinished downloads resume after the restart (the queue is saved on exit). Portable copy: opens the release page.
    /// </summary>
    public static async Task ApplyUpdateAsync(UpdateInfo u, Action<string> status, CancellationToken ct = default)
    {
        if (!u.CanInstall)
        {
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(u.Url) { UseShellExecute = true });
            return;
        }
        var text = Ui.Str("Str.UpdateDownloading");
        status(text);
        try
        {
            var setup = await UpdateCheckService.DownloadSetupAsync(u, new Progress<int>(p => status($"{text} {p}%")), ct);
            if (ct.IsCancellationRequested) return; // closed in the last moment of the download
            App.InstallerOnExit = setup;
            status(Ui.Str("Str.UpdateInstalling"));
            Application.Current.Shutdown();
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { status(""); } // the partial file goes at next start
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException
                                       or System.IO.IOException or UnauthorizedAccessException)
        {
            AppLog.Write("update download failed: " + ex.Message);
            status(Ui.Str("Str.UpdateFailed"));
        }
    }

    [RelayCommand]
    void DismissUpdate()
    {
        _updateCts?.Cancel(); // closing the banner also stops a running update download
        Update = null;
    }

    public bool HasInfo => Info != null;
    public string DurationText => Format.Duration(Info?.Duration);
    public ObservableCollection<EntryViewModel> Entries { get; } = [];

    public bool ShowMixNote => Info?.IsMix == true && settings.Current.ShowMixNote;

    /// <summary>Header checkbox of the playlist: true = all, false = none, null = some.</summary>
    public bool? AllSelected
    {
        get => Entries.All(e => e.IsSelected) ? true : Entries.Any(e => e.IsSelected) ? null : false;
        set
        {
            // a click on the "some" state arrives as false; selecting all is what users expect there
            var select = value == true || AllSelected == null;
            foreach (var e in Entries) e.IsSelected = select;
        }
    }

    public string SelectionText => $"{Entries.Count(e => e.IsSelected)} / {Entries.Count}";

    public void SetEntries(IEnumerable<MediaEntry> entries)
    {
        Entries.Clear();
        foreach (var e in entries)
        {
            var vm = new EntryViewModel(e);
            vm.PropertyChanged += (_, _) => OnSelectionChanged();
            Entries.Add(vm);
        }
        OnSelectionChanged();
    }

    void OnSelectionChanged()
    {
        OnPropertyChanged(nameof(AllSelected));
        OnPropertyChanged(nameof(SelectionText));
        DownloadCommand.NotifyCanExecuteChanged();
    }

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
            SetEntries(info.Entries);
            WholePlaylist = true;
            Info = info;
            // a YouTube Music link means the user wants the song, not the video
            if (Uri.TryCreate(Url.Trim(), UriKind.Absolute, out var u) && u.Host.Equals("music.youtube.com", StringComparison.OrdinalIgnoreCase))
                AudioMode = true;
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

    // nothing to queue when every playlist item is unticked
    bool CanDownload() => Info is { } i && !(i.IsPlaylist && WholePlaylist && !Entries.Any(e => e.IsSelected));

    [RelayCommand(CanExecute = nameof(CanDownload))]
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
        SetEntries([]);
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
        // modeless, so downloads stay visible and controllable; a second click brings the open one forward
        if (_history is { IsLoaded: true }) { _history.Activate(); return; }
        _history = App.Services.GetRequiredService<NyxGrab.Views.HistoryWindow>();
        _history.Owner = Application.Current.MainWindow;
        _history.Show();
    }
    Window? _history;

    static readonly System.Text.RegularExpressions.Regex YouTubeUrl =
        new(@"^https?://(www\.|m\.|music\.)?(youtube\.com|youtu\.be)/\S+$", System.Text.RegularExpressions.RegexOptions.IgnoreCase);

    /// <summary>On app activation: if the clipboard holds a new YouTube link, fill the box and fetch it.</summary>
    public void CheckClipboard()
    {
        if (!settings.Current.WatchClipboard || IsBusy || HasInfo || !string.IsNullOrWhiteSpace(Url)) return;
        string text;
        try { if (!Clipboard.ContainsText()) return; text = Clipboard.GetText().Trim(); }
        catch (System.Runtime.InteropServices.COMException) { return; } // clipboard locked by another app
        if (text == settings.Current.LastClipboardUrl || !YouTubeUrl.IsMatch(text)) return;
        settings.Current.LastClipboardUrl = text;
        try { settings.Save(); }
        catch (Exception ex) when (ex is System.IO.IOException or UnauthorizedAccessException) { AppLog.Write("saving settings failed: " + ex.Message); }
        Url = text;
        FetchCommand.Execute(null);
    }

    [RelayCommand]
    void OpenSettings()
    {
        var w = App.Services.GetRequiredService<NyxGrab.Views.SettingsWindow>();
        w.Owner = Application.Current.MainWindow;
        w.ShowDialog();
        OnPropertyChanged(nameof(ShowMixNote)); // the setting may have changed
        RefreshTexts();                         // and so may the language
    }

    [RelayCommand] void PauseAll() => queue.PauseAll();
    [RelayCommand] void ResumeAll() => queue.ResumeAll();
    [RelayCommand] void ClearDone() => queue.ClearDone();
    [RelayCommand] void RemoveNotStarted() => queue.RemoveNotStarted();

    [RelayCommand] void ToggleTheme() => theme.Toggle();
    [RelayCommand]
    void ToggleLanguage()
    {
        localization.Toggle();
        RefreshTexts();
    }

    // status texts are computed in code, so they don't follow the swapped string resources on their own
    void RefreshTexts()
    {
        foreach (var d in Downloads) d.RefreshText();
    }
}
