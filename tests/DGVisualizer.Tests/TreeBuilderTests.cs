using DGVisualizer.Analyzer;

namespace DGVisualizer.Tests;

public class TreeBuilderTests
{
    [Fact]
    public void TreeUnit_PropertiesAndDeconstruction()
    {
        var dep = new TreeUnit("dep.csproj", []);
        var root = new TreeUnit("root.csproj", [dep]);

        Assert.Equal("root.csproj", root.Path);
        Assert.Single(root.Dependencies);
        Assert.Same(dep, root.Dependencies[0]);

        var (path, dependencies) = root;
        Assert.Equal("root.csproj", path);
        Assert.Equal([dep], dependencies);
    }

    [Fact]
    public void BuildTree_EmptyProjectList_ReturnsEmptyList()
    {
        var result = TreeBuilder.BuildTree([]);

        Assert.Empty(result);
    }

    [Fact]
    public void BuildTree_SingleProjectWithoutDependencies_ReturnsSingleNode()
    {
        using var tempDir = new TestDirectory();
        var proj = tempDir.CreateFile("Single/Single.csproj", """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net8.0</TargetFramework>
              </PropertyGroup>
            </Project>
            """);

        var tree = TreeBuilder.BuildTree([proj]);

        var node = Assert.Single(tree);
        Assert.Equal(Path.GetFullPath(proj), node.Path);
        Assert.Empty(node.Dependencies);
    }

    [Fact]
    public void BuildTree_LinearDependencyChain_BuildsCorrectTree()
    {
        using var tempDir = new TestDirectory();
        var c = tempDir.CreateFile("C/C.csproj", """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net8.0</TargetFramework>
              </PropertyGroup>
            </Project>
            """);

        var b = tempDir.CreateFile("B/B.csproj", """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net8.0</TargetFramework>
              </PropertyGroup>
              <ItemGroup>
                <ProjectReference Include="..\C\C.csproj" />
              </ItemGroup>
            </Project>
            """);

        var a = tempDir.CreateFile("A/A.csproj", """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net8.0</TargetFramework>
              </PropertyGroup>
              <ItemGroup>
                <ProjectReference Include="..\B\B.csproj" />
              </ItemGroup>
            </Project>
            """);

        var tree = TreeBuilder.BuildTree([a]);

        var aNode = Assert.Single(tree);
        Assert.Equal(Path.GetFullPath(a), aNode.Path);

        var bNode = Assert.Single(aNode.Dependencies);
        Assert.Equal(Path.GetFullPath(b), bNode.Path);

        var cNode = Assert.Single(bNode.Dependencies);
        Assert.Equal(Path.GetFullPath(c), cNode.Path);
        Assert.Empty(cNode.Dependencies);
    }

    [Fact]
    public void BuildTree_DiamondDependency_SharesCachedNodeInstance()
    {
        using var tempDir = new TestDirectory();
        var d = tempDir.CreateFile("D/D.csproj", """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net8.0</TargetFramework>
              </PropertyGroup>
            </Project>
            """);

        var b = tempDir.CreateFile("B/B.csproj", """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net8.0</TargetFramework>
              </PropertyGroup>
              <ItemGroup>
                <ProjectReference Include="..\D\D.csproj" />
              </ItemGroup>
            </Project>
            """);

        var c = tempDir.CreateFile("C/C.csproj", """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net8.0</TargetFramework>
              </PropertyGroup>
              <ItemGroup>
                <ProjectReference Include="..\D\D.csproj" />
              </ItemGroup>
            </Project>
            """);

        var a = tempDir.CreateFile("A/A.csproj", """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net8.0</TargetFramework>
              </PropertyGroup>
              <ItemGroup>
                <ProjectReference Include="..\B\B.csproj" />
                <ProjectReference Include="..\C\C.csproj" />
              </ItemGroup>
            </Project>
            """);

        var tree = TreeBuilder.BuildTree([a]);

        var aNode = Assert.Single(tree);
        Assert.Equal(2, aNode.Dependencies.Count);

        var bNode = aNode.Dependencies.First(n => n.Path == Path.GetFullPath(b));
        var cNode = aNode.Dependencies.First(n => n.Path == Path.GetFullPath(c));

        var dFromB = Assert.Single(bNode.Dependencies);
        var dFromC = Assert.Single(cNode.Dependencies);

        Assert.Equal(Path.GetFullPath(d), dFromB.Path);
        Assert.Same(dFromB, dFromC);
    }

    [Fact]
    public void BuildTree_MultipleRootsWithSharedDependency_SharesCachedNode()
    {
        using var tempDir = new TestDirectory();
        var shared = tempDir.CreateFile("Shared/Shared.csproj", """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net8.0</TargetFramework>
              </PropertyGroup>
            </Project>
            """);

        var root1 = tempDir.CreateFile("Root1/Root1.csproj", """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net8.0</TargetFramework>
              </PropertyGroup>
              <ItemGroup>
                <ProjectReference Include="..\Shared\Shared.csproj" />
              </ItemGroup>
            </Project>
            """);

        var root2 = tempDir.CreateFile("Root2/Root2.csproj", """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net8.0</TargetFramework>
              </PropertyGroup>
              <ItemGroup>
                <ProjectReference Include="..\Shared\Shared.csproj" />
              </ItemGroup>
            </Project>
            """);

        var tree = TreeBuilder.BuildTree([root1, root2]);

        Assert.Equal(2, tree.Count);
        var r1Node = tree.First(n => n.Path == Path.GetFullPath(root1));
        var r2Node = tree.First(n => n.Path == Path.GetFullPath(root2));

        var shared1 = Assert.Single(r1Node.Dependencies);
        var shared2 = Assert.Single(r2Node.Dependencies);

        Assert.Same(shared1, shared2);
    }

