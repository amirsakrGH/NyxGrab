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
        Items.Add(new DownloadItemViewModel(request, this, engine)); // a playlist keeps YouTube's order
        Pump();
    }

    /// <summary>Stops everything unfinished; queued items first, so a paused download frees no slot for them.</summary>
    public void PauseAll()
    {
        foreach (var i in Items.Where(i => i.State == DownloadState.Queued).ToList()) i.PauseCommand.Execute(null);
        foreach (var i in Items.Where(i => i.IsActive).ToList()) i.PauseCommand.Execute(null);
    }

    /// <summary>Queues paused and failed items again, top to bottom.</summary>
    public void ResumeAll()
    {
        foreach (var i in Items.ToList())
        {
            if (i.State == DownloadState.Paused) i.State = DownloadState.Queued;
            else if (i.State == DownloadState.Failed) { i.Percent = 0; i.State = DownloadState.Queued; }
        }
        Pump();
    }

    /// <summary>Removes finished downloads from the list (they stay in History), so what is left is easy to see.</summary>
    public void ClearDone()
    {
        foreach (var i in Items.Where(i => i.State == DownloadState.Done).ToList()) Items.Remove(i);
    }

    /// <summary>Removes waiting items that never began downloading; started and paused ones keep their partial file.</summary>
    public void RemoveNotStarted()
    {
        foreach (var i in Items.Where(i => !i.HasStarted && i.State is DownloadState.Queued or DownloadState.Paused).ToList())
            Items.Remove(i);
    }

    public void Remove(DownloadItemViewModel item)
    {
        if (!item.IsActive) Items.Remove(item);
    }

    /// <summary>Starts queued items from the top of the list until the concurrency limit is reached.</summary>
    public void Pump()
    {
        foreach (var item in NextToStart(Items, Math.Clamp(settings.Current.ConcurrentDownloads, 1, 5))) item.Start();
    }

    /// <summary>The queued items that fit in the free slots, from the top of the list.</summary>
    public static List<DownloadItemViewModel> NextToStart(IEnumerable<DownloadItemViewModel> items, int limit)
    {
        var list = items.ToList();
        return list.Where(i => i.State == DownloadState.Queued).Take(Math.Max(0, limit - list.Count(i => i.IsActive))).ToList();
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
    /// up to date on every add, remove and state change. All of them come back paused: the user resumes them
    /// (yt-dlp then continues from the .part files).
    /// </summary>
    public void Restore()
    {
        foreach (var (request, started) in Load())
            Items.Add(new DownloadItemViewModel(request, this, engine) { State = DownloadState.Paused, HasStarted = started });
        foreach (var i in Items) i.PropertyChanged += OnItemChanged;
        Items.CollectionChanged += (_, e) =>
        {
            foreach (DownloadItemViewModel i in e.NewItems ?? Array.Empty<object>()) i.PropertyChanged += OnItemChanged;
            Save();
        };
        _tracking = true;
    }

    /// <summary>
    /// On exit: saves the queue as it is, then stops every yt-dlp process.
    /// Saving stops first, so the stop itself does not change what gets saved.
    /// </summary>
    public void Shutdown()
    {
        Save();
        _tracking = false;
        foreach (var i in Items.Where(i => i.IsActive).ToList()) i.PauseCommand.Execute(null);
    }

    /// <summary>What to keep across a restart: unfinished items in display order, and whether each one began.</summary>
    public static List<(DownloadRequest Request, bool Started)> Snapshot(IEnumerable<DownloadItemViewModel> items) =>
        items.Where(i => i.State is DownloadState.Queued or DownloadState.Running or DownloadState.Processing or DownloadState.Paused)
             .Select(i => (i.Request, i.HasStarted)).ToList();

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
