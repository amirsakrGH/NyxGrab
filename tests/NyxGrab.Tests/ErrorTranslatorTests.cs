using NyxGrab.Helpers;

namespace NyxGrab.Tests;

public class ErrorTranslatorTests
{
    [Theory]
    // stderr lines as yt-dlp prints them for --cookies-from-browser chrome/edge on Windows
    [InlineData("ERROR: Could not copy Chrome cookie database. See  https://github.com/yt-dlp/yt-dlp/issues/7271  for more info", "أغلقه تماماً")]
    [InlineData("ERROR: Failed to decrypt with DPAPI. See  https://github.com/yt-dlp/yt-dlp/issues/10927  for more info", "المتصفح يشفّرها")]
    [InlineData("ERROR: [youtube] x: Private video. Sign in if you've been granted access", "هذا الفيديو خاص.")]
    public void Known_errors_get_a_clear_message(string stderr, string expectedPart) =>
        Assert.Contains(expectedPart, ErrorTranslator.Translate(stderr));

    [Fact]
    public void Unknown_error_shows_the_last_line() =>
        Assert.Equal("خطأ: ERROR: something new", ErrorTranslator.Translate("WARNING: x\nERROR: something new\n"));
}
