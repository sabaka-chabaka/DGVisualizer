using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Configs;
using BenchmarkDotNet.Jobs;
using BenchmarkDotNet.Running;
using BenchmarkDotNet.Toolchains.InProcess.NoEmit;
using DGVisualizer.Analyzer;
using Microsoft.Build.Locator;

MSBuildLocator.RegisterDefaults();

var config = ManualConfig.Create(DefaultConfig.Instance)
    .AddJob(Job.ShortRun
        .WithToolchain(InProcessNoEmitToolchain.Instance)
        .WithId("Net11-InProcess"));

BenchmarkSwitcher.FromAssembly(typeof(SolutionGraphBenchmarks).Assembly).Run(args, config);

[MemoryDiagnoser]
public class SolutionGraphBenchmarks
{
    private string _tempDir = null!;
    private string _slnxPath = null!;

    [Params(10, 50)]
    public int ProjectCount { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"dgv_bench_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempDir);

        var projectRelativePaths = new List<string>(ProjectCount);

        for (var i = 0; i < ProjectCount; i++)
        {
            var projDir = Path.Combine(_tempDir, $"Proj_{i:D3}");
            Directory.CreateDirectory(projDir);
            var csprojPath = Path.Combine(projDir, $"Proj_{i:D3}.csproj");

            var refs = new List<string>();
            if (i > 0)
            {
                refs.Add($@"    <ProjectReference Include=""..\Proj_{i - 1:D3}\Proj_{i - 1:D3}.csproj"" />");
            }
            if (i > 3)
            {
                refs.Add($@"    <ProjectReference Include=""..\Proj_{i - 4:D3}\Proj_{i - 4:D3}.csproj"" />");
            }

            var csprojContent = $"""
                <Project Sdk="Microsoft.NET.Sdk">
                  <PropertyGroup>
                    <TargetFramework>net11.0</TargetFramework>
                  </PropertyGroup>
                  <ItemGroup>
                {string.Join(Environment.NewLine, refs)}
                  </ItemGroup>
                </Project>
                """;

            File.WriteAllText(csprojPath, csprojContent);
            projectRelativePaths.Add($"Proj_{i:D3}/Proj_{i:D3}.csproj");
        }

        _slnxPath = Path.Combine(_tempDir, "BenchmarkSolution.slnx");
        var slnxItems = string.Join(
            Environment.NewLine,
            projectRelativePaths.Select(p => $@"  <Project Path=""{p}"" />"));

        var slnxContent = $"""
            <Solution>
            {slnxItems}
            </Solution>
            """;

        File.WriteAllText(_slnxPath, slnxContent);
    }

    [GlobalCleanup]
    public void Cleanup()
    {
        if (Directory.Exists(_tempDir))
        {
            Directory.Delete(_tempDir, recursive: true);
        }
    }

    [Benchmark]
    public async Task ScanAndBuildGraph()
    {
        var projects = await SolutionScanner.LoadSolutionAsync(_slnxPath);
        _ = TreeBuilder.BuildTree(SolutionScanner.GetProjectsPaths(projects, _slnxPath));
        await Task.CompletedTask;
    }
}