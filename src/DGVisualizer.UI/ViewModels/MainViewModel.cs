using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DGVisualizer.Analyzer;
using DGVisualizer.UI.Services;

namespace DGVisualizer.UI.ViewModels;

public partial class MainViewModel : ViewModelBase
{
    public Func<Task<string?>>? PickSlnxFileAsync { get; set; }

    [ObservableProperty]
    private bool _isLoading;

    [ObservableProperty]
    private string? _errorMessage;

    [ObservableProperty]
    private string? _solutionName;

    [ObservableProperty]
    private double _canvasWidth = 800;

    [ObservableProperty]
    private double _canvasHeight = 600;

    [ObservableProperty] 
    private bool _isCycle;

    public ObservableCollection<GraphNodeViewModel> Nodes { get; } = [];
    public ObservableCollection<GraphEdgeViewModel> Edges { get; } = [];

    private readonly Dictionary<string, GraphNodeViewModel> _nodeLookup = new(StringComparer.OrdinalIgnoreCase);

    public void RegisterNode(GraphNodeViewModel node)
    {
        _nodeLookup[node.Id] = node;
    }

    private GraphNodeViewModel? _selectedNode;
    public GraphNodeViewModel? SelectedNode
    {
        get => _selectedNode;
        set
        {
            if (SetProperty(ref _selectedNode, value))
            {
                ApplyHighlighting(_selectedNode);
            }
        }
    }

    private GraphNodeViewModel? _hoveredNode;
    public GraphNodeViewModel? HoveredNode
    {
        get => _hoveredNode;
        set
        {
            if (SetProperty(ref _hoveredNode, value))
            {
                ApplyHighlighting(_selectedNode ?? _hoveredNode);
            }
        }
    }

    [RelayCommand]
    private async Task OpenSolution()
    {
        if (PickSlnxFileAsync == null)
            return;

        var filePath = await PickSlnxFileAsync();
        if (string.IsNullOrWhiteSpace(filePath))
            return;

        await LoadSolutionFileAsync(filePath);
    }

    public async Task LoadSolutionFileAsync(string filePath)
    {
        IsLoading = true;
        ErrorMessage = null;
        SelectedNode = null;
        HoveredNode = null;

        try
        {
            var graphData = await Task.Run(async () =>
            {
                var solution = await SolutionScanner.LoadSolutionAsync(filePath);
                var projectPaths = SolutionScanner.GetProjectsPaths(solution, filePath);
                var tree = TreeBuilder.BuildTree(projectPaths);
                return GraphLayoutBuilder.BuildLayout(tree);
            });

            Nodes.Clear();
            Edges.Clear();
            _nodeLookup.Clear();

            foreach (var nodeModel in graphData.Nodes)
            {
                var nodeVm = new GraphNodeViewModel(nodeModel);
                Nodes.Add(nodeVm);
                _nodeLookup[nodeVm.Id] = nodeVm;
            }

            foreach (var edgeModel in graphData.Edges)
            {
                Edges.Add(new GraphEdgeViewModel(edgeModel));
            }

            CanvasWidth = Math.Max(800, graphData.TotalWidth);
            CanvasHeight = Math.Max(600, graphData.TotalHeight);
            SolutionName = Path.GetFileName(filePath);
            IsCycle = graphData.Nodes.Any(x => x.IsInCycle);
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Error loading solution: {ex.Message}";
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    public void SelectNode(GraphNodeViewModel? node)
    {
        if (ReferenceEquals(SelectedNode, node))
        {
            SelectedNode = null;
        }
        else
        {
            SelectedNode = node;
        }
    }

    [RelayCommand]
    public void HoverNode(GraphNodeViewModel? node)
    {
        HoveredNode = node;
    }

    public void MoveNode(GraphNodeViewModel node, double newX, double newY)
    {
        var clampedX = Math.Max(10, newX);
        var clampedY = Math.Max(10, newY);

        node.UpdatePosition(clampedX, clampedY);

        if (clampedX + node.Width + 50 > CanvasWidth)
        {
            CanvasWidth = clampedX + node.Width + 100;
        }

        if (clampedY + node.Height + 50 > CanvasHeight)
        {
            CanvasHeight = clampedY + node.Height + 100;
        }

        foreach (var edge in Edges)
        {
            var isSource = string.Equals(edge.SourceId, node.Id, StringComparison.OrdinalIgnoreCase);
            var isTarget = string.Equals(edge.TargetId, node.Id, StringComparison.OrdinalIgnoreCase);

            if (!isSource && !isTarget)
                continue;

            if (_nodeLookup.TryGetValue(edge.SourceId, out var sourceNode) &&
                _nodeLookup.TryGetValue(edge.TargetId, out var targetNode))
            {
                var (pathData, arrowData) = GraphLayoutBuilder.CalculateEdgeData(sourceNode.Model, targetNode.Model);
                edge.UpdateGeometry(pathData, arrowData);
            }
        }
    }

    private void ApplyHighlighting(GraphNodeViewModel? activeNode)
    {
        if (activeNode == null)
        {
            foreach (var node in Nodes)
            {
                node.Opacity = 1.0;
                node.IsHighlighted = false;
            }

            foreach (var edge in Edges)
            {
                edge.Opacity = 1.0;
                edge.IsHighlighted = false;
            }
            return;
        }

        var highlightedTargetIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var edge in Edges)
        {
            if (string.Equals(edge.SourceId, activeNode.Id, StringComparison.OrdinalIgnoreCase))
            {
                edge.IsHighlighted = true;
                edge.Opacity = 1.0;
                highlightedTargetIds.Add(edge.TargetId);
            }
            else
            {
                edge.IsHighlighted = false;
                edge.Opacity = 0.2;
            }
        }

        foreach (var node in Nodes)
        {
            if (string.Equals(node.Id, activeNode.Id, StringComparison.OrdinalIgnoreCase))
            {
                node.IsHighlighted = true;
                node.Opacity = 1.0;
            }
            else if (highlightedTargetIds.Contains(node.Id))
            {
                node.IsHighlighted = true;
                node.Opacity = 1.0;
            }
            else
            {
                node.IsHighlighted = false;
                node.Opacity = 0.3;
            }
        }
    }
}
