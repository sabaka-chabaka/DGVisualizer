using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Avalonia.VisualTree;
using DGVisualizer.UI;
using DGVisualizer.UI.Models;
using DGVisualizer.UI.Services;
using DGVisualizer.UI.ViewModels;
using DGVisualizer.UI.Views;

namespace DGVisualizer.Tests;

public class UiRenderingTests
{
    private static readonly object AppLock = new();

    private static void EnsureApp()
    {
        lock (AppLock)
        {
            if (Application.Current == null)
            {
                try
                {
                    AppBuilder.Configure<App>()
                        .UseHeadless(new AvaloniaHeadlessPlatformOptions())
                        .SetupWithoutStarting();
                }
                catch (InvalidOperationException)
                {
                    // Already initialized by another test runner
                }
            }
        }
    }

    [Fact]
    public void MainWindow_NodesAreProperlyPositionedInCanvas()
    {
        EnsureApp();

        var vm = new MainViewModel();
        var node = new GraphNodeModel
        {
            Id = "A",
            FullPath = @"C:\Test\A.csproj",
            ProjectName = "A",
            X = 150,
            Y = 250,
            Width = 220,
            Height = 60
        };
        vm.Nodes.Add(new GraphNodeViewModel(node));

        var window = new MainWindow
        {
            DataContext = vm
        };
        window.Show();

        var presenters = window.GetVisualDescendants().OfType<ContentPresenter>().ToList();
        var nodePresenter = presenters.FirstOrDefault(p => p.DataContext is GraphNodeViewModel);
        Assert.NotNull(nodePresenter);
        Assert.Equal(150.0, Canvas.GetLeft(nodePresenter));
        Assert.Equal(250.0, Canvas.GetTop(nodePresenter));
    }

    [Fact]
    public void MainWindow_EdgesAreProperlyRendered()
    {
        EnsureApp();

        var vm = new MainViewModel();
        var edge = new GraphEdgeModel
        {
            SourceId = "A",
            TargetId = "B",
            PathData = "M 100,100 L 100,200",
            ArrowData = "M 100,200 L 95,190 L 105,190 Z"
        };
        var edgeVm = new GraphEdgeViewModel(edge);
        vm.Edges.Add(edgeVm);

        var window = new MainWindow
        {
            DataContext = vm
        };
        window.Show();

        var paths = window.GetVisualDescendants().OfType<Avalonia.Controls.Shapes.Path>().ToList();
        Assert.Equal(2, paths.Count);
        var linePath = paths[0];
        var arrowPath = paths[1];

        Assert.NotNull(linePath.Stroke);
        Assert.NotNull(arrowPath.Fill);

        var strokeColor = linePath.Stroke.ToString();
        var fillColor = arrowPath.Fill.ToString();

        window.Measure(new Size(1000, 1000));
        window.Arrange(new Rect(0, 0, 1000, 1000));

        Assert.True(linePath.StrokeThickness > 0);
        Assert.NotNull(linePath.Stroke);
        Assert.NotNull(arrowPath.Fill);

        var defaultStroke = linePath.Stroke.ToString();
        var defaultThickness = linePath.StrokeThickness;

        edgeVm.IsHighlighted = true;

        var highlightedStroke = linePath.Stroke.ToString();
        var highlightedThickness = linePath.StrokeThickness;

        Assert.Equal(2.0, defaultThickness);
        Assert.Equal(3.0, highlightedThickness);
        Assert.NotEqual(defaultStroke, highlightedStroke);
    }

