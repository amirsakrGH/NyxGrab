using CommunityToolkit.Mvvm.ComponentModel;
using NyxGrab.Helpers;
using NyxGrab.Models;

namespace NyxGrab.ViewModels;

public partial class EntryViewModel(MediaEntry entry) : ObservableObject
{
    public MediaEntry Entry { get; } = entry;
    public string DurationText => Format.Duration(Entry.Duration);

    [ObservableProperty] bool _isSelected = true;
}
