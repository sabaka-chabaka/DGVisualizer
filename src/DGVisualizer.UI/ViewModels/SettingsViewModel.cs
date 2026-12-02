using System.Reflection;

namespace DGVisualizer.UI.ViewModels;

public partial class SettingsViewModel : ViewModelBase
{
    private readonly MainViewModel _mainViewModel;

    public SettingsViewModel(MainViewModel mainViewModel)
    {
        _mainViewModel = mainViewModel;
    }

    public MainViewModel Main => _mainViewModel;

    public string AppVersion
    {
        get
        {
            var assembly = typeof(SettingsViewModel).Assembly;
            var informationalVersion = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
            if (!string.IsNullOrWhiteSpace(informationalVersion))
            {
                // AssemblyInformationalVersionAttribute can contain git commit hash like "v5+build.123"
                var plusIndex = informationalVersion.IndexOf('+');
                return plusIndex >= 0 ? informationalVersion[..plusIndex] : informationalVersion;
            }

            var version = assembly.GetName().Version;
            if (version != null)
            {
                return $"v{version.Major}";
            }

            return "v5";
        }
    }
}
