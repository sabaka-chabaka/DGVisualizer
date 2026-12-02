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

    [Fact]
    public void Localization_AllKeys_HaveBothEnAndRu()
    {
        foreach (LocalizationType type in Enum.GetValues<LocalizationType>())
        {
            var enStr = Localization.GetString(type, "en");
            var ruStr = Localization.GetString(type, "ru");

            Assert.False(string.IsNullOrWhiteSpace(enStr), $"Missing EN string for {type}");
            Assert.False(string.IsNullOrWhiteSpace(ruStr), $"Missing RU string for {type}");
        }
    }
}