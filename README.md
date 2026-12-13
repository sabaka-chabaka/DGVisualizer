# DGVisualizer 🕸️

> An interactive C# project dependency graph visualizer for modern Visual Studio / Rider solutions (`.slnx`), built with **Avalonia UI** and **MSAGL**.

[![.NET](https://img.shields.io/badge/.NET-11.0-blue.svg)](https://dotnet.microsoft.com/)
[![Avalonia UI](https://img.shields.io/badge/Avalonia-12-purple.svg)](https://avaloniaui.net/)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](LICENSE)
[![CI](https://github.com/sabaka-chabaka/DGVisualizer/actions/workflows/workflow.yml/badge.svg?branch=master)](https://github.com/sabaka-chabaka/DGVisualizer/actions/workflows/workflow.yml)
---

## 📸 Preview

![DGVisualizer Preview](docs/images/example.png)

---

## ✨ Features

- **Modern Solution & Manifest Support**: Parses Visual Studio / Rider solution structures (`.slnx`, `.sln`) and SBuild manifests (`.sbslnx`, `.sbproj`), extracting project-to-project dependencies asynchronously without blocking the UI thread.
- **Automatic Layered Layout**: Computes node positions using the Sugiyama layout algorithm provided by **Microsoft Automatic Graph Layout** (MSAGL).
- **Smooth Bezier Curves**: Elegant cubic S-curve splines with properly oriented directional arrowheads that attach seamlessly to node card borders.
- **Interactive Canvas (Pan & Zoom)**: Fluid zooming via mouse wheel and smooth canvas panning.
- **Direct Dependency Highlighting**: Hovering over or clicking a project card highlights its direct outgoing dependencies and target nodes while gently dimming irrelevant elements.
- **Free Drag-and-Drop for Nodes**: Rearrange nodes freely to untangle dense or complex graph regions — connecting Bezier curves and arrows recalculate dynamically in real time.

---

## 🛠️ Tech Stack

- **UI Framework:** [Avalonia UI 12](https://avaloniaui.net/) (Cross-platform XAML, Compiled Bindings `x:DataType`).
- **MVVM:** `CommunityToolkit.Mvvm` (Source Generators, reactive `ObservableProperty`).
- **Graph Layout Engine:** `AutomaticGraphLayout` (MSAGL — `LayeredLayout` with `SugiyamaLayoutSettings`).
- **Canvas Navigation:** `PanAndZoom` (`ZoomBorder`).
- **Project Evaluation:** `Microsoft.Build` (`ProjectRootElement`) + `Microsoft.Build.Locator`.

---

## 🚀 Quick Start

### Prerequisites
- [.NET SDK 11.0+](https://dotnet.microsoft.com/download)

## So you can install it in Releases or 👇

### Build and Run

1. **Clone the repository:**
   ```bash
   git clone https://github.com/sabaka-chabaka/DGVisualizer.git
   cd DGVisualizer
   ```

2. **Build the solution:**
   ```bash
   dotnet build
   ```

3. **Run the application:**
   ```bash
   dotnet run --project src/DGVisualizer.UI
   ```

4. **Run tests:**
   ```bash
   dotnet test
   ```

---

## 🎮 Usage

1. Click **"Open .slnx"** in the top toolbar.
2. Select a solution file (`.slnx`).
3. **Navigation and Controls:**
   - **Mouse Wheel**: Zoom in and zoom out.
   - **Left Mouse Drag on Background**: Pan the canvas.
   - **Hover over a Card**: Preview direct dependencies.
   - **Click a Card**: Pin the dependency highlight for the selected project.
   - **Drag a Card**: Move a node freely to any position on the canvas.

---

## 🏛️ Architecture

The solution is divided into modular components:

- **`DGVisualizer.Analyzer`** — Analysis library. Handles parsing of `.slnx`, `.sln`, and SBuild (`.sbslnx`, `.sbproj`) files, extracts project metadata using MSBuild and SBuild.Manifests APIs, and builds the `TreeUnit` dependency graph.
- **`DGVisualizer.UI`** — Avalonia UI desktop client. Contains graph layout services (`GraphLayoutBuilder`), Bezier and arrowhead geometry generation, MVVM view models, and rendering views.
- **`DGVisualizer.Tests`** — Unit and integration tests validating graph layout, dynamic edge geometry recalculation during drag-and-drop, and Avalonia container styling.

---

## 💡 Key Engineering Highlights

- **MSBuild Runtime Isolation:** Early registration via `MSBuildLocator.RegisterDefaults()` prior to loading any MSBuild types, along with `ExcludeAssets="runtime"` on `Microsoft.Build` packages to prevent runtime DLL version conflicts.
- **MSAGL to Avalonia Coordinate Transformation:** Inversion of MSAGL's Cartesian bottom-up $Y$-axis to Avalonia's screen top-down coordinate space (`Canvas.Top`), with appropriate surface normal adjustments.
- **High-Performance Drag-and-Drop:** Card repositioning triggers localized recalculation strictly for incident edges (`CalculateEdgeData`), bypassing expensive full MSAGL layout recomputations.

---

<p align="center">
  Part of <a href="https://github.com/sabaka-chabaka"><b>sabaka-chabaka's community</b></a> 🐾
</p>
