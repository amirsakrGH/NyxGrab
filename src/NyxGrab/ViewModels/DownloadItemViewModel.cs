using System.Diagnostics;
using System.IO;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NyxGrab.Helpers;
using NyxGrab.Models;
using NyxGrab.Services;

namespace NyxGrab.ViewModels;

public partial class DownloadItemViewModel(DownloadRequest request, DownloadQueueService queue, DownloadEngineService engine)
    : ObservableObject
{
    public DownloadRequest Request { get; } = request;
    public string Title => Request.Title;
    public string? Thumbnail => Request.Thumbnail;

    [ObservableProperty, NotifyPropertyChangedFor(nameof(IsActive), nameof(CanPause), nameof(CanResume),
        nameof(CanCancel), nameof(CanRetry), nameof(IsDone), nameof(IsFinished), nameof(StatusText), nameof(ShowProgress))]
    DownloadState _state = DownloadState.Queued;

    [ObservableProperty] double _percent;
    [ObservableProperty] string _speedText = "";
    [ObservableProperty] string _sizeText = "";
    [ObservableProperty] string _etaText = "";
    [ObservableProperty, NotifyPropertyChangedFor(nameof(StatusText))] string? _error;
    [ObservableProperty] string? _outputPath;

    /// <summary>yt-dlp ran for this item at least once, so it may have a partial file. Kept across restarts.</summary>
    public bool HasStarted { get; set; }

    CancellationTokenSource? _cts;
    bool _pausing;
    long _finishedBytes;   // bytes of streams already completed (video, then audio)
    long _currentTotal, _currentDownloaded;

    public bool IsActive => State is DownloadState.Running or DownloadState.Processing;
    public bool CanPause => State is DownloadState.Running or DownloadState.Queued;
    public bool CanResume => State == DownloadState.Paused;
    public bool CanCancel => State is not (DownloadState.Done or DownloadState.Canceled or DownloadState.Failed);
    public bool CanRetry => State is DownloadState.Failed or DownloadState.Canceled;
    public bool IsDone => State == DownloadState.Done;
    public bool IsFinished => !CanCancel;
    public bool ShowProgress => State is DownloadState.Running or DownloadState.Processing or DownloadState.Paused or DownloadState.Queued;

    public string StatusText => State == DownloadState.Failed && Error != null
        ? Error
        : Application.Current.TryFindResource($"Str.State.{State}") as string ?? State.ToString();

    /// <summary>Re-reads the status text after the language changed.</summary>
    public void RefreshText() => OnPropertyChanged(nameof(StatusText));

    /// <summary>Called by the queue; marks Running synchronously so slot counting stays correct.</summary>
    internal void Start()
    {
        _cts = new CancellationTokenSource();
        _pausing = false;
        _finishedBytes = _currentTotal = _currentDownloaded = 0;
        Error = null;
        HasStarted = true;
        State = DownloadState.Running;
        _ = RunAsync(_cts.Token);
    }

    async Task RunAsync(CancellationToken ct)
    {
        try
        {
            OutputPath = await engine.RunAsync(Request, OnProgress, () => { Percent = 100; SpeedText = EtaText = ""; State = DownloadState.Processing; }, ct);
            Percent = 100;
            // progress only knew the streams' sizes; show the merged file's real size, as History does
            if (OutputPath != null && File.Exists(OutputPath)) SizeText = Format.Size(new FileInfo(OutputPath).Length);
            State = DownloadState.Done;
        }
        catch (OperationCanceledException) { State = _pausing ? DownloadState.Paused : DownloadState.Canceled; }
        catch (DownloadException ex) { Error = ex.Message; State = DownloadState.Failed; }
        catch (Exception ex) // e.g. yt-dlp.exe quarantined, save folder on a removed drive: never leave the item stuck in Running
        {
            AppLog.Write($"download failed for {Request.Url}: {ex}");
            Error = ex.Message;
            State = DownloadState.Failed;
        }

        SpeedText = EtaText = "";
        // RunAsync is fire-and-forget, so anything thrown here would vanish: log it and still free the slot
        try { queue.OnEnded(this); }
        catch (Exception ex) { AppLog.Write("after-download step failed: " + ex); }
        finally { queue.Pump(); }
    }

    void OnProgress(ProgressInfo p)
    {
        if (p.Status == "finished") { _finishedBytes += p.Downloaded; _currentTotal = _currentDownloaded = 0; return; }
        _currentDownloaded = p.Downloaded;
        _currentTotal = p.Total ?? 0;
        var total = _finishedBytes + _currentTotal;
        if (total > 0) Percent = Math.Max(Percent, (_finishedBytes + _currentDownloaded) * 100.0 / total); // never move backwards
        SpeedText = p.Speed is { } sp ? Format.Size(sp) + "/s" : "";
        SizeText = total > 0 ? Format.Size(total) : "";
        EtaText = Format.Eta(p.Eta);
    }

    [RelayCommand]
    void Pause()
    {
        if (IsActive) { _pausing = true; _cts?.Cancel(); }
        else if (State == DownloadState.Queued) State = DownloadState.Paused;
    }

    [RelayCommand]
    void Resume() { State = DownloadState.Queued; queue.Pump(); }

    [RelayCommand]
    void Cancel()
    {
        if (IsActive) { _pausing = false; _cts?.Cancel(); }
        else { State = DownloadState.Canceled; queue.Pump(); }
    }

    [RelayCommand]
    void Retry() { Percent = 0; State = DownloadState.Queued; queue.Pump(); }

    [RelayCommand] void Remove() => queue.Remove(this);

    [RelayCommand]
    void OpenFile()
    {
        if (OutputPath != null && File.Exists(OutputPath))
            Process.Start(new ProcessStartInfo(OutputPath) { UseShellExecute = true });
    }

    [RelayCommand]
    void OpenFolder()
    {
        if (OutputPath != null && File.Exists(OutputPath))
            Ui.ShowInFolder(OutputPath);
    }
}
