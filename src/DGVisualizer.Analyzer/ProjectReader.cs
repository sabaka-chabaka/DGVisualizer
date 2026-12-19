using Microsoft.Build.Evaluation;
using SBuild.Manifests;
using SBuild.Manifests.Abstractions;

namespace DGVisualizer.Analyzer;

internal record PackageReferenceInfo(string Id, string? Version);

internal static class ProjectReader
{
    internal static List<string> GetProjectReferences(string projectPath, ProjectCollection projectCollection)
    {
        var ext = Path.GetExtension(projectPath);
        if (ext.Equals(SProject.Extension, StringComparison.OrdinalIgnoreCase))
        {
            return GetSBuildProjectReferences(projectPath);
        }

        var project = projectCollection.LoadProject(projectPath);
        var projectDir = Path.GetDirectoryName(Path.GetFullPath(projectPath))!;

        return
        [
            .. project.GetItems("ProjectReference")
                .Select(item =>
                {
                    var includePath = item.EvaluatedInclude
                        .Replace('\\', Path.DirectorySeparatorChar)
                        .Replace('/', Path.DirectorySeparatorChar);

                    return Path.GetFullPath(Path.Combine(projectDir, includePath));
                })
        ];
    }

    internal static List<PackageReferenceInfo> GetPackageReferences(string projectPath, ProjectCollection projectCollection)
    {
        var ext = Path.GetExtension(projectPath);
        if (ext.Equals(SProject.Extension, StringComparison.OrdinalIgnoreCase))
        {
            return [];
        }

        var project = projectCollection.LoadProject(projectPath);
        return GetPackageReferences(project);
    }

    internal static List<PackageReferenceInfo> GetPackageReferences(Project project)
    {
        return project.GetItems("PackageReference")
            .Select(item =>
            {
                var id = item.EvaluatedInclude?.Trim();
                if (string.IsNullOrWhiteSpace(id))
                    return null;

                var version = item.GetMetadataValue("Version");
                if (string.IsNullOrWhiteSpace(version))
                {
                    version = item.GetMetadataValue("VersionOverride");
                }

                return new PackageReferenceInfo(id, string.IsNullOrWhiteSpace(version) ? null : version.Trim());
            })
            .Where(p => p != null)
            .Select(p => p!)
            .GroupBy(p => p.Id, StringComparer.OrdinalIgnoreCase)
            .Select(g => g.FirstOrDefault(p => !string.IsNullOrEmpty(p.Version)) ?? g.First())
            .ToList();
    }

    private static List<string> GetSBuildProjectReferences(string projectPath)
    {
        var project = XmlParser.LoadProject(projectPath);
        var references = new List<string>();

        foreach (var reference in project.References)
        {
            var resolved = project.ResolvePath(reference);
            if (File.Exists(resolved))
            {
                if (Path.GetExtension(resolved).Equals(SProject.Extension, StringComparison.OrdinalIgnoreCase))
                {
                    references.Add(resolved);
                }
            }
            else if (Directory.Exists(resolved))
            {
                var resolvedProj = ManifestLocator.ResolveProjectFile(resolved);
                references.Add(resolvedProj);
            }
        }

        return references;
    }
}