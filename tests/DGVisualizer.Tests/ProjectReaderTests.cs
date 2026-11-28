using DGVisualizer.Analyzer;
using Microsoft.Build.Evaluation;

namespace DGVisualizer.Tests;

public class ProjectReaderTests
{
    [Fact]
    public void GetProjectReferences_NoReferences_ReturnsEmptyList()
    {
        using var tempDir = new TestDirectory();
        var projPath = tempDir.CreateFile("NoRef/NoRef.csproj", """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net8.0</TargetFramework>
              </PropertyGroup>
            </Project>
            """);

        using var projectCollection = new ProjectCollection();
        var references = ProjectReader.GetProjectReferences(projPath, projectCollection);

        Assert.Empty(references);
    }

    [Fact]
    public void GetProjectReferences_SingleReference_ReturnsNormalizedFullPath()
    {
        using var tempDir = new TestDirectory();
        var depPath = tempDir.CreateFile("Core/Core.csproj", """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net8.0</TargetFramework>
              </PropertyGroup>
            </Project>
            """);

        var projPath = tempDir.CreateFile("App/App.csproj", """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net8.0</TargetFramework>
              </PropertyGroup>
              <ItemGroup>
                <ProjectReference Include="..\Core\Core.csproj" />
              </ItemGroup>
            </Project>
            """);

        using var projectCollection = new ProjectCollection();
        var references = ProjectReader.GetProjectReferences(projPath, projectCollection);

        var expectedDep = Path.GetFullPath(depPath);
        Assert.Single(references);
        Assert.Equal(expectedDep, references[0]);
    }

    [Fact]
    public void GetProjectReferences_MultipleReferencesWithDifferentSeparators_ReturnsNormalizedFullPaths()
    {
        using var tempDir = new TestDirectory();
        var lib1 = tempDir.CreateFile("Libs/Lib1/Lib1.csproj", """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net8.0</TargetFramework>
              </PropertyGroup>
            </Project>
            """);

        var lib2 = tempDir.CreateFile("Libs/Lib2/Lib2.csproj", """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net8.0</TargetFramework>
              </PropertyGroup>
            </Project>
            """);

        var mainProj = tempDir.CreateFile("Main/Main.csproj", """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net8.0</TargetFramework>
              </PropertyGroup>
              <ItemGroup>
                <ProjectReference Include="../Libs/Lib1/Lib1.csproj" />
                <ProjectReference Include="..\Libs\Lib2\Lib2.csproj" />
              </ItemGroup>
            </Project>
            """);

        using var projectCollection = new ProjectCollection();
        var references = ProjectReader.GetProjectReferences(mainProj, projectCollection);

        Assert.Equal(2, references.Count);
        Assert.Equal(Path.GetFullPath(lib1), references[0]);
        Assert.Equal(Path.GetFullPath(lib2), references[1]);
    }
}
