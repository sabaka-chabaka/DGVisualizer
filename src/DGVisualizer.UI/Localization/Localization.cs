using System.Globalization;

namespace DGVisualizer.UI.Localization;

public static class Localization
{
    const string FallbackCulture = "en";
    
    static readonly List<LocalizationUnit> Units = 
    [
        new("en", LocalizationType.OpenButton, "Open solution"),
        new("en", LocalizationType.ProcessingBar, "Loading and constructing graph..."),
        new("en", LocalizationType.CircularDependencyWarning, "Circular dependency detected"),
        new("en", LocalizationType.FilePickerTitle, "Select solution or manifest file (.slnx, .sln, .sbslnx, .sbproj)"),
        new("en", LocalizationType.SearchWatermark, "Search nodes..."),
        new("en", LocalizationType.SearchPrevious, "Previous match"),
        new("en", LocalizationType.SearchNext, "Next match"),
        new("en", LocalizationType.SearchClose, "Close search"),
        new("en", LocalizationType.ActivityBarProjectTree, "Project Tree"),
        new("en", LocalizationType.ActivityBarFilters, "Filters"),
        new("en", LocalizationType.ActivityBarSettings, "Settings"),
        new("en", LocalizationType.ActivityBarClosePanel, "Close panel (Esc)"),
        new("en", LocalizationType.WindowTitle, "Dependency Graph Visualizer (.slnx)"),
        new("en", LocalizationType.AppSubtitle, "Dependency Graph Visualizer (.slnx)"),
        new("en", LocalizationType.ProjectTreeTitle, "Solution Projects"),
        new("en", LocalizationType.ProjectTreeEmpty, "No solution opened"),
        new("en", LocalizationType.FiltersTitle, "Graph Filters & Stats"),
        new("en", LocalizationType.FiltersProjects, "Projects"),
        new("en", LocalizationType.FiltersPackages, "Packages"),
        new("en", LocalizationType.FiltersDependencies, "Dependencies"),
        new("en", LocalizationType.FiltersCycles, "Cycles"),
        new("en", LocalizationType.FiltersCycleDetected, "Detected"),
        new("en", LocalizationType.FiltersCycleNone, "None"),
        new("en", LocalizationType.FiltersQuickActions, "Quick Actions"),
        new("en", LocalizationType.FiltersFindNode, "Find Node (Ctrl+F)"),
        new("en", LocalizationType.FiltersShowPackages, "Show NuGet Packages"),
        new("en", LocalizationType.FiltersHideSystemPackages, "Hide System Packages"),
        new("en", LocalizationType.SettingsTitle, "Application Settings"),
        new("en", LocalizationType.SettingsTheme, "Theme"),
        new("en", LocalizationType.SettingsThemeDark, "Dark"),
        new("en", LocalizationType.SettingsVersion, "Version"),
        new("en", LocalizationType.SettingsCanvasWidth, "Canvas Width"),
        new("en", LocalizationType.SettingsCanvasHeight, "Canvas Height"),
        
        new("ru", LocalizationType.OpenButton, "Открыть решение"),
        new("ru", LocalizationType.ProcessingBar, "Загружаем и строим дерево..."),
        new("ru", LocalizationType.CircularDependencyWarning, "Циклическая зависимость обнаружена"),
        new("ru", LocalizationType.FilePickerTitle, "Выберите файл решения или манифеста (.slnx, .sln, .sbslnx, .sbproj)"),
        new("ru", LocalizationType.SearchWatermark, "Поиск узлов..."),
        new("ru", LocalizationType.SearchPrevious, "Предыдущее совпадение"),
        new("ru", LocalizationType.SearchNext, "Следующее совпадение"),
        new("ru", LocalizationType.SearchClose, "Закрыть поиск"),
        new("ru", LocalizationType.ActivityBarProjectTree, "Дерево проектов"),
        new("ru", LocalizationType.ActivityBarFilters, "Фильтры"),
        new("ru", LocalizationType.ActivityBarSettings, "Настройки"),
        new("ru", LocalizationType.ActivityBarClosePanel, "Закрыть панель (Esc)"),
        new("ru", LocalizationType.WindowTitle, "Визуализатор графа зависимостей (.slnx)"),
        new("ru", LocalizationType.AppSubtitle, "Визуализатор графа зависимостей (.slnx)"),
        new("ru", LocalizationType.ProjectTreeTitle, "Проекты решения"),
        new("ru", LocalizationType.ProjectTreeEmpty, "Решение не открыто"),
        new("ru", LocalizationType.FiltersTitle, "Фильтры и статистика графа"),
        new("ru", LocalizationType.FiltersProjects, "Проекты"),
        new("ru", LocalizationType.FiltersPackages, "Пакеты"),
        new("ru", LocalizationType.FiltersDependencies, "Зависимости"),
        new("ru", LocalizationType.FiltersCycles, "Циклы"),
        new("ru", LocalizationType.FiltersCycleDetected, "Обнаружены"),
        new("ru", LocalizationType.FiltersCycleNone, "Нет"),
        new("ru", LocalizationType.FiltersQuickActions, "Быстрые действия"),
        new("ru", LocalizationType.FiltersFindNode, "Найти узел (Ctrl+F)"),
        new("ru", LocalizationType.FiltersShowPackages, "Показывать NuGet-пакеты"),
        new("ru", LocalizationType.FiltersHideSystemPackages, "Скрывать системные пакеты"),
        new("ru", LocalizationType.SettingsTitle, "Настройки приложения"),
        new("ru", LocalizationType.SettingsTheme, "Тема"),
        new("ru", LocalizationType.SettingsThemeDark, "Тёмная"),
        new("ru", LocalizationType.SettingsVersion, "Версия"),
        new("ru", LocalizationType.SettingsCanvasWidth, "Ширина холста"),
        new("ru", LocalizationType.SettingsCanvasHeight, "Высота холста")
    ];

    public static string? GetString(LocalizationType type, string? culture = null)
    {
        var targetCulture = culture ?? CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;

        var value = Units.FirstOrDefault(u => u.Type == type && u.Iso == targetCulture)?.Value;
        if (value != null || targetCulture == FallbackCulture)
        {
            return value;
        }

        return Units.FirstOrDefault(u => u.Type == type && u.Iso == FallbackCulture)?.Value;
    }
}