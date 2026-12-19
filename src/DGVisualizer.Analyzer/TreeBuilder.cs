using Microsoft.Build.Evaluation;

namespace DGVisualizer.Analyzer;

public record TreeUnit(
    string Path,
    List<TreeUnit> Dependencies,
    DependencyNodeType Type = DependencyNodeType.Project,
    string? Version = null,
    string? Name = null)
{
    public string? Version { get; set; } = Version;

    public void Deconstruct(out string path, out List<TreeUnit> dependencies)
    {
        path = Path;
        dependencies = Dependencies;
    }

    public string DisplayName => Name ?? (Type == DependencyNodeType.Package
        ? (Path.StartsWith("nuget:", StringComparison.OrdinalIgnoreCase) ? Path[6..] : Path)
        : System.IO.Path.GetFileNameWithoutExtension(Path));
}

internal static class TreeBuilder
{
    internal static List<TreeUnit> BuildTree(IEnumerable<string> projectPaths, bool includePackages = true)
    {
        var cache = new Dictionary<string, TreeUnit>(StringComparer.OrdinalIgnoreCase);
        
        using var projectCollection = new ProjectCollection();

        return projectPaths
            .Select(path => GetOrCreateNode(path, cache, projectCollection, includePackages))
            .ToList();
    }

    private static TreeUnit GetOrCreateNode(
        string projectPath, 
        Dictionary<string, TreeUnit> cache, 
        ProjectCollection? projectCollection,
        bool includePackages = true)
    {
        var fullPath = Path.GetFullPath(projectPath);

        if (cache.TryGetValue(fullPath, out var existingNode))
        {
            return existingNode;
        }

        var node = new TreeUnit(fullPath, [], DependencyNodeType.Project, null, Path.GetFileNameWithoutExtension(fullPath));
        cache[fullPath] = node;

        var isSBuild = Path.GetExtension(fullPath).Equals(SBuild.Manifests.Abstractions.SProject.Extension, StringComparison.OrdinalIgnoreCase);
        var dependencyPaths = isSBuild || projectCollection != null
            ? ProjectReader.GetProjectReferences(fullPath, projectCollection!)
            : [];

        foreach (var depPath in dependencyPaths)
        {
            node.Dependencies.Add(GetOrCreateNode(depPath, cache, projectCollection, includePackages));
        }

        if (includePackages && !isSBuild && projectCollection != null)
        {
            var packages = ProjectReader.GetPackageReferences(fullPath, projectCollection);
            foreach (var pkg in packages)
            {
                var packageKey = $"nuget:{pkg.Id}";
                if (!cache.TryGetValue(packageKey, out var packageNode))
                {
                    packageNode = new TreeUnit(
                        Path: packageKey,
                        Dependencies: [],
                        Type: DependencyNodeType.Package,
                        Version: pkg.Version,
                        Name: pkg.Id);
                    cache[packageKey] = packageNode;
                }
                else if (string.IsNullOrEmpty(packageNode.Version) && !string.IsNullOrEmpty(pkg.Version))
                {
                    packageNode.Version = pkg.Version;
                }
                else if (!string.IsNullOrEmpty(packageNode.Version) && !string.IsNullOrEmpty(pkg.Version) && !packageNode.Version.Contains(pkg.Version))
                {
                    packageNode.Version = $"{packageNode.Version}, {pkg.Version}";
                }

                node.Dependencies.Add(packageNode);
            }
        }

        return node;
    }
}