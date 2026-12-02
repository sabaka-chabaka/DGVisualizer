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
        new("en", LocalizationType.FilePickerTitle, "Select .slnx or .sln solution file"),
        new("en", LocalizationType.SearchWatermark, "Search nodes..."),
        new("en", LocalizationType.SearchPrevious, "Previous match"),
        new("en", LocalizationType.SearchNext, "Next match"),
        new("en", LocalizationType.SearchClose, "Close search"),
        
        new("ru", LocalizationType.OpenButton, "Открыть решение"),
        new("ru", LocalizationType.ProcessingBar, "Загружаем и строим дерево..."),
        new("ru", LocalizationType.CircularDependencyWarning, "Циклическая зависимость обнаружена"),
        new("ru", LocalizationType.FilePickerTitle, "Выберите .slnx или .sln файл решения"),
        new("ru", LocalizationType.SearchWatermark, "Поиск узлов..."),
        new("ru", LocalizationType.SearchPrevious, "Предыдущее совпадение"),
        new("ru", LocalizationType.SearchNext, "Следующее совпадение"),
        new("ru", LocalizationType.SearchClose, "Закрыть поиск")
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