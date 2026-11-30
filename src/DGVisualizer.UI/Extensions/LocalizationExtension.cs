using Avalonia.Markup.Xaml;
using DGVisualizer.UI.Localization;
namespace DGVisualizer.UI.Extensions;

public class LocalizationExtension : MarkupExtension
{
    public LocalizationType Key { get; set; }

    public LocalizationExtension(LocalizationType key)
    {
        Key = key;
    }

    public override object ProvideValue(IServiceProvider serviceProvider)
    {
        return Localization.Localization.GetString(Key)!;
    }
}