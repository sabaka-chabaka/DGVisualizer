namespace DGVisualizer.UI.Models;

public sealed class GraphEdgeModel
{
    public required string SourceId { get; init; }
    public required string TargetId { get; init; }
    public string PathData { get; set; } = string.Empty;
    public string ArrowData { get; set; } = string.Empty;
    public bool IsInCycle { get; set; }
}
