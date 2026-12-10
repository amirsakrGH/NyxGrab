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
    }

    protected override void OnStateChanged(EventArgs e)
    {
        base.OnStateChanged(e);
        if (WindowState == WindowState.Minimized && _settings.Current.MinimizeToTray) Hide();
    }
}
