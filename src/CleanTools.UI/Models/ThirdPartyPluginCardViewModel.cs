using CleanTools.SDK.Models;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CleanTools.UI.Models;

/// <summary>
/// 三方插件卡片视图模型
/// </summary>
public partial class ThirdPartyPluginCardViewModel : ObservableObject
{
    private readonly Func<PluginInfo, Task> _toggleEnabled;
    private readonly Func<PluginInfo, Task> _configure;
    private readonly Func<PluginInfo, Task> _uninstall;

    [ObservableProperty]
    private string _id = string.Empty;

    [ObservableProperty]
    private string _name = string.Empty;

    [ObservableProperty]
    private string _description = string.Empty;

    [ObservableProperty]
    private string _author = string.Empty;

    [ObservableProperty]
    private bool _isEnabled;

    [ObservableProperty]
    private string _version = string.Empty;

    [ObservableProperty]
    private int _colorIndex;

    [ObservableProperty]
    private string _installPath = string.Empty;

    [ObservableProperty]
    private CleanTools.SDK.Enums.PluginSource _source = CleanTools.SDK.Enums.PluginSource.Community;

    public ThirdPartyPluginCardViewModel(
        PluginInfo plugin,
        Func<PluginInfo, Task> toggleEnabled,
        Func<PluginInfo, Task> configure,
        Func<PluginInfo, Task> uninstall)
    {
        Id = plugin.Id;
        Name = plugin.Name;
        Description = plugin.Description;
        Author = plugin.Author;
        IsEnabled = plugin.IsEnabled;
        Version = plugin.Version?.ToString() ?? "1.0.0";
        InstallPath = plugin.InstallPath;
        Source = plugin.Source;

        _toggleEnabled = toggleEnabled;
        _configure = configure;
        _uninstall = uninstall;
    }

    private PluginInfo CreatePluginInfo() => new()
    {
        Id = Id,
        Name = Name,
        Description = Description,
        Author = Author,
        IsEnabled = IsEnabled,
        Version = System.Version.TryParse(Version, out var v) ? v : new System.Version(1, 0, 0),
        Source = Source,
        InstallPath = InstallPath
    };

    [RelayCommand]
    private async Task ToggleEnabledAsync() => await _toggleEnabled(CreatePluginInfo());

    [RelayCommand]
    private async Task ConfigureAsync() => await _configure(CreatePluginInfo());

    [RelayCommand]
    private async Task UninstallAsync() => await _uninstall(CreatePluginInfo());
}
