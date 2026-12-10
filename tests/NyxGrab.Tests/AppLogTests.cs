using System.IO;
using NyxGrab.Helpers;

namespace NyxGrab.Tests;

public class AppLogTests
{
    [Fact]
    public void Rolls_over_to_one_old_file_past_the_limit()
    {
        var dir = Path.Combine(Path.GetTempPath(), $"nyx-log-{Guid.NewGuid():N}");
        var log = Path.Combine(dir, "test.log");
        try
        {
            AppLog.Append(log, new string('a', 200), maxBytes: 100); // creates the file (over the limit now)
            AppLog.Append(log, "second", maxBytes: 100);              // rolls: first line moves to .old
            Assert.Contains("second", File.ReadAllText(log));
            Assert.DoesNotContain("aaaa", File.ReadAllText(log));
            Assert.Contains("aaaa", File.ReadAllText(log + ".old"));

            AppLog.Append(log, new string('b', 200), maxBytes: 100);  // still under the limit before writing: appends
            AppLog.Append(log, "third", maxBytes: 100);               // rolls again: the older .old is replaced
            Assert.DoesNotContain("aaaa", File.ReadAllText(log + ".old"));
            Assert.Contains("bbbb", File.ReadAllText(log + ".old"));
            Assert.Equal(2, Directory.GetFiles(dir).Length);           // never more than the log and one .old
        }
        finally { Directory.Delete(dir, true); }
    }
}
