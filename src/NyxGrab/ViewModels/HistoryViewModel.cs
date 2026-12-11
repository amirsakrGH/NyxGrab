using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NyxGrab.Helpers;
using NyxGrab.Models;
using NyxGrab.Services;

namespace NyxGrab.ViewModels;

public partial class HistoryViewModel : ObservableObject
{
    readonly HistoryService _history;

    public HistoryViewModel(HistoryService history)
    {
        _history = history;
        foreach (var e in history.List()) Entries.Add(e);
    }

    public ObservableCollection<HistoryEntry> Entries { get; } = [];
    public bool IsEmpty => Entries.Count == 0;

    [RelayCommand]
    void OpenFile(HistoryEntry e)
    {
        if (File.Exists(e.Path)) Process.Start(new ProcessStartInfo(e.Path) { UseShellExecute = true });
    }

    [RelayCommand]
    void OpenFolder(HistoryEntry e)
    {
        if (File.Exists(e.Path)) Ui.ShowInFolder(e.Path);
    }

    [RelayCommand]
    void Delete(HistoryEntry e)
    {
        _history.Delete(e.Id);
        Entries.Remove(e);
        OnPropertyChanged(nameof(IsEmpty));
    }

    [RelayCommand]
    void Clear()
    {
        if (MessageBox.Show(Ui.Str("Str.ClearHistoryConfirm"), "NyxGrab", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
        _history.Clear();
        Entries.Clear();
        OnPropertyChanged(nameof(IsEmpty));
    }
}
