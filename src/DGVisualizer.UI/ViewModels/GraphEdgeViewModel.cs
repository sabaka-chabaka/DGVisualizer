using CommunityToolkit.Mvvm.ComponentModel;
using DGVisualizer.UI.Models;

namespace DGVisualizer.UI.ViewModels;

public partial class GraphEdgeViewModel : ViewModelBase
{
    public GraphEdgeModel Model { get; }

    public string SourceId => Model.SourceId;
    public string TargetId => Model.TargetId;

    [ObservableProperty]
    private string _pathData = string.Empty;

    [ObservableProperty]
    private string _arrowData = string.Empty;

    [ObservableProperty]
    private double _opacity = 1.0;

    [ObservableProperty]
    private bool _isHighlighted;

    [ObservableProperty]
    private bool _isInCycle;

    public GraphEdgeViewModel(GraphEdgeModel model)
    {
        Model = model;
        _pathData = model.PathData;
        _arrowData = model.ArrowData;
        _isInCycle = model.IsInCycle;
    }

    public void UpdateGeometry(string pathData, string arrowData)
    {
        PathData = pathData;
        ArrowData = arrowData;
        Model.PathData = pathData;
        Model.ArrowData = arrowData;
    }
}
