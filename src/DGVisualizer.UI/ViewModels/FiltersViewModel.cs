namespace DGVisualizer.UI.ViewModels;

public partial class FiltersViewModel : ViewModelBase
{
    private readonly MainViewModel _mainViewModel;

    public FiltersViewModel(MainViewModel mainViewModel)
    {
        _mainViewModel = mainViewModel;
    }

    public MainViewModel Main => _mainViewModel;
}
