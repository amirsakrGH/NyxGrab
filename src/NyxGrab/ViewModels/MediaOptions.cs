namespace NyxGrab.ViewModels;

public record QualityOption(string Label, int Height);

/// <summary>The choices shown both in the main window and as defaults in Settings; one list so they never drift apart.</summary>
public static class MediaOptions
{
    public static readonly QualityOption[] VideoQualities =
    [
        new("Best", 0), new("4K", 2160), new("2K", 1440), new("1080p", 1080),
        new("720p", 720), new("480p", 480), new("360p", 360),
    ];
    public static readonly string[] VideoFormats = ["mp4", "mkv", "webm"];
    public static readonly string[] AudioFormats = ["mp3", "m4a", "opus", "wav", "flac"];
    public static readonly int[] AudioBitrates = [320, 256, 192, 128];
}
