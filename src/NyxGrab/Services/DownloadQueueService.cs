using System.Collections.ObjectModel;
using System.IO;
using System.Windows;
using NyxGrab.Models;
using NyxGrab.ViewModels;

namespace NyxGrab.Services;

/// <summary>UI-thread only: all calls and engine continuations run on the dispatcher, so no locking is needed.</summary>
public class DownloadQueueService(SettingsService settings, DownloadEngineService engine, HistoryService history,
    TrayService tray, PostActionService postAction)
{
    string? _lastFile;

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

    /// <summary>Called by an item when it finishes successfully: history, notification, and the end-of-batch action.</summary>
    public void OnCompleted(DownloadItemViewModel item)
    {
        var path = item.OutputPath;
        if (path != null && File.Exists(path))
        {
            history.Add(item.Title, item.Request.Url, item.Request.Mode.ToString(), path, new FileInfo(path).Length);
            _lastFile = path;
        }
        if (settings.Current.NotifyOnComplete)
            tray.Notify(Str("Str.NotifyDone"), item.Title);

        if (Items.All(i => i.State is not (DownloadState.Queued or DownloadState.Running or DownloadState.Processing)))
        {
            postAction.Run(_lastFile);
        }
    }

    /// <summary>Stops every running download (keeps .part files) so no yt-dlp process outlives the app.</summary>
    public void StopAll()
    {
        foreach (var i in Items.Where(i => i.IsActive).ToList()) i.PauseCommand.Execute(null);
    }

    static string Str(string key) => Application.Current.TryFindResource(key) as string ?? key;
}
