using System.Windows;
using NyxGrab.ViewModels;

namespace NyxGrab.Views;

public partial class HistoryWindow : Window
{
    public HistoryWindow(HistoryViewModel vm)
    {
        InitializeComponent();
        DataContext = vm;
    }
}
