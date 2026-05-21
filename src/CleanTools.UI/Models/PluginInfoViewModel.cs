using CommunityToolkit.Mvvm.ComponentModel;
using CleanTools.SDK.Abstractions;
using CleanTools.SDK.Enums;
using CleanTools.SDK.Models;

namespace CleanTools.UI.Models;

/// <summary>
/// 插件信息 ViewModel
/// </summary>
public partial class PluginInfoViewModel : ObservableObject
{
    private readonly ICleanerModule? _module;
    private readonly PluginInfo? _pluginInfo;

    private bool _isEnabled;
    
    /// <summary>
    /// 是否启用
    /// </summary>
    public bool IsEnabled
    {
        get => _isEnabled;
        set
        {
            if (SetProperty(ref _isEnabled, value))
            {
                // 同步更新底层对象
                if (_module != null)
                {
                    _module.IsEnabled = value;
                }
                else if (_pluginInfo != null)
                {
                    _pluginInfo.IsEnabled = value;
                }
                
                // 触发 StatusText 更新
                OnPropertyChanged(nameof(StatusText));
            }
        }
    }

    public string Id => _module?.Id ?? _pluginInfo?.Id ?? string.Empty;
    
    /// <summary>
    /// 插件图标（MaterialDesign 图标名称）
    /// </summary>
    public string Icon => _module?.GetModuleInfo()?.Icon ?? _pluginInfo?.Icon ?? "Puzzle";
    
    public string Name
    {
        get
        {
            var baseName = _module?.Name ?? _pluginInfo?.Name ?? string.Empty;
            var id = Id;
            
            // 插件标识：ID以"com.cleantools.builtin."开头的是标准插件
            if (id.StartsWith("com.cleantools.builtin.", StringComparison.OrdinalIgnoreCase))
            {
                return baseName;
            }
            
            return baseName;
        }
    }
    
    public string Description => _module?.Description ?? _pluginInfo?.Description ?? string.Empty;
    public string Category => _module?.Category ?? _pluginInfo?.Category ?? string.Empty;
    public RiskLevel RiskLevel => _module?.GetModuleInfo()?.RiskLevel ?? RiskLevel.Low;

    /// <summary>
    /// 风险级别文本
    /// </summary>
    public string RiskLevelText => RiskLevel switch
    {
        RiskLevel.Low => "低风险",
        RiskLevel.Medium => "中风险",
        RiskLevel.High => "高风险",
        RiskLevel.Critical => "危险",
        _ => "未知"
    };

    /// <summary>
    /// 状态文本
    /// </summary>
    public string StatusText => IsEnabled ? "✅ 已启用" : "⚠️ 未启用";

    /// <summary>
    /// 分类图标
    /// </summary>
    public string CategoryIcon => Category switch
    {
        "系统清理" => "Cog",
        "浏览器清理" => "Web",
        "应用清理" => "Application",
        _ => "Puzzle"
    };

    public PluginInfoViewModel(ICleanerModule module)
    {
        _module = module;
        _isEnabled = module.IsEnabled;
    }

    /// <summary>
    /// 新插件系统构造函数
    /// </summary>
    public PluginInfoViewModel(PluginInfo pluginInfo)
    {
        _pluginInfo = pluginInfo;
        _isEnabled = pluginInfo.IsEnabled;
    }
}
