using System.Globalization;
using System.Text;
using DGVisualizer.Analyzer;
using Microsoft.Msagl.Core.Geometry.Curves;
using Microsoft.Msagl.Core.Layout;
using Microsoft.Msagl.Layout.Layered;
using MsaglPoint = Microsoft.Msagl.Core.Geometry.Point;

namespace DGVisualizer.UI.Services;

public static class GraphLayoutBuilder
{
    private const double NodeWidth = 220;
    private const double NodeHeight = 60;
    private const double Padding = 50;

    public static Models.GraphData BuildLayout(
        List<TreeUnit> treeUnits, 
        bool includePackages = true,
        bool hideSystemPackages = false)
    {
        if (treeUnits == null || treeUnits.Count == 0)
        {
            return new Models.GraphData
            {
                Nodes = [],
                Edges = [],
                TotalWidth = 0,
                TotalHeight = 0
            };
        }

        var allUnits = new Dictionary<string, TreeUnit>(StringComparer.OrdinalIgnoreCase);
        void Traverse(TreeUnit unit)
        {
            if (!includePackages && unit.Type == DependencyNodeType.Package)
            {
                return;
            }

            if (hideSystemPackages && unit.Type == DependencyNodeType.Package && IsSystemPackage(unit))
            {
                return;
            }

            if (allUnits.TryAdd(unit.Path, unit))
            {
                foreach (var dep in unit.Dependencies)
                {
                    Traverse(dep);
                }
            }
        }

        foreach (var unit in treeUnits)
        {
            Traverse(unit);
        }

        var geometryGraph = new GeometryGraph();
        var msaglNodes = new Dictionary<string, Node>(StringComparer.OrdinalIgnoreCase);

        foreach (var (path, _) in allUnits)
        {
            var node = new Node(CurveFactory.CreateRectangle(NodeWidth, NodeHeight, new MsaglPoint(0, 0)), path);
            geometryGraph.Nodes.Add(node);
            msaglNodes[path] = node;
        }

        var msaglEdges = new List<(string Source, string Target, Edge Edge)>();
        foreach (var (sourcePath, unit) in allUnits)
        {
            var sourceNode = msaglNodes[sourcePath];
            foreach (var dep in unit.Dependencies)
            {
                if (!allUnits.ContainsKey(dep.Path))
                {
                    continue;
                }

                if (msaglNodes.TryGetValue(dep.Path, out var targetNode))
                {
                    var edge = new Edge(sourceNode, targetNode);
                    geometryGraph.Edges.Add(edge);
                    msaglEdges.Add((sourcePath, dep.Path, edge));
                }
            }
        }

        var settings = new SugiyamaLayoutSettings
        {
            NodeSeparation = 40,
            LayerSeparation = 60,
        };
        settings.EdgeRoutingSettings.EdgeRoutingMode = Microsoft.Msagl.Core.Routing.EdgeRoutingMode.Spline;

        var layout = new LayeredLayout(geometryGraph, settings);
        layout.Run();

        var router = new Microsoft.Msagl.Routing.SplineRouter(geometryGraph, settings.EdgeRoutingSettings);
        router.Run();

        var minX = geometryGraph.BoundingBox.Left;
        var maxY = geometryGraph.BoundingBox.Top;
        var bboxWidth = geometryGraph.BoundingBox.Width;
        var bboxHeight = geometryGraph.BoundingBox.Height;

        double TransformX(double msaglX) => msaglX - minX + Padding;
        double TransformY(double msaglY) => maxY - msaglY + Padding;

        var (cycleNodes, cycleEdges) = DetectCycles(allUnits);

        var resultNodes = new List<Models.GraphNodeModel>();
        foreach (var (path, unit) in allUnits)
        {
            var node = msaglNodes[path];
            var center = node.Center;
            var x = TransformX(center.X) - NodeWidth / 2.0;
            var y = TransformY(center.Y) - NodeHeight / 2.0;
            var projectName = unit.DisplayName;

            resultNodes.Add(new Models.GraphNodeModel
            {
                Id = path,
                FullPath = path,
                ProjectName = projectName,
                NodeType = unit.Type,
                Version = unit.Version,
                X = x,
                Y = y,
                Width = NodeWidth,
                Height = NodeHeight,
                IsInCycle = cycleNodes.Contains(path)
            });
        }

        var nodeDict = resultNodes.ToDictionary(n => n.Id, StringComparer.OrdinalIgnoreCase);

        var resultEdges = new List<Models.GraphEdgeModel>();
        foreach (var (source, target, edge) in msaglEdges)
        {
            var sourceModel = nodeDict[source];
            var targetModel = nodeDict[target];

            var (pathData, arrowData) = GenerateEdgeData(edge, sourceModel, targetModel, TransformX, TransformY);

            resultEdges.Add(new Models.GraphEdgeModel
            {
                SourceId = source,
                TargetId = target,
                PathData = pathData,
                ArrowData = arrowData,
                IsInCycle = cycleEdges.Contains((source, target))
            });
        }

        return new Models.GraphData
        {
            Nodes = resultNodes,
            Edges = resultEdges,
            TotalWidth = bboxWidth + Padding * 2,
            TotalHeight = bboxHeight + Padding * 2
        };
    }

