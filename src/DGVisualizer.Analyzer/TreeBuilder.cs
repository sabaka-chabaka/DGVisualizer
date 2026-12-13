using Microsoft.Build.Evaluation;

namespace DGVisualizer.Analyzer;

public record TreeUnit(string Path, List<TreeUnit> Dependencies);

internal static class TreeBuilder
{
    internal static List<TreeUnit> BuildTree(IEnumerable<string> projectPaths)
    {
        var cache = new Dictionary<string, TreeUnit>(StringComparer.OrdinalIgnoreCase);
        
        using var projectCollection = new ProjectCollection();

        return projectPaths
            .Select(path => GetOrCreateNode(path, cache, projectCollection))
            .ToList();
    }

    private static TreeUnit GetOrCreateNode(
        string projectPath, 
        Dictionary<string, TreeUnit> cache, 
        ProjectCollection? projectCollection)
    {
        var fullPath = Path.GetFullPath(projectPath);

        if (cache.TryGetValue(fullPath, out var existingNode))
        {
            return existingNode;
        }

        var node = new TreeUnit(fullPath, []);
        cache[fullPath] = node;

        var isSBuild = Path.GetExtension(fullPath).Equals(SBuild.Manifests.Abstractions.SProject.Extension, StringComparison.OrdinalIgnoreCase);
        var dependencyPaths = isSBuild || projectCollection != null
            ? ProjectReader.GetProjectReferences(fullPath, projectCollection!)
            : [];

        foreach (var depPath in dependencyPaths)
        {
            node.Dependencies.Add(GetOrCreateNode(depPath, cache, projectCollection));
        }

        return node;
    }
}