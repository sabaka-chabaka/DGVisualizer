using DGVisualizer.Analyzer;
using DGVisualizer.UI.Models;
using DGVisualizer.UI.Services;
using DGVisualizer.UI.ViewModels;

namespace DGVisualizer.Tests;

public class GraphLayoutBuilderTests
{
    private static readonly string CorePath = Path.Combine(Path.GetTempPath(), "Projects", "Core", "Core.csproj");
    private static readonly string AppPath = Path.Combine(Path.GetTempPath(), "Projects", "App", "App.csproj");
    private static readonly string UtilPath = Path.Combine(Path.GetTempPath(), "Projects", "Util", "Util.csproj");

    [Fact]
    public void BuildLayout_EmptyTree_ReturnsEmptyData()
    {
        var data = GraphLayoutBuilder.BuildLayout([]);

        Assert.Empty(data.Nodes);
        Assert.Empty(data.Edges);
        Assert.Equal(0, data.TotalWidth);
        Assert.Equal(0, data.TotalHeight);
    }

    [Fact]
    public void BuildLayout_SimpleDependencyTree_ReturnsCorrectNodesAndEdges()
    {
        var core = new TreeUnit(CorePath, []);
        var app = new TreeUnit(AppPath, [core]);
        var data = GraphLayoutBuilder.BuildLayout([app, core]);

        Assert.Equal(2, data.Nodes.Count);
        Assert.Single(data.Edges);

        var edge = data.Edges[0];
        Assert.Equal(AppPath, edge.SourceId);
        Assert.Equal(CorePath, edge.TargetId);
        Assert.StartsWith("M ", edge.PathData);
        Assert.Contains(" C ", edge.PathData);
        Assert.StartsWith("M ", edge.ArrowData);
        Assert.EndsWith("Z", edge.ArrowData);

        var appNode = Assert.Single(data.Nodes, n => n.ProjectName == "App");
        var coreNode = Assert.Single(data.Nodes, n => n.ProjectName == "Core");

        Assert.True(appNode.X >= 0);
        Assert.True(appNode.Y >= 0);
        Assert.True(coreNode.X >= 0);
        Assert.True(coreNode.Y >= 0);
        Assert.True(coreNode.Y > appNode.Y);
    }

    [Fact]
    public void MainViewModel_Highlighting_HighlightsTargetNodesAndOutgoingEdges()
    {
        var core = new TreeUnit(CorePath, []);
        var util = new TreeUnit(UtilPath, []);
        var app = new TreeUnit(AppPath, [core]);

        var data = GraphLayoutBuilder.BuildLayout([app, core, util]);

        var vm = new MainViewModel();
        foreach (var edge in data.Edges)
        {
            vm.Edges.Add(new GraphEdgeViewModel(edge));
        }
        foreach (var node in data.Nodes)
        {
            vm.Nodes.Add(new GraphNodeViewModel(node));
        }

        var appVm = Assert.Single(vm.Nodes, n => n.ProjectName == "App");
        var coreVm = Assert.Single(vm.Nodes, n => n.ProjectName == "Core");
        var utilVm = Assert.Single(vm.Nodes, n => n.ProjectName == "Util");

        vm.SelectNode(appVm);

        Assert.True(appVm.IsHighlighted);
        Assert.Equal(1.0, appVm.Opacity);

        Assert.True(coreVm.IsHighlighted);
        Assert.Equal(1.0, coreVm.Opacity);

        Assert.False(utilVm.IsHighlighted);
        Assert.True(utilVm.Opacity < 1.0);

        var appEdge = Assert.Single(vm.Edges);
        Assert.True(appEdge.IsHighlighted);
        Assert.Equal(1.0, appEdge.Opacity);

        vm.SelectNode(appVm);
        Assert.False(appVm.IsHighlighted);
        Assert.Equal(1.0, appVm.Opacity);
        Assert.False(coreVm.IsHighlighted);
        Assert.Equal(1.0, coreVm.Opacity);
        Assert.False(utilVm.IsHighlighted);
        Assert.Equal(1.0, utilVm.Opacity);
    }

