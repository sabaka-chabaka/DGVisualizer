using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Headless;
using Avalonia.LogicalTree;
using Avalonia.VisualTree;
using DGVisualizer.UI;
using DGVisualizer.UI.Models;
using DGVisualizer.UI.ViewModels;
using DGVisualizer.UI.Views;

namespace DGVisualizer.Tests;

public class UiRenderingTests
{
    private static void EnsureApp()
    {
        if (Application.Current == null)
        {
            AppBuilder.Configure<App>()
                .UseHeadless(new AvaloniaHeadlessPlatformOptions())
                .SetupWithoutStarting();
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
}