    [Fact]
    public void MainWindow_CircularDependencies_RenderWithCycleStyles()
    {
        EnsureApp();

        var vm = new MainViewModel();
        var cycleNode = new GraphNodeModel
        {
            Id = "A",
            FullPath = @"C:\Test\A.csproj",
            ProjectName = "A",
            X = 50,
            Y = 50,
            Width = 220,
            Height = 60,
            IsInCycle = true
        };
        var normalNode = new GraphNodeModel
        {
            Id = "B",
            FullPath = @"C:\Test\B.csproj",
            ProjectName = "B",
            X = 350,
            Y = 50,
            Width = 220,
            Height = 60,
            IsInCycle = false
        };

        var cycleEdge = new GraphEdgeModel
        {
            SourceId = "A",
            TargetId = "B",
            PathData = "M 50,50 L 350,50",
            ArrowData = "M 350,50 L 340,45 L 340,55 Z",
            IsInCycle = true
        };
        var normalEdge = new GraphEdgeModel
        {
            SourceId = "B",
            TargetId = "A",
            PathData = "M 350,70 L 50,70",
            ArrowData = "M 50,70 L 60,65 L 60,75 Z",
            IsInCycle = false
        };

        vm.Nodes.Add(new GraphNodeViewModel(cycleNode));
        vm.Nodes.Add(new GraphNodeViewModel(normalNode));
        vm.Edges.Add(new GraphEdgeViewModel(cycleEdge));
        vm.Edges.Add(new GraphEdgeViewModel(normalEdge));

        var window = new MainWindow
        {
            DataContext = vm
        };
        window.Show();
        window.Measure(new Size(1000, 1000));
        window.Arrange(new Rect(0, 0, 1000, 1000));

        var borders = window.GetVisualDescendants()
            .OfType<Border>()
            .Where(b => b.DataContext is GraphNodeViewModel)
            .ToList();
        Assert.Equal(2, borders.Count);

        var cycleBorder = borders.First(b => ((GraphNodeViewModel)b.DataContext!).IsInCycle);
        var normalBorder = borders.First(b => !((GraphNodeViewModel)b.DataContext!).IsInCycle);

        Assert.Contains("cycle", cycleBorder.Classes);
        Assert.DoesNotContain("cycle", normalBorder.Classes);
        Assert.NotEqual(cycleBorder.BorderBrush?.ToString(), normalBorder.BorderBrush?.ToString());

        var paths = window.GetVisualDescendants()
            .OfType<Avalonia.Controls.Shapes.Path>()
            .Where(p => p.DataContext is GraphEdgeViewModel)
            .ToList();

        // 2 edges * 2 paths (line + arrow) = 4 paths
        Assert.Equal(4, paths.Count);
        var cyclePaths = paths.Where(p => ((GraphEdgeViewModel)p.DataContext!).IsInCycle).ToList();
        var normalPaths = paths.Where(p => !((GraphEdgeViewModel)p.DataContext!).IsInCycle).ToList();

        Assert.All(cyclePaths, p => Assert.Contains("cycle", p.Classes));
        Assert.All(normalPaths, p => Assert.DoesNotContain("cycle", p.Classes));

        var cycleLine = cyclePaths.First(p => !string.IsNullOrEmpty(p.Stroke?.ToString()));
        var normalLine = normalPaths.First(p => !string.IsNullOrEmpty(p.Stroke?.ToString()));
        Assert.NotEqual(cycleLine.Stroke?.ToString(), normalLine.Stroke?.ToString());
    }

    [Fact]
    public void MainViewModel_Search_FiltersAndCyclesMatchesCorrectly()
    {
        var vm = new MainViewModel();
        var node1 = new GraphNodeViewModel(new GraphNodeModel
        {
            Id = "Core",
            ProjectName = "MyProject.Core",
            FullPath = @"C:\Src\Core.csproj",
            X = 100,
            Y = 100,
            Width = 200,
            Height = 60
        });
        var node2 = new GraphNodeViewModel(new GraphNodeModel
        {
            Id = "Common",
            ProjectName = "MyProject.Common",
            FullPath = @"C:\Src\Common.csproj",
            X = 400,
            Y = 100,
            Width = 200,
            Height = 60
        });
        var node3 = new GraphNodeViewModel(new GraphNodeModel
        {
            Id = "Tests",
            ProjectName = "MyProject.Tests",
            FullPath = @"C:\Src\Tests.csproj",
            X = 700,
            Y = 100,
            Width = 200,
            Height = 60
        });

        vm.Nodes.Add(node1);
        vm.Nodes.Add(node2);
        vm.Nodes.Add(node3);

        GraphNodeViewModel? focusedNode = null;
        vm.RequestFocusNode += n => focusedNode = n;

        // Initially search closed
        Assert.False(vm.IsSearchOpen);

        // Open search
        vm.ToggleSearch();
        Assert.True(vm.IsSearchOpen);

        // Query matching 2 nodes ("Com" matches Common)
        vm.SearchQuery = "com";
        Assert.Single(vm.MatchedNodes);
        Assert.Equal("1 of 1", vm.SearchMatchCountText);
        Assert.True(node2.IsSearchMatch);
        Assert.True(node2.IsActiveSearchMatch);
        Assert.False(node1.IsSearchMatch);
        Assert.Same(node2, focusedNode);

        // Query matching multiple nodes ("proj" matches all 3)
        vm.SearchQuery = "proj";
        Assert.Equal(3, vm.MatchedNodes.Count);
        Assert.Equal("1 of 3", vm.SearchMatchCountText);
        Assert.True(node1.IsActiveSearchMatch);
        Assert.False(node2.IsActiveSearchMatch);
        Assert.False(node3.IsActiveSearchMatch);
        Assert.Same(node1, focusedNode);

        // Cycle next
        vm.NextSearchMatch();
        Assert.Equal("2 of 3", vm.SearchMatchCountText);
        Assert.False(node1.IsActiveSearchMatch);
        Assert.True(node2.IsActiveSearchMatch);
        Assert.Same(node2, focusedNode);

        vm.NextSearchMatch();
        Assert.Equal("3 of 3", vm.SearchMatchCountText);
        Assert.True(node3.IsActiveSearchMatch);
        Assert.Same(node3, focusedNode);

        // Cycle next wraps to first
        vm.NextSearchMatch();
        Assert.Equal("1 of 3", vm.SearchMatchCountText);
        Assert.True(node1.IsActiveSearchMatch);
        Assert.Same(node1, focusedNode);

        // Cycle previous wraps to last
        vm.PreviousSearchMatch();
        Assert.Equal("3 of 3", vm.SearchMatchCountText);
        Assert.True(node3.IsActiveSearchMatch);
        Assert.Same(node3, focusedNode);

        // Query with no matches
        vm.SearchQuery = "nonexistent";
        Assert.Empty(vm.MatchedNodes);
        Assert.Equal("0 of 0", vm.SearchMatchCountText);
        Assert.False(node1.IsSearchMatch);
        Assert.False(node2.IsSearchMatch);
        Assert.False(node3.IsSearchMatch);

        // Close search resets highlights and query
        vm.CloseSearch();
        Assert.False(vm.IsSearchOpen);
        Assert.Empty(vm.SearchQuery);
        Assert.Empty(vm.SearchMatchCountText);
        Assert.Empty(vm.MatchedNodes);
    }

