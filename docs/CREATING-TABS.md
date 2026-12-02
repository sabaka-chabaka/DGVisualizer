# Adding Custom Activity Bar Tabs

This guide describes how to extend the left vertical Activity Bar by adding new tool tabs and collapsible side panels in DGVisualizer.

The navigation system is designed to be modular: each tab defines its own ViewModel, View, and metadata, and is dynamically registered in `MainViewModel` without modifying the root layout structure.

---

## Architecture Overview

An Activity Bar tab consists of:
1. **ViewModel**: Encapsulates state and logic for the panel (inherits from `ViewModelBase`).
2. **View**: Avalonia `UserControl` defining the drawer panel layout. By default, `ViewLocator` maps `*ViewModel` to `*View` by naming convention.
3. **`ActivityBarItemViewModel`**: Encapsulates the tab item metadata:
   - Unique identifier (`id`).
   - Display title (`title`), used in tooltips and the side drawer header.
   - SVG path stream geometry string (`iconData`), rendered as a 20x20 vector icon.
   - Content instance (`content`), displayed inside the drawer's content host.
   - Dock position (`isBottomDocked`): `false` for standard tool tabs (docked at the top), `true` for system/configuration tabs (docked at the bottom).

---

## Step-by-Step Implementation

### Step 1: Create the Panel ViewModel

Create a new ViewModel inside `DGVisualizer.UI.ViewModels`:

```csharp
namespace DGVisualizer.UI.ViewModels;

public class CustomToolViewModel : ViewModelBase
{
    private readonly MainViewModel _mainViewModel;

    public CustomToolViewModel(MainViewModel mainViewModel)
    {
        _mainViewModel = mainViewModel;
    }

    public string Title => "Custom Tool";
}
```

### Step 2: Create the Panel View

Create the corresponding Avalonia XAML view in `DGVisualizer.UI.Views`:

```xml
<UserControl xmlns="https://github.com/avaloniaui"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             xmlns:vm="using:DGVisualizer.UI.ViewModels"
             xmlns:ext="using:DGVisualizer.UI.Extensions"
             x:Class="DGVisualizer.UI.Views.CustomToolView"
             x:DataType="vm:CustomToolViewModel">

    <StackPanel Margin="12" Spacing="8">
        <TextBlock Text="{Binding Title}"
                   Foreground="#BDC1C6"
                   FontSize="12"
                   FontWeight="SemiBold" />
        <!-- Custom tool panel content goes here -->
    </StackPanel>
</UserControl>
```

### Step 3: (Optional) Add Localization Keys

If localized titles and labels are required, add the enum key and translations:

1. In `LocalizationType.cs`:
   ```csharp
   public enum LocalizationType
   {
       // ...
       ActivityBarCustomTool,
   }
   ```

2. In `Localization.cs`:
   ```csharp
   new("en", LocalizationType.ActivityBarCustomTool, "Custom Tool"),
   new("ru", LocalizationType.ActivityBarCustomTool, "Мой инструмент"),
   ```

### Step 4: Register the Tab in `MainViewModel`

Register the tab using `RegisterActivityBarItem(...)` inside `MainViewModel.InitializeActivityBarItems()`:

```csharp
RegisterActivityBarItem(new ActivityBarItemViewModel(
    id: "custom-tool",
    title: Localization.GetString(LocalizationType.ActivityBarCustomTool) ?? "Custom Tool",
    iconData: "M12 2L2 7l10 5 10-5-10-5zM2 17l10 5 10-5M2 12l10 5 10-5", // SVG Path StreamGeometry
    content: new CustomToolViewModel(this),
    isBottomDocked: false
));
```

---

## Built-in Features & Behavior

- **Toggle & Collapse**: Clicking an inactive tab opens the drawer with the tab's view. Clicking the active tab again closes the drawer.
- **Keyboard Shortcut**: Pressing `Esc` automatically collapses the currently open drawer.
- **Dynamic Layout**: When expanded, the drawer occupies 280 px and shifts the graph canvas; when collapsed, it takes 0 px, maximizing canvas workspace.
