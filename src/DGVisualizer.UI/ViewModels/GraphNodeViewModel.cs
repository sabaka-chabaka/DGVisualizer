using CommunityToolkit.Mvvm.ComponentModel;
using DGVisualizer.UI.Models;

namespace DGVisualizer.UI.ViewModels;

public partial class GraphNodeViewModel : ViewModelBase
{
    public GraphNodeModel Model { get; }

    public string Id => Model.Id;
    public string FullPath => Model.FullPath;
    public string ProjectName => Model.ProjectName;
    public double Width => Model.Width;
    public double Height => Model.Height;

    [ObservableProperty]
    private double _x;

    [ObservableProperty]
    private double _y;

    [ObservableProperty]
    private double _opacity = 1.0;

    [ObservableProperty]
    private bool _isHighlighted;

    [ObservableProperty]
    private bool _isInCycle;

    [ObservableProperty]
    private bool _isSearchMatch;

    [ObservableProperty]
    private bool _isActiveSearchMatch;

    public GraphNodeViewModel(GraphNodeModel model)
    {
        Model = model;
        _x = model.X;
        _y = model.Y;
        _isInCycle = model.IsInCycle;
    }

    public void UpdatePosition(double x, double y)
    {
        X = x;
        Y = y;
        Model.X = x;
        Model.Y = y;
    }
}
