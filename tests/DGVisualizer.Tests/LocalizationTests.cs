using DGVisualizer.UI.Localization;

namespace DGVisualizer.Tests;

public class LocalizationTests
{
    [Fact]
    public void Localization_ReturnsCorrectString_EN()
    {
        var str = Localization.GetString(LocalizationType.OpenButton, "en");
        
        Assert.Equal("Open solution", str);
    }
    
    [Fact]
    public void Localization_ReturnsCorrectString_RU()
    {
        var str = Localization.GetString(LocalizationType.OpenButton, "ru");
        
        Assert.Equal("Открыть решение", str);
    }
    
    [Fact]
    public void Localization_Fallback_ReturnsCorrectString()
    {
        var str = Localization.GetString(LocalizationType.OpenButton, "kz");
        
        Assert.Equal("Open solution", str);
    }
}