    [Fact]
    public void MainWindow_SearchUi_RendersAndAppliesMatchClasses()
    {
        EnsureApp();

        var vm = new MainViewModel();
        var node1 = new GraphNodeViewModel(new GraphNodeModel
        {
            Id = "A",
            ProjectName = "ProjectA",
            FullPath = @"C:\Test\ProjectA.csproj",
            X = 50,
            Y = 50,
            Width = 200,
            Height = 60
        });
        var node2 = new GraphNodeViewModel(new GraphNodeModel
        {
            Id = "B",
            ProjectName = "ProjectB",
            FullPath = @"C:\Test\ProjectB.csproj",
            X = 300,
            Y = 50,
            Width = 200,
            Height = 60
        });

        vm.Nodes.Add(node1);
        vm.Nodes.Add(node2);

        var window = new MainWindow
        {
            DataContext = vm
        };
        window.Show();
        window.Measure(new Size(1000, 1000));
        window.Arrange(new Rect(0, 0, 1000, 1000));

        var searchBar = window.FindControl<Border>("SearchBar");
        Assert.NotNull(searchBar);
        Assert.False(searchBar.IsVisible);

        // Open search and type query
        vm.OpenSearch();
        vm.SearchQuery = "Project";

        Assert.True(searchBar.IsVisible);
        var matchCountText = window.FindControl<TextBlock>("SearchMatchCount");
        Assert.NotNull(matchCountText);
        Assert.Equal("1 of 2", matchCountText.Text);

        var nodeBorders = window.GetVisualDescendants()
            .OfType<Border>()
            .Where(b => b.DataContext is GraphNodeViewModel)
            .ToList();
        Assert.Equal(2, nodeBorders.Count);

        var border1 = nodeBorders.First(b => ReferenceEquals(b.DataContext, node1));
        var border2 = nodeBorders.First(b => ReferenceEquals(b.DataContext, node2));

        Assert.Contains("searchMatch", border1.Classes);
        Assert.Contains("activeMatch", border1.Classes);
        Assert.Contains("searchMatch", border2.Classes);
        Assert.DoesNotContain("activeMatch", border2.Classes);
    }

    [Fact]
    public void MainWindow_EscapeKey_CollapsesSidePanel()
    {
        EnsureApp();

        var vm = new MainViewModel();
        var window = new MainWindow
        {
            DataContext = vm
        };
        window.Show();

        // Open side panel
        var item = vm.ActivityBarItems[0];
        vm.ToggleActivityBarItem(item);
        Assert.True(vm.IsSidePanelOpen);

        // Press Esc -> side panel collapses
        window.RaiseEvent(new KeyEventArgs
        {
            RoutedEvent = InputElement.KeyDownEvent,
            Key = Key.Escape
        });

        Assert.False(vm.IsSidePanelOpen);
        Assert.Null(vm.ActiveItem);
    }

