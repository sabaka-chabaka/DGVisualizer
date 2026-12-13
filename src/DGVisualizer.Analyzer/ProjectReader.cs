using Microsoft.Build.Evaluation;
using SBuild.Manifests;
using SBuild.Manifests.Abstractions;

namespace DGVisualizer.Analyzer;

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