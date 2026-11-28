using DGVisualizer.Analyzer;

namespace DGVisualizer.Tests;

public class SolutionScannerTests
{
    [Fact]
    public async Task LoadSolutionAsync_ValidSlnx_ReturnsSolution()
    {
        using var tempDir = new TestDirectory();
        var slnxPath = tempDir.CreateFile("Test.slnx", """
            <Solution>
              <Project Path="DGVisualizer.Analyzer/DGVisualizer.Analyzer.csproj" />
            </Solution>
            """);

        var solution = await SolutionScanner.LoadSolutionAsync(slnxPath, TestContext.Current.CancellationToken);

        Assert.NotNull(solution);
        Assert.Single(solution.SolutionProjects);
    }

    [Fact]
    public async Task LoadSolutionAsync_NonExistentFile_ThrowsFileNotFoundException()
    {
        var nonExistentPath = Path.Combine(Path.GetTempPath(), $"NonExistent_{Guid.NewGuid():N}.slnx");

        var exception = await Assert.ThrowsAsync<FileNotFoundException>(() =>
            SolutionScanner.LoadSolutionAsync(nonExistentPath, TestContext.Current.CancellationToken));

        Assert.Contains("Solution file not found or it's not slnx", exception.Message);
        Assert.Equal(nonExistentPath, exception.FileName);
    }

    [Theory]
    [InlineData("Test.sln")]
    [InlineData("Test.txt")]
    [InlineData("Test.xml")]
    [InlineData("Test")]
    public async Task LoadSolutionAsync_InvalidExtension_ThrowsFileNotFoundException(string fileName)
    {
        using var tempDir = new TestDirectory();
        var filePath = tempDir.CreateFile(fileName, "<Solution />");

        var exception = await Assert.ThrowsAsync<FileNotFoundException>(() =>
            SolutionScanner.LoadSolutionAsync(filePath, TestContext.Current.CancellationToken));

        Assert.Contains("Solution file not found or it's not slnx", exception.Message);
        Assert.Equal(filePath, exception.FileName);
    }

    [Fact]
    public async Task LoadSolutionAsync_ExtensionCaseInsensitive_ReturnsSolution()
    {
        using var tempDir = new TestDirectory();
        var slnxPath = tempDir.CreateFile("Test.SLNX", """
            <Solution>
              <Project Path="App/App.csproj" />
            </Solution>
            """);

        var solution = await SolutionScanner.LoadSolutionAsync(slnxPath, TestContext.Current.CancellationToken);

        Assert.NotNull(solution);
        Assert.Single(solution.SolutionProjects);
    }


    [Fact]
    public async Task GetProjectsPaths_EmptySolution_ReturnsEmptyList()
    {
        using var tempDir = new TestDirectory();
        var slnxPath = tempDir.CreateFile("Empty.slnx", "<Solution></Solution>");

        var solution = await SolutionScanner.LoadSolutionAsync(slnxPath, TestContext.Current.CancellationToken);
        var projectPaths = SolutionScanner.GetProjectsPaths(solution, slnxPath);

        Assert.Empty(projectPaths);
    }

    [Fact]
    public async Task GetProjectsPaths_ResolvesAndNormalizesPaths()
    {
        using var tempDir = new TestDirectory();
        var slnxPath = tempDir.CreateFile("solution/Main.slnx", """
            <Solution>
              <Project Path="App/App.csproj" />
              <Project Path="..\Lib\Lib.csproj" />
            </Solution>
            """);

        var solution = await SolutionScanner.LoadSolutionAsync(slnxPath, TestContext.Current.CancellationToken);
        var projectPaths = SolutionScanner.GetProjectsPaths(solution, slnxPath);

        var expectedApp = Path.GetFullPath(Path.Combine(tempDir.Path, "solution", "App", "App.csproj"));
        var expectedLib = Path.GetFullPath(Path.Combine(tempDir.Path, "Lib", "Lib.csproj"));

        Assert.Equal(2, projectPaths.Count);
        Assert.Contains(expectedApp, projectPaths);
        Assert.Contains(expectedLib, projectPaths);
    }
}