namespace DGVisualizer.Analyzer;

public static class Analyzer
{
    public static async Task<List<TreeUnit>> AnalyzeSolution(string path, CancellationToken ct = default, bool includePackages = true)
    {
        var projectPaths = await SolutionScanner.GetProjectsPathsAsync(path, ct);
        return TreeBuilder.BuildTree(projectPaths, includePackages);
    }
}