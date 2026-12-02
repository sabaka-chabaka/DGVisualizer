# Graph Analysis Errors and Cycles

This document describes how DGVisualizer handles dependency issues, specifically circular dependencies (cycles) within .NET solutions.

---

## Circular Dependencies

### What is a Circular Dependency?
A circular dependency occurs when a project directly or indirectly depends on itself through a chain of project references. For instance:
- `ProjectA` references `ProjectB`
- `ProjectB` references `ProjectC`
- `ProjectC` references `ProjectA`

In .NET and MSBuild, circular project references cause compilation issues, broken build order resolution, and infinite evaluation loops.

---

## Detection Algorithm

DGVisualizer uses a Depth-First Search (DFS) graph traversal with a 3-state tracking algorithm (`DetectCycles` in `GraphLayoutBuilder`) across the project tree:
- **0 (Unvisited)**: Node has not been encountered yet.
- **1 (Visiting)**: Node is in the active recursion stack of the traversal.
- **2 (Visited)**: Node and all its subtrees have been fully explored.

When the traversal encounters a dependency edge pointing to a node currently in the `Visiting` state, a cycle is identified. The algorithm traces back the cycle path from the recursion stack and marks all constituent nodes and directed edges as part of the cycle.

---

## Visual Indication

When a circular dependency is detected:
1. **Warning Header**: The top status bar displays a warning banner highlighting that circular dependencies exist in the solution.
2. **Cycle Highlighting on Canvas**:
   - Nodes participating in the cycle are highlighted with a distinct danger/warning accent border and badge (amber/red).
   - Edges forming the cycle are drawn with warning colors and accented arrows to quickly trace the cycle path.
3. **Graph Stats**: The **Filters & Stats** side tab shows the cycle detection status (`Cycles: Detected`).

### Example

Below is an example of circular dependencies highlighted in the visualization graph:

![Circular Dependency Example](images/circular-example.png)

---

## Troubleshooting & Resolution

To resolve circular dependencies in the solution:
1. Trace the cycle loop indicated by the highlighted nodes and edges.
2. Refactor shared code into a separate lower-level common library (e.g., `Core`, `Common`, or `Abstractions`).
3. Replace the direct `<ProjectReference>` with interfaces or events, breaking the reverse dependency.
4. Reload the solution in DGVisualizer to verify that the cycle warning disappears and `Cycles: None` is indicated.
