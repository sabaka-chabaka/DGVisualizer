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
        
        new("ru", LocalizationType.OpenButton, "Открыть решение"),
        new("ru", LocalizationType.ProcessingBar, "Загружаем и строим дерево..."),
        new("ru", LocalizationType.CircularDependencyWarning, "Циклическая зависимость обнаружена"),
        new("ru", LocalizationType.FilePickerTitle, "Выберите .slnx или .sln файл решения")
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