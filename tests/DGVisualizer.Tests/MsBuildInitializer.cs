using System.Runtime.CompilerServices;
using Microsoft.Build.Locator;

namespace DGVisualizer.Tests;

internal static class MsBuildInitializer
{
    [ModuleInitializer]
    internal static void Initialize()
    {
        if (!MSBuildLocator.IsRegistered)
        {
            MSBuildLocator.RegisterDefaults();
        }
    }
}
