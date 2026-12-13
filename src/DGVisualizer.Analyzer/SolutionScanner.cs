using Microsoft.VisualStudio.SolutionPersistence.Model;
using Microsoft.VisualStudio.SolutionPersistence.Serializer;
using SBuild.Manifests;
using SBuild.Manifests.Abstractions;

namespace DGVisualizer.Analyzer;

internal static class SolutionScanner
{
    internal static Task<SolutionModel> LoadSolutionAsync(string path, CancellationToken ct = default)
    {
        if (!File.Exists(path))
        {
            throw new FileNotFoundException("Solution file not found or it's not slnx", path);
        }
        
        return Path.GetExtension(path).ToLowerInvariant() switch
        {
            ".slnx" => SolutionSerializers.SlnXml.OpenAsync(path, ct),
            ".sln" => SolutionSerializers.SlnFileV12.OpenAsync(path, ct),
            _ => throw new FileNotFoundException("Solution file not found or it's not sln", path)
        };
    }

    internal static List<string> GetProjectsPaths(SolutionModel solution, string solutionPath)
    {
        var solutionDir = Path.GetDirectoryName(Path.GetFullPath(solutionPath))!;

        return
        [
            .. solution.SolutionProjects.Select(p =>
            {
                var normalizedRelativePath = p.FilePath
                    .Replace('\\', Path.DirectorySeparatorChar)
                    .Replace('/', Path.DirectorySeparatorChar);

                return Path.GetFullPath(Path.Combine(solutionDir, normalizedRelativePath));
            })
        ];
    }

    internal static async Task<List<string>> GetProjectsPathsAsync(string path, CancellationToken ct = default)
    {
        if (!File.Exists(path))
        {
            throw new FileNotFoundException("Solution file not found", path);
        }

        var ext = Path.GetExtension(path).ToLowerInvariant();
        return ext switch
        {
            ".sbslnx" => XmlParser.LoadSolution(path).ResolveProjectFiles(),
            ".sbproj" => [Path.GetFullPath(path)],
            ".slnx" or ".sln" => GetProjectsPaths(await LoadSolutionAsync(path, ct), path),
            _ => throw new FileNotFoundException("Solution file not found or unsupported format", path)
        };
    }
}