using Microsoft.VisualStudio.SolutionPersistence.Model;
using Microsoft.VisualStudio.SolutionPersistence.Serializer;

namespace DGVisualizer.Analyzer;

internal static class SolutionScanner
{
    internal static Task<SolutionModel> LoadSolutionAsync(string path, CancellationToken ct = default)
    {
        if (!File.Exists(path) || !Path.GetExtension(path).Equals(".slnx", StringComparison.OrdinalIgnoreCase))
        {
            throw new FileNotFoundException("Solution file not found or it's not slnx", path);
        }
        
        return SolutionSerializers.SlnXml.OpenAsync(path, ct);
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
}