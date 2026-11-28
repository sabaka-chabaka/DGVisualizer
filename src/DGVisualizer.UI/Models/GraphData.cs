namespace DGVisualizer.UI.Models;

public sealed class GraphData
{
    public required IReadOnlyList<GraphNodeModel> Nodes { get; init; }
    public required IReadOnlyList<GraphEdgeModel> Edges { get; init; }
    public double TotalWidth { get; init; }
    public double TotalHeight { get; init; }
}
