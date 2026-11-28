namespace DGVisualizer.UI.Models;

public sealed class GraphNodeModel
{
    public required string Id { get; init; }
    public required string FullPath { get; init; }
    public required string ProjectName { get; init; }
    public double X { get; set; }
    public double Y { get; set; }
    public double Width { get; init; }
    public double Height { get; init; }
    public bool IsInCycle { get; set; }
}
