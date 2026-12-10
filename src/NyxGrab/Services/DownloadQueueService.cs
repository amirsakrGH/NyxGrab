using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Windows;
using NyxGrab.Helpers;
using NyxGrab.Models;
using NyxGrab.ViewModels;

namespace NyxGrab.Services;

/// <summary>UI-thread only: all calls and engine continuations run on the dispatcher, so no locking is needed.</summary>
public class DownloadQueueService(SettingsService settings, DownloadEngineService engine, HistoryService history,
    TrayService tray, PostActionService postAction)
{
    string? _lastFile;
    bool _tracking;  // saving starts after Restore and stops at Shutdown

    public ObservableCollection<DownloadItemViewModel> Items { get; } = [];

    public void Enqueue(DownloadRequest request)
    {
        Items.Insert(0, new DownloadItemViewModel(request, this, engine));
        Pump();
    }

    public void Remove(DownloadItemViewModel item)
    {
        if (!item.IsActive) Items.Remove(item);
    }

    /// <summary>Starts queued items (oldest first) until the concurrency limit is reached.</summary>
    public void Pump()
    {
        var limit = Math.Clamp(settings.Current.ConcurrentDownloads, 1, 5);
        var running = Items.Count(i => i.IsActive);
        foreach (var item in Items.Reverse().Where(i => i.State == DownloadState.Queued).ToList())
        {
            if (running >= limit) break;
            item.Start();
            running++;
        }
    }

    /// <summary>
    /// Called by an item whenever its run ends: history and notification on success, then the end-of-batch action.
    /// The batch action also fires when the last item failed (e.g. a private video at the end of an overnight batch),
    /// but not when the user paused or canceled it: they are at the computer.
    /// </summary>
    public void OnEnded(DownloadItemViewModel item)
    {
        if (item.State == DownloadState.Done)
        {
            var path = item.OutputPath;
            if (path != null && File.Exists(path))
            {
                history.Add(item.Title, item.Request.Url, item.Request.Mode.ToString(), path, new FileInfo(path).Length);
                _lastFile = path;
            }
            if (settings.Current.NotifyOnComplete)
                tray.Notify(Ui.Str("Str.NotifyDone"), item.Title);
        }

        if (IsBatchOver(item, Items))
        {
            postAction.Run(_lastFile);
            _lastFile = null; // the next batch must not open this batch's folder
        }
    }

    /// <summary>True when <paramref name="ended"/> ended on its own (done or failed) and nothing is left to run.</summary>
    public static bool IsBatchOver(DownloadItemViewModel ended, IEnumerable<DownloadItemViewModel> items) =>
        ended.State is DownloadState.Done or DownloadState.Failed
        && items.All(i => i.State is not (DownloadState.Queued or DownloadState.Running or DownloadState.Processing));

    /// <summary>
    /// At startup: brings back the downloads that were unfinished when the app closed, then keeps the saved copy
    /// up to date on every add, remove and state change. Items that were running or queued continue on their own
    /// (yt-dlp resumes from the .part files); paused ones stay paused.
    /// </summary>
    public void Restore()
    {
        foreach (var (request, paused) in Load())
            Items.Add(new DownloadItemViewModel(request, this, engine) { State = paused ? DownloadState.Paused : DownloadState.Queued });
        foreach (var i in Items) i.PropertyChanged += OnItemChanged;
        Items.CollectionChanged += (_, e) =>
        {
            foreach (DownloadItemViewModel i in e.NewItems ?? Array.Empty<object>()) i.PropertyChanged += OnItemChanged;
            Save();
        };
        _tracking = true;
        Pump();
    }

    /// <summary>
    /// On exit: saves the queue as it is (running items will resume next time), then stops every yt-dlp process.
    /// Saving stops first, so the "paused" state the stop causes is not what gets restored.
    /// </summary>
    public void Shutdown()
    {
        Save();
        _tracking = false;
        foreach (var i in Items.Where(i => i.IsActive).ToList()) i.PauseCommand.Execute(null);
    }

    /// <summary>What to keep across a restart: unfinished items in display order. Running counts as not paused.</summary>
    public static List<(DownloadRequest Request, bool Paused)> Snapshot(IEnumerable<DownloadItemViewModel> items) =>
        items.Where(i => i.State is DownloadState.Queued or DownloadState.Running or DownloadState.Processing or DownloadState.Paused)
             .Select(i => (i.Request, i.State == DownloadState.Paused)).ToList();

    void OnItemChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(DownloadItemViewModel.State)) Save();
    }

    // A broken or locked database must never stop downloads: the queue just isn't remembered this time.
    void Save()
    {
        if (!_tracking) return;
        try { history.SaveQueue(Snapshot(Items)); }
        catch (Exception ex) when (ex is Microsoft.Data.Sqlite.SqliteException or IOException or UnauthorizedAccessException)
        { AppLog.Write("saving the queue failed: " + ex.Message); }
    }

    List<(DownloadRequest, bool)> Load()
    {
        try { return history.LoadQueue(); }
        catch (Exception ex) when (ex is Microsoft.Data.Sqlite.SqliteException or IOException or UnauthorizedAccessException)
        { AppLog.Write("loading the queue failed: " + ex.Message); return []; }
    }
}