    public static (HashSet<string> cycleNodes, HashSet<(string Source, string Target)> cycleEdges) DetectCycles(
        IReadOnlyDictionary<string, TreeUnit> allUnits)
    {
        var cycleNodes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var cycleEdges = new HashSet<(string Source, string Target)>();

        var visited = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase); // 0 = unvisited, 1 = visiting, 2 = visited
        var recursionStack = new List<string>();

        void Dfs(string current)
        {
            visited[current] = 1;
            recursionStack.Add(current);

            if (allUnits.TryGetValue(current, out var unit))
            {
                foreach (var dep in unit.Dependencies)
                {
                    var depPath = dep.Path;
                    if (!visited.TryGetValue(depPath, out var state) || state == 0)
                    {
                        Dfs(depPath);
                    }
                    else if (state == 1)
                    {
                        // Found a cycle from current to depPath
                        var cycleStartIndex = recursionStack.FindIndex(p => string.Equals(p, depPath, StringComparison.OrdinalIgnoreCase));
                        if (cycleStartIndex >= 0)
                        {
                            for (var i = cycleStartIndex; i < recursionStack.Count; i++)
                            {
                                cycleNodes.Add(recursionStack[i]);
                                var next = (i + 1 < recursionStack.Count) ? recursionStack[i + 1] : depPath;
                                cycleEdges.Add((recursionStack[i], next));
                            }
                        }
                    }
                }
            }

            recursionStack.RemoveAt(recursionStack.Count - 1);
            visited[current] = 2;
        }

        foreach (var path in allUnits.Keys)
        {
            if (!visited.TryGetValue(path, out var state) || state == 0)
            {
                Dfs(path);
            }
        }

