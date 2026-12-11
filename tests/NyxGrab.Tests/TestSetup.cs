using System.IO;
using System.Runtime.CompilerServices;
using NyxGrab.Helpers;

namespace NyxGrab.Tests;

static class TestSetup
{
    // runs when the test assembly loads, before any test: code under test logs here, not into the user's nyxgrab.log
    [ModuleInitializer]
    internal static void Init() => AppLog.FilePath = Path.Combine(Path.GetTempPath(), "nyxgrab-tests.log");
}
