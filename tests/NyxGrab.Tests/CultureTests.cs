using System.Globalization;
using System.IO;
using NyxGrab.Services;

namespace NyxGrab.Tests;

/// <summary>The app runs under the user's Windows culture; ar-SA uses the Hijri (Um al-Qura) calendar.</summary>
public class CultureTests
{
    [Theory]
    [InlineData("ar-SA")]
    [InlineData("ar-EG")]
    [InlineData("tr-TR")]
    public void History_round_trips_under_any_culture(string culture)
    {
        var db = Path.Combine(Path.GetTempPath(), $"nyx-{Guid.NewGuid()}.db");
        var saved = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);
            var h = new HistoryService(db);
            h.Add("t", "u", "Video", "p", 1);
            var when = Assert.Single(h.List()).FinishedAt;
            Assert.InRange(when, DateTime.Now.AddMinutes(-5), DateTime.Now.AddMinutes(5));
        }
        finally
        {
            CultureInfo.CurrentCulture = saved;
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            File.Delete(db);
        }
    }

    [Theory]
    [InlineData("ar-SA")]
    [InlineData("ar-EG")]
    public void History_date_shows_gregorian_digits(string culture)
    {
        var saved = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);
            var e = new NyxGrab.Models.HistoryEntry(1, "t", "u", "Video", "p", 1, new DateTime(2026, 12, 10, 21, 5, 0));
            Assert.Equal("2026-12-10 21:05", e.DateText);
        }
        finally { CultureInfo.CurrentCulture = saved; }
    }

    [Theory]
    [InlineData("ar-SA")]
    [InlineData("ar-EG")]
    [InlineData("de-DE")]
    public void Sizes_use_a_dot_decimal(string culture)
    {
        var saved = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);
            Assert.Equal("1.5 KB", NyxGrab.Helpers.Format.Size(1536));
        }
        finally { CultureInfo.CurrentCulture = saved; }
    }
}
