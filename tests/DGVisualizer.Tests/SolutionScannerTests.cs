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
    public async Task LoadSolutionAsync_ValidSln_ReturnsSolution()
    {
        using var tempDir = new TestDirectory();
        var slnPath = tempDir.CreateFile("Test.sln", """
                                                     Microsoft Visual Studio Solution File, Format Version 12.00
                                                     # Visual Studio Version 17
                                                     VisualStudioVersion = 17.10.35027.167
                                                     MinimumVisualStudioVersion = 10.0.40219.1
                                                     Project("{FAE04EC0-301F-11D3-BF4B-00C04F79EFBC}") = "MyApp", "MyApp\MyApp.csproj", "{8BC9CEB8-8B4A-11D0-8D11-00A0C91BC942}"
                                                     EndProject
                                                     Project("{FAE04EC0-301F-11D3-BF4B-00C04F79EFBC}") = "MyApp.Tests", "MyApp.Tests\MyApp.Tests.csproj", "{2150E333-8FDC-42A3-9474-1A3956D46DE8}"
                                                     EndProject
                                                     Global
                                                     	GlobalSection(SolutionConfigurationPlatforms) = preSolution
                                                     		Debug|Any CPU = Debug|Any CPU
                                                     		Release|Any CPU = Release|Any CPU
                                                     	EndGlobalSection
                                                     	GlobalSection(ProjectConfigurationPlatforms) = postSolution
                                                     		{8BC9CEB8-8B4A-11D0-8D11-00A0C91BC942}.Debug|Any CPU.ActiveCfg = Debug|Any CPU
                                                     		{8BC9CEB8-8B4A-11D0-8D11-00A0C91BC942}.Debug|Any CPU.Build.0 = Debug|Any CPU
                                                     		{8BC9CEB8-8B4A-11D0-8D11-00A0C91BC942}.Release|Any CPU.ActiveCfg = Release|Any CPU
                                                     		{8BC9CEB8-8B4A-11D0-8D11-00A0C91BC942}.Release|Any CPU.Build.0 = Release|Any CPU
                                                     		{2150E333-8FDC-42A3-9474-1A3956D46DE8}.Debug|Any CPU.ActiveCfg = Debug|Any CPU
                                                     		{2150E333-8FDC-42A3-9474-1A3956D46DE8}.Debug|Any CPU.Build.0 = Debug|Any CPU
                                                     		{2150E333-8FDC-42A3-9474-1A3956D46DE8}.Release|Any CPU.ActiveCfg = Release|Any CPU
                                                     		{2150E333-8FDC-42A3-9474-1A3956D46DE8}.Release|Any CPU.Build.0 = Release|Any CPU
                                                     	EndGlobalSection
                                                     	GlobalSection(SolutionProperties) = preSolution
                                                     		HideSolutionNode = FALSE
                                                     	EndGlobalSection
                                                     	GlobalSection(ExtensibilityGlobals) = postSolution
                                                     		SolutionGuid = {E412F911-3C4A-4B89-9D1A-7C8B1E2F3A4D}
                                                     	EndGlobalSection
                                                     EndGlobal
                                                     
                                                     """);
        
        var solution = await SolutionScanner.LoadSolutionAsync(slnPath, TestContext.Current.CancellationToken);
        
        Assert.NotNull(solution);
        Assert.Equal(2, solution.SolutionProjects.Count);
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
    [InlineData("Test.txt")]
    [InlineData("Test.xml")]
    [InlineData("Test")]
    public async Task LoadSolutionAsync_InvalidExtension_ThrowsFileNotFoundException(string fileName)
    {
        using var tempDir = new TestDirectory();
        var filePath = tempDir.CreateFile(fileName, "<Solution />");

        var exception = await Assert.ThrowsAsync<FileNotFoundException>(() =>
            SolutionScanner.LoadSolutionAsync(filePath, TestContext.Current.CancellationToken));

        Assert.Contains("Solution file not found or it's not sln", exception.Message);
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

    [Fact]
    public async Task GetProjectsPathsAsync_ValidSbslnx_ReturnsProjectPaths()
    {
        using var tempDir = new TestDirectory();
        var proj1 = tempDir.CreateFile("src/App/App.sbproj", """
            <Project>
            </Project>
            """);
        var proj2 = tempDir.CreateFile("src/Lib/Lib.sbproj", """
            <Project>
            </Project>
            """);
        var sbslnx = tempDir.CreateFile("MySolution.sbslnx", """
            <Solution>
              <Project Path="src/App/App.sbproj" />
              <Project Path="src/Lib" />
            </Solution>
            """);

        var projectPaths = await SolutionScanner.GetProjectsPathsAsync(sbslnx, TestContext.Current.CancellationToken);

        Assert.Equal(2, projectPaths.Count);
        Assert.Contains(Path.GetFullPath(proj1), projectPaths);
        Assert.Contains(Path.GetFullPath(proj2), projectPaths);
    }

    [Fact]
    public async Task GetProjectsPathsAsync_SingleSbproj_ReturnsProjectPath()
    {
        using var tempDir = new TestDirectory();
        var proj = tempDir.CreateFile("App.sbproj", """
            <Project>
            </Project>
            """);

        var projectPaths = await SolutionScanner.GetProjectsPathsAsync(proj, TestContext.Current.CancellationToken);

        var single = Assert.Single(projectPaths);
        Assert.Equal(Path.GetFullPath(proj), single);
    }
}