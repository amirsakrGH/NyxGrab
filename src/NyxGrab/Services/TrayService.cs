using System.Drawing;
using System.Windows;
using System.Windows.Controls;
using H.NotifyIcon;
using H.NotifyIcon.Core;

namespace NyxGrab.Services;

/// <summary>System tray icon: notifications, restore-from-tray and exit.</summary>
public class TrayService : IDisposable
{
    readonly TaskbarIcon _icon;

    public TrayService()
    {
        using var stream = Application.GetResourceStream(new Uri("pack://application:,,,/NyxGrab;component/Resources/app.ico")).Stream;

        var open = new MenuItem { Header = Str("Str.TrayOpen") };
        open.Click += (_, _) => ShowMainWindow();
        var exit = new MenuItem { Header = Str("Str.TrayExit") };
        exit.Click += (_, _) => Application.Current.Shutdown();

        _icon = new TaskbarIcon
        {
            Icon = new Icon(stream),
            ToolTipText = "NyxGrab",
            ContextMenu = new ContextMenu { Items = { open, exit } },
            NoLeftClickDelay = true,
        };
        _icon.TrayLeftMouseUp += (_, _) => ShowMainWindow();
        _icon.ForceCreate(false);
    }

    public void Notify(string title, string message) =>
        _icon.ShowNotification(title, message, NotificationIcon.Info);

    public static void ShowMainWindow()
    {
        var w = Application.Current.MainWindow;
        if (w == null) return;
        w.Show();
        if (w.WindowState == WindowState.Minimized) w.WindowState = WindowState.Normal;
        w.Activate();
    }

    public void Dispose() => _icon.Dispose();

    static string Str(string key) => Application.Current.TryFindResource(key) as string ?? key;
}