    [Fact]
    public void MainWindow_ActivityBarUi_RendersAndTogglesDrawer()
    {
        EnsureApp();

        var vm = new MainViewModel();
        var window = new MainWindow
        {
            DataContext = vm
        };
        window.Show();
        window.Measure(new Size(1000, 700));
        window.Arrange(new Rect(0, 0, 1000, 700));

        var activityBar = window.FindControl<Border>("ActivityBar");
        Assert.NotNull(activityBar);
        Assert.Equal(48.0, activityBar.Width);

        var drawer = window.FindControl<Border>("SidePanelDrawer");
        Assert.NotNull(drawer);
        Assert.False(drawer.IsVisible);

        // Click first item to open drawer
        var firstItem = vm.ActivityBarItems[0];
        firstItem.ToggleCommand.Execute(null);

        window.Measure(new Size(1000, 700));
        window.Arrange(new Rect(0, 0, 1000, 700));

        Assert.True(drawer.IsVisible);
        Assert.Equal(280.0, drawer.Width);

        // Close via CloseSidePanelCommand
        vm.CloseSidePanelCommand.Execute(null);
        Assert.False(drawer.IsVisible);
    }

    [Fact]
    public void SettingsViewModel_ReturnsAssemblyVersion_V5()
    {
        var vm = new MainViewModel();
        var settingsVm = new SettingsViewModel(vm);

        Assert.Equal("v5", settingsVm.AppVersion);
    }

    [Fact]
    public void MainWindow_PackageNode_RendersWithPackageClassAndVersionAndIcon()
    {
        EnsureApp();

        var vm = new MainViewModel();
        var projNode = new GraphNodeViewModel(new GraphNodeModel
        {
            Id = @"C:\Test\App.csproj",
            FullPath = @"C:\Test\App.csproj",
            ProjectName = "App",
            NodeType = DGVisualizer.Analyzer.DependencyNodeType.Project,
            X = 50,
            Y = 50,
            Width = 220,
            Height = 60
        });

        var pkgNode = new GraphNodeViewModel(new GraphNodeModel
        {
            Id = "nuget:Newtonsoft.Json",
            FullPath = "nuget:Newtonsoft.Json",
            ProjectName = "Newtonsoft.Json",
            NodeType = DGVisualizer.Analyzer.DependencyNodeType.Package,
            Version = "13.0.3",
            X = 50,
            Y = 150,
            Width = 220,
            Height = 60
        });

        vm.Nodes.Add(projNode);
        vm.Nodes.Add(pkgNode);

        Assert.Equal(1, vm.ProjectCount);
        Assert.Equal(1, vm.PackageCount);
        Assert.Equal("📦", projNode.Icon);
        Assert.Equal("🧩", pkgNode.Icon);

        var window = new MainWindow
        {
            DataContext = vm
        };
        window.Show();
        window.Measure(new Size(1000, 1000));
        window.Arrange(new Rect(0, 0, 1000, 1000));

        var borders = window.GetVisualDescendants()
            .OfType<Border>()
            .Where(b => b.DataContext is GraphNodeViewModel)
            .ToList();

        Assert.Equal(2, borders.Count);

        var projBorder = borders.First(b => ReferenceEquals(b.DataContext, projNode));
        var pkgBorder = borders.First(b => ReferenceEquals(b.DataContext, pkgNode));

        Assert.DoesNotContain("package", projBorder.Classes);
        Assert.Contains("package", pkgBorder.Classes);
    }

    [Fact]
    public void MainViewModel_ToggleShowPackages_RecomputesNodeCollection()
    {
        var vm = new MainViewModel();
        var pkg = new DGVisualizer.Analyzer.TreeUnit("nuget:Newtonsoft.Json", [], DGVisualizer.Analyzer.DependencyNodeType.Package, "13.0.3", "Newtonsoft.Json");
        var app = new DGVisualizer.Analyzer.TreeUnit(@"C:\Test\App.csproj", [pkg], DGVisualizer.Analyzer.DependencyNodeType.Project, null, "App");

        // Simulate loaded tree
        var graphData = GraphLayoutBuilder.BuildLayout([app], vm.ShowPackages, vm.HideSystemPackages);
        foreach (var node in graphData.Nodes)
        {
            vm.Nodes.Add(new GraphNodeViewModel(node));
        }

        Assert.Equal(1, vm.ProjectCount);
        Assert.Equal(1, vm.PackageCount);
        Assert.Equal(2, vm.Nodes.Count);

        // Turn off packages
        var filteredData = GraphLayoutBuilder.BuildLayout([app], includePackages: false);
        vm.Nodes.Clear();
        foreach (var node in filteredData.Nodes)
        {
            vm.Nodes.Add(new GraphNodeViewModel(node));
        }

        Assert.Equal(1, vm.ProjectCount);
        Assert.Equal(0, vm.PackageCount);
        Assert.Single(vm.Nodes);
    }
}