    [Fact]
    public void MainViewModel_MoveNode_UpdatesNodePositionAndEdgeGeometry()
    {
        var core = new TreeUnit(CorePath, []);
        var app = new TreeUnit(AppPath, [core]);

        var data = GraphLayoutBuilder.BuildLayout([app, core]);

        var vm = new MainViewModel();
        foreach (var node in data.Nodes)
        {
            var nodeVm = new GraphNodeViewModel(node);
            vm.Nodes.Add(nodeVm);
            vm.RegisterNode(nodeVm);
        }

        foreach (var edge in data.Edges)
        {
            vm.Edges.Add(new GraphEdgeViewModel(edge));
        }

        var appVm = Assert.Single(vm.Nodes, n => n.ProjectName == "App");
        var coreVm = Assert.Single(vm.Nodes, n => n.ProjectName == "Core");
        var edgeVm = Assert.Single(vm.Edges);

        var initialPath = edgeVm.PathData;
        var initialArrow = edgeVm.ArrowData;

        vm.MoveNode(appVm, 500, 600);

        Assert.Equal(500, appVm.X);
        Assert.Equal(600, appVm.Y);
        Assert.Equal(500, appVm.Model.X);
        Assert.Equal(600, appVm.Model.Y);

        Assert.NotEqual(initialPath, edgeVm.PathData);
        Assert.StartsWith("M ", edgeVm.PathData);
        Assert.Contains(" C ", edgeVm.PathData);
        Assert.StartsWith("M ", edgeVm.ArrowData);
        Assert.EndsWith("Z", edgeVm.ArrowData);
    }

    private static GraphNodeModel CreateTestNode(string id, double x, double y, double width = 200, double height = 50) =>
        new()
        {
            Id = id,
            FullPath = id,
            ProjectName = id,
            X = x,
            Y = y,
            Width = width,
            Height = height
        };

    [Fact]
    public void CalculateEdgeData_SourceAboveTarget_ConnectsBottomToTopWithDownwardFlow()
    {
        var source = CreateTestNode("Source", 100, 100);
        var target = CreateTestNode("Target", 100, 300);

        var (pathData, arrowData) = GraphLayoutBuilder.CalculateEdgeData(source, target);

        // Start should be at bottom of source: X=200, Y=150
        Assert.StartsWith("M 200.00,150.00", pathData);
        // End should be at top of target: X=200, Y=300
        Assert.EndsWith("200.00,300.00", pathData);
        // Arrow tip should be at top of target: X=200, Y=300
        Assert.StartsWith("M 200.00,300.00", arrowData);
    }

    [Fact]
    public void CalculateEdgeData_SourceBelowTarget_ConnectsTopToBottomWithUpwardFlow()
    {
        var source = CreateTestNode("Source", 100, 300);
        var target = CreateTestNode("Target", 100, 100);

        var (pathData, arrowData) = GraphLayoutBuilder.CalculateEdgeData(source, target);

        // Start should be at top of source: X=200, Y=300
        Assert.StartsWith("M 200.00,300.00", pathData);
        // End should be at bottom of target: X=200, Y=150
        Assert.EndsWith("200.00,150.00", pathData);
        // Arrow tip should be at bottom of target: X=200, Y=150
        Assert.StartsWith("M 200.00,150.00", arrowData);
    }

    [Fact]
    public void CalculateEdgeData_SourceLeftOfTarget_ConnectsRightToLeft()
    {
        var source = CreateTestNode("Source", 100, 100);
        var target = CreateTestNode("Target", 400, 100);

        var (pathData, arrowData) = GraphLayoutBuilder.CalculateEdgeData(source, target);

        // Start at right side of source: X=300, Y=125
        Assert.StartsWith("M 300.00,125.00", pathData);
        // End at left side of target: X=400, Y=125
        Assert.EndsWith("400.00,125.00", pathData);
        // Arrow tip at left side of target: X=400, Y=125
        Assert.StartsWith("M 400.00,125.00", arrowData);
    }

    [Fact]
    public void BuildLayout_CircularDependency_MarksCycleNodesAndEdges()
    {
        var nodeA = new TreeUnit("A.csproj", []);
        var nodeB = new TreeUnit("B.csproj", []);
        var nodeC = new TreeUnit("C.csproj", []);

        nodeA.Dependencies.Add(nodeB);
        nodeB.Dependencies.Add(nodeC);
        nodeC.Dependencies.Add(nodeA);

        var data = GraphLayoutBuilder.BuildLayout([nodeA]);

        Assert.Equal(3, data.Nodes.Count);
        Assert.Equal(3, data.Edges.Count);

        Assert.All(data.Nodes, n => Assert.True(n.IsInCycle));
        Assert.All(data.Edges, e => Assert.True(e.IsInCycle));
    }