        return (cycleNodes, cycleEdges);
    }

    public static (string pathData, string arrowData) CalculateEdgeData(
        Models.GraphNodeModel sourceNode,
        Models.GraphNodeModel targetNode)
    {
        var (startX, startY, exitDx, exitDy) = GetBestConnectionPoint(sourceNode, targetNode, isSource: true);
        var (endX, endY, entryDx, entryDy) = GetBestConnectionPoint(targetNode, sourceNode, isSource: false);

        return BuildBezierAndArrow(startX, startY, exitDx, exitDy, endX, endY, entryDx, entryDy);
    }

    private static (double x, double y, double dx, double dy) GetBestConnectionPoint(
        Models.GraphNodeModel current,
        Models.GraphNodeModel other,
        bool isSource)
    {
        var currentCenterX = current.X + current.Width / 2.0;
        var currentCenterY = current.Y + current.Height / 2.0;
        var otherCenterX = other.X + other.Width / 2.0;
        var otherCenterY = other.Y + other.Height / 2.0;

        var deltaX = otherCenterX - currentCenterX;
        var deltaY = otherCenterY - currentCenterY;

        if (Math.Abs(deltaY) >= Math.Abs(deltaX))
        {
            if (deltaY > 0)
            {
                // other is below current
                return isSource
                    ? (currentCenterX, current.Y + current.Height, 0, 1)   // exits bottom of source, heading down
                    : (currentCenterX, current.Y + current.Height, 0, -1); // enters bottom of target, heading up
            }
            else
            {
                // other is above current
                return isSource
                    ? (currentCenterX, current.Y, 0, -1)                  // exits top of source, heading up
                    : (currentCenterX, current.Y, 0, 1);                  // enters top of target, heading down
            }
        }
        else
        {
            if (deltaX > 0)
            {
                // other is right of current
                return isSource
                    ? (current.X + current.Width, currentCenterY, 1, 0)   // exits right of source, heading right
                    : (current.X + current.Width, currentCenterY, -1, 0); // enters right of target, heading left
            }
            else
            {
                // other is left of current
                return isSource
                    ? (current.X, currentCenterY, -1, 0)                  // exits left of source, heading left
                    : (current.X, currentCenterY, 1, 0);                  // enters left of target, heading right
            }
        }
    }

    private static (string pathData, string arrowData) BuildBezierAndArrow(
        double startX,
        double startY,
        double exitDx,
        double exitDy,
        double endX,
        double endY,
        double entryDx,
        double entryDy)
    {
        var deltaX = endX - startX;
        var deltaY = endY - startY;
        var distance = Math.Sqrt(deltaX * deltaX + deltaY * deltaY);

        var curvature = Math.Max(25.0, Math.Min(150.0, distance * 0.4));
        if (exitDx == 0 && entryDx == 0 && Math.Sign(exitDy) == Math.Sign(deltaY))
        {
            curvature = Math.Max(25.0, Math.Abs(deltaY) * 0.5);
        }

        var cp1X = startX + exitDx * curvature;
        var cp1Y = startY + exitDy * curvature;

        var cp2X = endX - entryDx * curvature;
        var cp2Y = endY - entryDy * curvature;

        var pathData = string.Create(CultureInfo.InvariantCulture,
            $"M {startX:F2},{startY:F2} C {cp1X:F2},{cp1Y:F2} {cp2X:F2},{cp2Y:F2} {endX:F2},{endY:F2}");

        var tipX = endX;
        var tipY = endY;

        var ux = entryDx;
        var uy = entryDy;

        var nx = -uy;
        var ny = ux;

        const double arrowLength = 9.0;
        const double arrowHalfWidth = 5.0;

        var baseCenterX = tipX - ux * arrowLength;
        var baseCenterY = tipY - uy * arrowLength;

        var pLeftX = baseCenterX + nx * arrowHalfWidth;
        var pLeftY = baseCenterY + ny * arrowHalfWidth;

        var pRightX = baseCenterX - nx * arrowHalfWidth;
        var pRightY = baseCenterY - ny * arrowHalfWidth;

        var arrowData = string.Create(CultureInfo.InvariantCulture,
            $"M {tipX:F2},{tipY:F2} L {pLeftX:F2},{pLeftY:F2} L {pRightX:F2},{pRightY:F2} Z");

        return (pathData, arrowData);
    }

    private static (string pathData, string arrowData) GenerateEdgeData(
        Edge edge,
        Models.GraphNodeModel sourceNode,
        Models.GraphNodeModel targetNode,
        Func<double, double> transformX,
        Func<double, double> transformY)
    {
        if (edge.Curve == null)
            return (string.Empty, string.Empty);

        var startX = transformX(edge.Curve.Start.X);
        var startY = transformY(edge.Curve.Start.Y);
        var endX = transformX(edge.Curve.End.X);
        var endY = transformY(edge.Curve.End.Y);

        var (exitDx, exitDy) = GetExitDirection(startX, startY, sourceNode);
        var (entryDx, entryDy) = GetEntryDirection(endX, endY, targetNode);

        return BuildBezierAndArrow(startX, startY, exitDx, exitDy, endX, endY, entryDx, entryDy);
    }

    private static (double dx, double dy) GetExitDirection(double x, double y, Models.GraphNodeModel node)
    {
        var dLeft = Math.Abs(x - node.X);
        var dRight = Math.Abs(x - (node.X + node.Width));
        var dTop = Math.Abs(y - node.Y);
        var dBottom = Math.Abs(y - (node.Y + node.Height));

        var minD = Math.Min(Math.Min(dLeft, dRight), Math.Min(dTop, dBottom));

        if (Math.Abs(minD - dBottom) < 0.001) return (0, 1);
        if (Math.Abs(minD - dRight) < 0.001) return (1, 0);
        if (Math.Abs(minD - dLeft) < 0.001) return (-1, 0);
        return (0, -1);
    }

    private static (double dx, double dy) GetEntryDirection(double x, double y, Models.GraphNodeModel node)
    {
        var dLeft = Math.Abs(x - node.X);
        var dRight = Math.Abs(x - (node.X + node.Width));
        var dTop = Math.Abs(y - node.Y);
        var dBottom = Math.Abs(y - (node.Y + node.Height));

        var minD = Math.Min(Math.Min(dLeft, dRight), Math.Min(dTop, dBottom));

        if (Math.Abs(minD - dTop) < 0.001) return (0, 1);
        if (Math.Abs(minD - dLeft) < 0.001) return (1, 0);
        if (Math.Abs(minD - dRight) < 0.001) return (-1, 0);
        return (0, -1);
    }

    public static bool IsSystemPackage(TreeUnit unit)
    {
        var name = unit.DisplayName;
        return name.StartsWith("System.", StringComparison.OrdinalIgnoreCase)
            || name.StartsWith("Microsoft.", StringComparison.OrdinalIgnoreCase)
            || name.StartsWith("runtime.", StringComparison.OrdinalIgnoreCase)
            || name.StartsWith("NETStandard.", StringComparison.OrdinalIgnoreCase);
    }
}
