namespace NyxGrab.Models;

public enum DownloadMode { Video, Audio }

public enum DownloadState { Queued, Running, Paused, Processing, Done, Failed, Canceled }

/// <summary>Everything the engine needs for one file. Heights: 0 = best available.</summary>
public record DownloadRequest(
    string Url,
    string Title,
    string? Thumbnail,
    DownloadMode Mode,
    int MaxHeight,            // video only
    string VideoFormat,       // mp4 | mkv | webm
    string AudioFormat,       // mp3 | m4a | opus | wav | flac
    int AudioBitrate);        // kbps, ignored for wav/flac
