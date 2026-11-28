namespace DGVisualizer.Analyzer;

public static class Analyzer
{
    public static async Task<List<TreeUnit>> AnalyzeSolution(string path, CancellationToken ct)
    {
        var solution = await SolutionScanner.LoadSolutionAsync(path, ct);
        var projectPaths = SolutionScanner.GetProjectsPaths(solution, path);
        
        return TreeBuilder.BuildTree(projectPaths);
    }
}