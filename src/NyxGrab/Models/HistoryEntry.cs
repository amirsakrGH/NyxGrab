namespace NyxGrab.Models;

public record HistoryEntry(long Id, string Title, string Url, string Mode, string Path, long SizeBytes, DateTime FinishedAt)
{
    public string SizeText => Helpers.Format.Size(SizeBytes);
    public string DateText => FinishedAt.ToString("yyyy-MM-dd HH:mm", System.Globalization.CultureInfo.InvariantCulture); // ar-SA would print the Hijri year
}
