using Microsoft.Build.Evaluation;

namespace DGVisualizer.Analyzer;

internal static class ProjectReader
{
    internal static List<string> GetProjectReferences(string projectPath, ProjectCollection projectCollection)
    {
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
}