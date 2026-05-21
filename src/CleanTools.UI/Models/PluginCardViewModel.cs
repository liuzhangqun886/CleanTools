using CleanTools.SDK.Models;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CleanTools.UI.Models;

/// <summary>
/// 插件卡片视图模型
/// </summary>
public partial class PluginCardViewModel : ObservableObject
{
    private readonly Action<PluginInfo> _toggleEnabled;
    private readonly Action<PluginInfo> _configure;
    private readonly Action<PluginInfo>? _uninstall;

    [ObservableProperty]
    private string _id = string.Empty;

    [ObservableProperty]
    private string _name = string.Empty;

    [ObservableProperty]
    private string _description = string.Empty;

    [ObservableProperty]
    private string _category = string.Empty;

    [ObservableProperty]
    private bool _isEnabled;

    [ObservableProperty]
    private Version? _version;

    [ObservableProperty]
    private string _author = string.Empty;

    [ObservableProperty]
    private CleanTools.SDK.Enums.PluginSource _source;

    /// <summary>
    /// 来源标签文本
    /// </summary>
    public string SourceLabel => Source switch
    {
        CleanTools.SDK.Enums.PluginSource.BuiltIn => "内置",
        CleanTools.SDK.Enums.PluginSource.Official => "官方",
        CleanTools.SDK.Enums.PluginSource.Community => "社区",
        _ => "未知"
    };

    /// <summary>
    /// 来源标签颜色
    /// </summary>
    public string SourceColor => Source switch
    {
        CleanTools.SDK.Enums.PluginSource.BuiltIn => "#3B82F6",   // 蓝色
        CleanTools.SDK.Enums.PluginSource.Official => "#22C55E", // 绿色
        CleanTools.SDK.Enums.PluginSource.Community => "#F97316", // 橙色
        _ => "#6B7280"
    };

    /// <summary>
    /// 是否可卸载（内置插件不可卸载）
    /// </summary>
    public bool CanUninstall => Source != CleanTools.SDK.Enums.PluginSource.BuiltIn;

    /// <summary>
    /// 是否显示官方认证徽章
    /// </summary>
    public bool ShowOfficialBadge => Source == CleanTools.SDK.Enums.PluginSource.BuiltIn || 
                                      Source == CleanTools.SDK.Enums.PluginSource.Official;

    [ObservableProperty]
    private int _categoryCount;

    [ObservableProperty]
    private int _configCount;

    [ObservableProperty]
    private int _colorIndex;

    [ObservableProperty]
    private string _icon = "Puzzle";

    public PluginCardViewModel(PluginInfo plugin, Action<PluginInfo> toggleEnabled, Action<PluginInfo> configure, Action<PluginInfo>? uninstall = null)
    {
        Id = plugin.Id;
        Name = plugin.Name;
        Description = plugin.Description;
        Category = plugin.Category;
        IsEnabled = plugin.IsEnabled;
        Version = plugin.Version;
        Author = plugin.Author;
        Icon = plugin.Icon ?? "Puzzle";

        _toggleEnabled = toggleEnabled;
        _configure = configure;
        _uninstall = uninstall;
        Source = plugin.Source;
        
        // 默认值，实际值需要从插件实例获取
        CategoryCount = 1;
        ConfigCount = 0;
    }
    
    /// <summary>
    /// 设置统计信息
    /// </summary>
    public void SetStats(int categoryCount, int configCount)
    {
        CategoryCount = categoryCount;
        ConfigCount = configCount;
    }

    [RelayCommand]
    private void ToggleEnabled()
    {
        var pluginInfo = new PluginInfo
        {
            Id = Id,
            Name = Name,
            Description = Description,
            Category = Category,
            IsEnabled = IsEnabled,
            Version = Version ?? new Version(1, 0, 0),
            Author = Author,
            Source = Source
        };
        _toggleEnabled(pluginInfo);
    }

    [RelayCommand]
    private void Configure()
    {
        var pluginInfo = new PluginInfo
        {
            Id = Id,
            Name = Name,
            Description = Description,
            Category = Category,
            IsEnabled = IsEnabled,
            Version = Version ?? new Version(1, 0, 0),
            Author = Author,
            Source = Source
        };
        _configure(pluginInfo);
    }

    [RelayCommand]
    private void Uninstall()
    {
        if (_uninstall == null) return;

        var pluginInfo = new PluginInfo
        {
            Id = Id,
            Name = Name,
            Description = Description,
            Category = Category,
            IsEnabled = IsEnabled,
            Version = Version ?? new Version(1, 0, 0),
            Author = Author,
            Source = Source
        };
        _uninstall(pluginInfo);
    }
}
