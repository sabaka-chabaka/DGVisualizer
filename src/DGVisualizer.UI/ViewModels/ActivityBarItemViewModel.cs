using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace DGVisualizer.UI.ViewModels;

/// <summary>
/// Represents a tool tab/button in the Activity Bar.
/// Future features can register their own tabs by creating an instance of this class
/// and passing it to MainViewModel.RegisterActivityBarItem(...).
/// </summary>
public partial class ActivityBarItemViewModel : ViewModelBase
{
    private Action<ActivityBarItemViewModel>? _toggleAction;

    [ObservableProperty]
    private string _id;

    [ObservableProperty]
    private string _title;

    [ObservableProperty]
    private string _icon;

    [ObservableProperty]
    private object? _content;

    [ObservableProperty]
    private bool _isActive;

    [ObservableProperty]
    private bool _isBottom;

    public ActivityBarItemViewModel(
        string id,
        string title,
        string icon,
        object? content = null,
        bool isBottom = false)
    {
        _id = id;
        _title = title;
        _icon = icon;
        _content = content;
        _isBottom = isBottom;
    }

    public void SetToggleAction(Action<ActivityBarItemViewModel> toggleAction)
    {
        _toggleAction = toggleAction;
    }

    [RelayCommand]
    private void Toggle()
    {
        _toggleAction?.Invoke(this);
    }
}
