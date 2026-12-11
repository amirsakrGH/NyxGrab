using System.Windows;
using NyxGrab.ViewModels;

namespace NyxGrab.Views;

public partial class HistoryWindow : Window
{
    public HistoryWindow(HistoryViewModel vm)
    {
        InitializeComponent();
        Helpers.Ui.HideMinMax(this);
        DataContext = vm;
    }
}
