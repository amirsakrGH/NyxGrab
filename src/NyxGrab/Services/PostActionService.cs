using System.Diagnostics;
using System.IO;
using System.Windows;
using NyxGrab.Models;

namespace NyxGrab.Services;

public class PostActionService(SettingsService settings)
{
    /// <summary>Runs the "after all downloads finish" action. <paramref name="lastFile"/> is the final file written.</summary>
    public void Run(string? lastFile)
    {
        switch (settings.Current.AfterAll)
        {
            case AfterAction.OpenFolder when lastFile != null && File.Exists(lastFile):
                Process.Start("explorer.exe", $"/select,\"{lastFile}\"");
                break;
            case AfterAction.Shutdown:
                // 60 s grace period; the dialog lets the user abort (shutdown /a)
                Process.Start(new ProcessStartInfo("shutdown.exe", "/s /t 60") { CreateNoWindow = true, UseShellExecute = false });
                if (MessageBox.Show(Str("Str.ShutdownPrompt"), "NyxGrab", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes)
                    Process.Start(new ProcessStartInfo("shutdown.exe", "/a") { CreateNoWindow = true, UseShellExecute = false });
                break;
        }
    }

    static string Str(string key) => Application.Current.TryFindResource(key) as string ?? key;
}
