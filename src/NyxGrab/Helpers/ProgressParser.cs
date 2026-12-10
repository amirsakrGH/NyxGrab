using System.Globalization;

namespace NyxGrab.Helpers;

public record ProgressInfo(string Status, long Downloaded, long? Total, double? Speed, double? Eta)
{
    public double? Percent => Total is > 0 ? Math.Min(100.0, Downloaded * 100.0 / Total.Value) : null;
}

public static class ProgressParser
{
    /// <summary>Parses "NYXP|status|downloaded|total|estimate|speed|eta"; null if the line is something else.</summary>
    public static ProgressInfo? Parse(string line)
    {
        if (!line.StartsWith(ArgsBuilder.ProgressPrefix, StringComparison.Ordinal)) return null;
        var p = line[ArgsBuilder.ProgressPrefix.Length..].Split('|');
        if (p.Length < 6) return null;

        long? Num(string s) => double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var d) ? (long)d : null;
        double? Dbl(string s) => double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var d) ? d : null;

        return new ProgressInfo(p[0], Num(p[1]) ?? 0, Num(p[2]) ?? Num(p[3]), Dbl(p[4]), Dbl(p[5]));
    }
}