    [Fact]
    public void BuildTree_CircularDependency_HandlesCycleWithoutInfiniteLoop()
    {
        using var tempDir = new TestDirectory();
        var projA = tempDir.CreateFile("A/A.csproj", """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net8.0</TargetFramework>
              </PropertyGroup>
              <ItemGroup>
                <ProjectReference Include="..\B\B.csproj" />
              </ItemGroup>
            </Project>
            """);

        var projB = tempDir.CreateFile("B/B.csproj", """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net8.0</TargetFramework>
              </PropertyGroup>
              <ItemGroup>
                <ProjectReference Include="..\A\A.csproj" />
              </ItemGroup>
            </Project>
            """);

        var tree = TreeBuilder.BuildTree([projA]);

        var aNode = Assert.Single(tree);
        var bNode = Assert.Single(aNode.Dependencies);
        var aFromB = Assert.Single(bNode.Dependencies);

        Assert.Same(aNode, aFromB);
    }

    [Fact]
    public void BuildTree_CaseInsensitivePaths_SharesCachedNode()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        using var tempDir = new TestDirectory();
        var proj = tempDir.CreateFile("Proj/Proj.csproj", """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net8.0</TargetFramework>
              </PropertyGroup>
            </Project>
            """);

        var lowerPath = proj.ToLowerInvariant();
        var upperPath = proj.ToUpperInvariant();

        var tree = TreeBuilder.BuildTree([lowerPath, upperPath]);

        Assert.Equal(2, tree.Count);
        Assert.Same(tree[0], tree[1]);
    }

    [Fact]
    public void BuildTree_SBuildProjects_BuildsCorrectDependencies()
    {
        using var tempDir = new TestDirectory();
        var depProj = tempDir.CreateFile("dep/Dep.sbproj", """
            <Project>
            </Project>
            """);

        var mainProj = tempDir.CreateFile("main/Main.sbproj", """
            <Project>
              <References>
                <Reference Path="../dep/Dep.sbproj" />
              </References>
            </Project>
            """);

        var tree = TreeBuilder.BuildTree([mainProj]);

        var mainNode = Assert.Single(tree);
        Assert.Equal(Path.GetFullPath(mainProj), mainNode.Path);

        var depNode = Assert.Single(mainNode.Dependencies);
        Assert.Equal(Path.GetFullPath(depProj), depNode.Path);
        Assert.Empty(depNode.Dependencies);
    }

    [Fact]
    public void BuildTree_WithPackageReferences_BuildsPackageNodes()
    {
        using var tempDir = new TestDirectory();
        var proj = tempDir.CreateFile("App/App.csproj", """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net8.0</TargetFramework>
              </PropertyGroup>
              <ItemGroup>
                <PackageReference Include="Newtonsoft.Json" Version="13.0.3" />
              </ItemGroup>
            </Project>
            """);

        var tree = TreeBuilder.BuildTree([proj], includePackages: true);

        var projectNode = Assert.Single(tree);
        Assert.Equal(DependencyNodeType.Project, projectNode.Type);
        var pkgNode = Assert.Single(projectNode.Dependencies);
        Assert.Equal(DependencyNodeType.Package, pkgNode.Type);
        Assert.Equal("Newtonsoft.Json", pkgNode.DisplayName);
        Assert.Equal("13.0.3", pkgNode.Version);
        Assert.Equal("nuget:Newtonsoft.Json", pkgNode.Path);
        Assert.Empty(pkgNode.Dependencies);
    }

    [Fact]
    public void BuildTree_MultipleProjectsReferencingSamePackage_SharesPackageNodeInstance()
    {
        using var tempDir = new TestDirectory();
        var proj1 = tempDir.CreateFile("A/A.csproj", """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net8.0</TargetFramework>
              </PropertyGroup>
              <ItemGroup>
                <PackageReference Include="Serilog" Version="3.1.1" />
              </ItemGroup>
            </Project>
            """);

        var proj2 = tempDir.CreateFile("B/B.csproj", """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net8.0</TargetFramework>
              </PropertyGroup>
              <ItemGroup>
                <PackageReference Include="Serilog" Version="3.1.1" />
              </ItemGroup>
            </Project>
            """);

        var tree = TreeBuilder.BuildTree([proj1, proj2]);

        Assert.Equal(2, tree.Count);
        var pkg1 = Assert.Single(tree[0].Dependencies);
        var pkg2 = Assert.Single(tree[1].Dependencies);
        Assert.Same(pkg1, pkg2);
    }

    [Fact]
    public void BuildTree_IncludePackagesFalse_DoesNotIncludePackages()
    {
        using var tempDir = new TestDirectory();
        var proj = tempDir.CreateFile("App/App.csproj", """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net8.0</TargetFramework>
              </PropertyGroup>
              <ItemGroup>
                <PackageReference Include="Newtonsoft.Json" Version="13.0.3" />
              </ItemGroup>
            </Project>
            """);

        var tree = TreeBuilder.BuildTree([proj], includePackages: false);

        var projectNode = Assert.Single(tree);
        Assert.Empty(projectNode.Dependencies);
    }
}
