namespace NyxGrab.Models;

public record MediaEntry(string Id, string Title, string? Channel, double? Duration, string? Thumbnail, string Url);

public class MediaInfo
{
    public required string SourceUrl { get; init; }
    public required string Title { get; init; }
    public string? Channel { get; init; }
    public double? Duration { get; init; }
    public string? Thumbnail { get; init; }
    public bool IsPlaylist { get; init; }
    /// <summary>Playlist items, or the single video as the only item.</summary>
    public IReadOnlyList<MediaEntry> Entries { get; init; } = [];
    /// <summary>True when a watch?v= link also carries &amp;list= (user may want just that video).</summary>
    public bool HasCurrentVideo { get; init; }
    /// <summary>YouTube "Mix" (list=RD...): generated per viewer, so yt-dlp sees different videos than the browser.</summary>
    public bool IsMix { get; init; }
}