    [Fact]
    public void BuildLayout_PartialCycle_OnlyMarksNodesAndEdgesInCycle()
    {
        var root = new TreeUnit("Root.csproj", []);
        var nodeA = new TreeUnit("A.csproj", []);
        var nodeB = new TreeUnit("B.csproj", []);
        var leaf = new TreeUnit("Leaf.csproj", []);

        // Root -> A <-> B -> Leaf
        root.Dependencies.Add(nodeA);
        nodeA.Dependencies.Add(nodeB);
        nodeB.Dependencies.Add(nodeA);
        nodeB.Dependencies.Add(leaf);

        var data = GraphLayoutBuilder.BuildLayout([root]);

        var rootNode = Assert.Single(data.Nodes, n => n.ProjectName == "Root");
        var aNode = Assert.Single(data.Nodes, n => n.ProjectName == "A");
        var bNode = Assert.Single(data.Nodes, n => n.ProjectName == "B");
        var leafNode = Assert.Single(data.Nodes, n => n.ProjectName == "Leaf");

        Assert.False(rootNode.IsInCycle);
        Assert.False(leafNode.IsInCycle);
        Assert.True(aNode.IsInCycle);
        Assert.True(bNode.IsInCycle);

        var rootToA = Assert.Single(data.Edges, e => e.SourceId == "Root.csproj" && e.TargetId == "A.csproj");
        var aToB = Assert.Single(data.Edges, e => e.SourceId == "A.csproj" && e.TargetId == "B.csproj");
        var bToA = Assert.Single(data.Edges, e => e.SourceId == "B.csproj" && e.TargetId == "A.csproj");
        var bToLeaf = Assert.Single(data.Edges, e => e.SourceId == "B.csproj" && e.TargetId == "Leaf.csproj");

        Assert.False(rootToA.IsInCycle);
        Assert.False(bToLeaf.IsInCycle);
        Assert.True(aToB.IsInCycle);
        Assert.True(bToA.IsInCycle);
    }

    [Fact]
    public void BuildLayout_WithPackageNode_CreatesPackageGraphNode()
    {
        var pkg = new TreeUnit("nuget:Newtonsoft.Json", [], DependencyNodeType.Package, "13.0.3", "Newtonsoft.Json");
        var app = new TreeUnit(AppPath, [pkg]);

        var data = GraphLayoutBuilder.BuildLayout([app]);

        Assert.Equal(2, data.Nodes.Count);
        var pkgNode = Assert.Single(data.Nodes, n => n.ProjectName == "Newtonsoft.Json");
        Assert.True(pkgNode.IsPackage);
        Assert.Equal(DependencyNodeType.Package, pkgNode.NodeType);
        Assert.Equal("13.0.3", pkgNode.Version);
        Assert.Equal("nuget:Newtonsoft.Json", pkgNode.Id);

        var edge = Assert.Single(data.Edges);
        Assert.Equal(AppPath, edge.SourceId);
        Assert.Equal("nuget:Newtonsoft.Json", edge.TargetId);
    }

    [Fact]
    public void BuildLayout_IncludePackagesFalse_OmitsPackageNodes()
    {
        var pkg = new TreeUnit("nuget:Newtonsoft.Json", [], DependencyNodeType.Package, "13.0.3", "Newtonsoft.Json");
        var app = new TreeUnit(AppPath, [pkg]);

        var data = GraphLayoutBuilder.BuildLayout([app], includePackages: false);

        var singleNode = Assert.Single(data.Nodes);
        Assert.Equal("App", singleNode.ProjectName);
        Assert.False(singleNode.IsPackage);
        Assert.Empty(data.Edges);
    }

    [Fact]
    public void BuildLayout_HideSystemPackages_FiltersOutSystemPackages()
    {
        var sysPkg = new TreeUnit("nuget:System.Text.Json", [], DependencyNodeType.Package, "8.0.0", "System.Text.Json");
        var msPkg = new TreeUnit("nuget:Microsoft.Extensions.Logging", [], DependencyNodeType.Package, "8.0.0", "Microsoft.Extensions.Logging");
        var appPkg = new TreeUnit("nuget:Serilog", [], DependencyNodeType.Package, "3.1.1", "Serilog");
        var app = new TreeUnit(AppPath, [sysPkg, msPkg, appPkg]);

        var data = GraphLayoutBuilder.BuildLayout([app], includePackages: true, hideSystemPackages: true);

        Assert.Equal(2, data.Nodes.Count);
        Assert.Contains(data.Nodes, n => n.ProjectName == "App");
        Assert.Contains(data.Nodes, n => n.ProjectName == "Serilog");
        Assert.DoesNotContain(data.Nodes, n => n.ProjectName == "System.Text.Json");
        Assert.DoesNotContain(data.Nodes, n => n.ProjectName == "Microsoft.Extensions.Logging");
    }
}
