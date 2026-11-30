# Analyzer Architecture

`DGVisualizer.Analyzer` is a dedicated library responsible for parsing .NET solutions and building an in-memory project dependency graph.

## Overview & Workflow

The analysis process is exposed through the static entry point `Analyzer.AnalyzeSolution(path, ct)`:

```
[ Solution File (.slnx / .sln) ]
               │
               ▼
       SolutionScanner
               │ Loads solution model & resolves project paths
               ▼
          TreeBuilder
               │ Iterates projects & caches nodes
               ▼
         ProjectReader (MSBuild evaluation)
               │ Extracts <ProjectReference> items
               ▼
    [ List<TreeUnit> Dependency Tree / Graph ]
```

## Core Components

- **`Analyzer` (`Analyzer.cs`)**
  - Public facade and entry point for callers (such as `DGVisualizer.UI`).
  - Coordinates the scan and build pipeline: loads the solution via `SolutionScanner`, extracts project paths, and delegates tree construction to `TreeBuilder`.

- **`SolutionScanner` (`SolutionScanner.cs`)**
  - Handles solution file loading using `Microsoft.VisualStudio.SolutionPersistence`.
  - Supports modern XML-based `.slnx` (`SolutionSerializers.SlnXml`) as well as traditional `.sln` (`SolutionSerializers.SlnFileV12`).
  - Resolves and normalizes relative project paths against the solution directory into absolute file paths.

- **`ProjectReader` (`ProjectReader.cs`)**
  - Evaluates individual `.csproj` files using MSBuild (`Microsoft.Build.Evaluation.ProjectCollection`).
  - Extracts all evaluated `<ProjectReference>` items and converts them to normalized absolute file paths.

- **`TreeBuilder` (`TreeBuilder.cs`)**
  - Constructs the recursive dependency graph represented by `TreeUnit(string Path, List<TreeUnit> Dependencies)`.
  - Uses an internal dictionary cache (`Dictionary<string, TreeUnit>`) keyed by full project path (case-insensitive) to prevent redundant project parsing and ensure shared references point to the same node instance.
