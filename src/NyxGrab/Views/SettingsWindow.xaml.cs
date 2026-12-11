using System.Windows;
using NyxGrab.ViewModels;

namespace NyxGrab.Views;

public partial class SettingsWindow : Window
{
    readonly SettingsViewModel _vm;

    public SettingsWindow(SettingsViewModel vm)
    {
        InitializeComponent();
        Helpers.Ui.HideMinMax(this);
        DataContext = _vm = vm;
        Loaded += async (_, _) => await vm.RefreshVersionsAsync();
        Closed += (_, _) => vm.Commit();
    }
}
