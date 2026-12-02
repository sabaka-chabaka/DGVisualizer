using CommunityToolkit.Mvvm.Input;

namespace DGVisualizer.UI.ViewModels;

public partial class ProjectTreeViewModel : ViewModelBase
{
    private readonly MainViewModel _mainViewModel;

    public ProjectTreeViewModel(MainViewModel mainViewModel)
    {
        _mainViewModel = mainViewModel;
    }

    public MainViewModel Main => _mainViewModel;

    [RelayCommand]
    private void FocusProject(GraphNodeViewModel? node)
    {
        if (node != null)
        {
            _mainViewModel.SelectedNode = node;
            _mainViewModel.FocusNode(node);
        }
    }
}
