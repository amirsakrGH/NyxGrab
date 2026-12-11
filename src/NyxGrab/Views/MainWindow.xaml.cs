using System.Windows;
using NyxGrab.Services;
using NyxGrab.ViewModels;

namespace NyxGrab.Views;

public partial class MainWindow : Window
{
    readonly MainViewModel _vm;
    readonly SettingsService _settings;

    public MainWindow(MainViewModel vm, SettingsService settings)
    {
        InitializeComponent();
        DataContext = _vm = vm;
        _settings = settings;
        Activated += (_, _) => _vm.CheckClipboard();
        RestorePlacement();
        if (Application.Current is App) Closing += (_, _) => SavePlacement(); // not from tests: they share the real settings file
    }

    void RestorePlacement()
    {
        var s = _settings.Current;
        if (s is not { WindowLeft: { } l, WindowTop: { } t, WindowWidth: { } w, WindowHeight: { } h }) return;
        // a monitor that was unplugged since must not leave the window off screen
        var screen = new Rect(SystemParameters.VirtualScreenLeft, SystemParameters.VirtualScreenTop,
            SystemParameters.VirtualScreenWidth, SystemParameters.VirtualScreenHeight);
        if (!screen.Contains(new Point(l + 40, t + 20))) return;
        WindowStartupLocation = WindowStartupLocation.Manual;
        (Left, Top, Width, Height) = (l, t, Math.Max(w, MinWidth), Math.Max(h, MinHeight));
        if (s.WindowMaximized) WindowState = WindowState.Maximized;
    }

    void SavePlacement()
    {
        var b = RestoreBounds; // the normal size even while maximized or minimized
        if (b.IsEmpty) return;
        var s = _settings.Current;
        (s.WindowLeft, s.WindowTop, s.WindowWidth, s.WindowHeight) = (b.Left, b.Top, b.Width, b.Height);
        s.WindowMaximized = WindowState == WindowState.Maximized;
        try { _settings.Save(); }
        catch (Exception ex) when (ex is System.IO.IOException or UnauthorizedAccessException) { Helpers.AppLog.Write("saving settings failed: " + ex.Message); }
    }

    protected override void OnStateChanged(EventArgs e)
    {
        base.OnStateChanged(e);
        if (WindowState == WindowState.Minimized && _settings.Current.MinimizeToTray) Hide();
    }
}
