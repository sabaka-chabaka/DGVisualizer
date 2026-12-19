using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DGVisualizer.Analyzer;
using DGVisualizer.UI.Localization;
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

    [ObservableProperty]
    private bool _showPackages = true;

    [ObservableProperty]
    private bool _hideSystemPackages = false;

    public int ProjectCount => Nodes.Count(n => !n.IsPackage);
    public int PackageCount => Nodes.Count(n => n.IsPackage);

    private List<DGVisualizer.Analyzer.TreeUnit>? _loadedTree;

    partial void OnShowPackagesChanged(bool value)
    {
        ApplyGraphLayout();
    }

    partial void OnHideSystemPackagesChanged(bool value)
    {
        ApplyGraphLayout();
    }

    private void ApplyGraphLayout()
    {
        if (_loadedTree == null)
            return;

        var graphData = GraphLayoutBuilder.BuildLayout(_loadedTree, ShowPackages, HideSystemPackages);

        Nodes.Clear();
        Edges.Clear();
        _nodeLookup.Clear();
        CloseSearch();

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
        IsCycle = graphData.Nodes.Any(x => x.IsInCycle);

        OnPropertyChanged(nameof(ProjectCount));
        OnPropertyChanged(nameof(PackageCount));
    }

    [ObservableProperty]
    private bool _isSearchOpen;

    [ObservableProperty]
    private string _searchQuery = string.Empty;

    [ObservableProperty]
    private string _searchMatchCountText = string.Empty;

    private readonly List<GraphNodeViewModel> _matchedNodes = [];
    public IReadOnlyList<GraphNodeViewModel> MatchedNodes => _matchedNodes;

    [ObservableProperty]
    private int _currentMatchIndex = -1;

    public event Action<GraphNodeViewModel>? RequestFocusNode;

    public ObservableCollection<GraphNodeViewModel> Nodes { get; } = [];
    public ObservableCollection<GraphEdgeViewModel> Edges { get; } = [];

    [ObservableProperty]
    private bool _isSidePanelOpen;

    [ObservableProperty]
    private ActivityBarItemViewModel? _activeItem;

    public ObservableCollection<ActivityBarItemViewModel> ActivityBarItems { get; } = [];
    public ObservableCollection<ActivityBarItemViewModel> TopActivityBarItems { get; } = [];
    public ObservableCollection<ActivityBarItemViewModel> BottomActivityBarItems { get; } = [];

    public MainViewModel()
    {
        RegisterDefaultActivityBarItems();
    }

    private void RegisterDefaultActivityBarItems()
    {
        RegisterActivityBarItem(new ActivityBarItemViewModel(
            id: "project-tree",
            title: Localization.Localization.GetString(LocalizationType.ActivityBarProjectTree) ?? "Project Tree",
            icon: "📁",
            content: new ProjectTreeViewModel(this)
        ));

        RegisterActivityBarItem(new ActivityBarItemViewModel(
            id: "filters",
            title: Localization.Localization.GetString(LocalizationType.ActivityBarFilters) ?? "Filters",
            icon: "⚡",
            content: new FiltersViewModel(this)
        ));

        RegisterActivityBarItem(new ActivityBarItemViewModel(
            id: "settings",
            title: Localization.Localization.GetString(LocalizationType.ActivityBarSettings) ?? "Settings",
            icon: "⚙️",
            content: new SettingsViewModel(this),
            isBottom: true
        ));
    }

    /// <summary>
    /// Registers a tool tab in the Activity Bar.
    /// Future features can call this method to add their own tab and panel view without modifying the main layout.
    /// </summary>
    public void RegisterActivityBarItem(ActivityBarItemViewModel item)
    {
        if (ActivityBarItems.Any(x => string.Equals(x.Id, item.Id, StringComparison.OrdinalIgnoreCase)))
            return;

        item.SetToggleAction(ToggleActivityBarItem);
        ActivityBarItems.Add(item);

        if (item.IsBottom)
        {
            BottomActivityBarItems.Add(item);
        }
        else
        {
            TopActivityBarItems.Add(item);
        }
    }

    [RelayCommand]
    public void ToggleActivityBarItem(ActivityBarItemViewModel? item)
    {
        if (item == null)
            return;

        if (ActiveItem == item && IsSidePanelOpen)
        {
            CloseSidePanel();
        }
        else
        {
            OpenSidePanel(item);
        }
    }

    public void OpenSidePanel(ActivityBarItemViewModel item)
    {
        foreach (var it in ActivityBarItems)
        {
            it.IsActive = (it == item);
        }
        ActiveItem = item;
        IsSidePanelOpen = true;
    }

    [RelayCommand]
    public void CloseSidePanel()
    {
        IsSidePanelOpen = false;
        foreach (var it in ActivityBarItems)
        {
            it.IsActive = false;
        }
        ActiveItem = null;
    }

    public void FocusNode(GraphNodeViewModel node)
    {
        RequestFocusNode?.Invoke(node);
    }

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
            var (tree, graphData) = await Task.Run(async () =>
            {
                var projectPaths = await SolutionScanner.GetProjectsPathsAsync(filePath);
                var loadedTree = TreeBuilder.BuildTree(projectPaths);
                var layout = GraphLayoutBuilder.BuildLayout(loadedTree, ShowPackages, HideSystemPackages);
                return (loadedTree, layout);
            });

            _loadedTree = tree;

            Nodes.Clear();
            Edges.Clear();
            _nodeLookup.Clear();
            CloseSearch();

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

            OnPropertyChanged(nameof(ProjectCount));
            OnPropertyChanged(nameof(PackageCount));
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

    partial void OnSearchQueryChanged(string value)
    {
        UpdateSearchResults();
    }

    [RelayCommand]
    public void ToggleSearch()
    {
        if (IsSearchOpen)
        {
            CloseSearch();
        }
        else
        {
            OpenSearch();
        }
    }

    [RelayCommand]
    public void OpenSearch()
    {
        IsSearchOpen = true;
        UpdateSearchResults();
    }

    [RelayCommand]
    public void CloseSearch()
    {
        IsSearchOpen = false;
        SearchQuery = string.Empty;
        ClearSearchHighlights();
    }

    [RelayCommand]
    public void NextSearchMatch()
    {
        if (_matchedNodes.Count == 0)
            return;

        CurrentMatchIndex = (CurrentMatchIndex + 1) % _matchedNodes.Count;
        ActivateCurrentMatch();
    }

    [RelayCommand]
    public void PreviousSearchMatch()
    {
        if (_matchedNodes.Count == 0)
            return;

        CurrentMatchIndex = (CurrentMatchIndex - 1 + _matchedNodes.Count) % _matchedNodes.Count;
        ActivateCurrentMatch();
    }

    private void UpdateSearchResults()
    {
        _matchedNodes.Clear();

        if (!IsSearchOpen || string.IsNullOrWhiteSpace(SearchQuery))
        {
            CurrentMatchIndex = -1;
            SearchMatchCountText = string.Empty;
            ClearSearchHighlights();
            return;
        }

        var query = SearchQuery.Trim();
        foreach (var node in Nodes)
        {
            var isMatch = node.ProjectName.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                          node.FullPath.Contains(query, StringComparison.OrdinalIgnoreCase);

            node.IsSearchMatch = isMatch;
            node.IsActiveSearchMatch = false;

            if (isMatch)
            {
                _matchedNodes.Add(node);
            }
        }

        if (_matchedNodes.Count > 0)
        {
            CurrentMatchIndex = 0;
            SearchMatchCountText = $"1 of {_matchedNodes.Count}";
            ActivateCurrentMatch();
        }
        else
        {
            CurrentMatchIndex = -1;
            SearchMatchCountText = "0 of 0";
        }
    }

    private void ActivateCurrentMatch()
    {
        if (_matchedNodes.Count == 0 || CurrentMatchIndex < 0 || CurrentMatchIndex >= _matchedNodes.Count)
        {
            return;
        }

        SearchMatchCountText = $"{CurrentMatchIndex + 1} of {_matchedNodes.Count}";

        for (int i = 0; i < _matchedNodes.Count; i++)
        {
            _matchedNodes[i].IsActiveSearchMatch = (i == CurrentMatchIndex);
        }

        var activeNode = _matchedNodes[CurrentMatchIndex];
        RequestFocusNode?.Invoke(activeNode);
    }

    private void ClearSearchHighlights()
    {
        _matchedNodes.Clear();
        CurrentMatchIndex = -1;
        SearchMatchCountText = string.Empty;
        foreach (var node in Nodes)
        {
            node.IsSearchMatch = false;
            node.IsActiveSearchMatch = false;
        }
    }
}
