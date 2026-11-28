namespace DGVisualizer.Tests;

public class AnalyzerTests
{
    [Fact]
    public async Task AnalyzeSolution_ValidSolution_ReturnsExpectedDependencyTree()
    {
        using var tempDir = new TestDirectory();
        var coreProj = tempDir.CreateFile("Core/Core.csproj", """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net8.0</TargetFramework>
              </PropertyGroup>
            </Project>
            """);

        var appProj = tempDir.CreateFile("App/App.csproj", """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net8.0</TargetFramework>
              </PropertyGroup>
              <ItemGroup>
                <ProjectReference Include="..\Core\Core.csproj" />
              </ItemGroup>
            </Project>
            """);

        var slnxPath = tempDir.CreateFile("Test.slnx", """
            <Solution>
              <Project Path="App/App.csproj" />
              <Project Path="Core/Core.csproj" />
            </Solution>
            """);

        var tree = await Analyzer.Analyzer.AnalyzeSolution(slnxPath, TestContext.Current.CancellationToken);

        Assert.Equal(2, tree.Count);

        var appNode = Assert.Single(tree, n => n.Path == Path.GetFullPath(appProj));
        var coreNode = Assert.Single(tree, n => n.Path == Path.GetFullPath(coreProj));

        var appDependency = Assert.Single(appNode.Dependencies);
        Assert.Same(coreNode, appDependency);
        Assert.Empty(coreNode.Dependencies);
    }

    [Fact]
    public async Task AnalyzeSolution_NonExistentSolution_ThrowsFileNotFoundException()
    {
        var nonExistentPath = Path.Combine(Path.GetTempPath(), $"NonExistent_{Guid.NewGuid():N}.slnx");

        await Assert.ThrowsAsync<FileNotFoundException>(() =>
            Analyzer.Analyzer.AnalyzeSolution(nonExistentPath, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task AnalyzeSolution_InvalidExtension_ThrowsFileNotFoundException()
    {
        using var tempDir = new TestDirectory();
        var slnPath = tempDir.CreateFile("Solution.sln", "<Solution />");

        await Assert.ThrowsAsync<FileNotFoundException>(() =>
            Analyzer.Analyzer.AnalyzeSolution(slnPath, TestContext.Current.CancellationToken));
    }


    [Fact]
    public async Task AnalyzeSolution_EmptySolution_ReturnsEmptyTree()
    {
        using var tempDir = new TestDirectory();
        var slnxPath = tempDir.CreateFile("Empty.slnx", "<Solution></Solution>");

        var tree = await Analyzer.Analyzer.AnalyzeSolution(slnxPath, TestContext.Current.CancellationToken);

        Assert.Empty(tree);
    }
}
