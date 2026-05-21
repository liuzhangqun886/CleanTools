using CleanTools.SDK.Abstractions;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CleanTools.UI.Models;

/// <summary>
/// 清理器项视图模型
/// </summary>
public partial class CleanerItemViewModel : ObservableObject
{
    private readonly ICleanerModule _module;

    public CleanerItemViewModel(ICleanerModule module)
    {
        _module = module;
        _isEnabled = module.IsEnabled;
    }

    /// <summary>
    /// 清理器模块
    /// </summary>
    public ICleanerModule Module => _module;

    /// <summary>
    /// 清理器 ID
    /// </summary>
    public string Id => _module.Id;

    /// <summary>
    /// 清理器名称
    /// </summary>
    public string Name
    {
        get
        {
            // 新插件标识：ID以"com.cleantools.builtin."开头的是新标准插件
            if (_module.Id.StartsWith("com.cleantools.builtin.", StringComparison.OrdinalIgnoreCase))
            {
                return $"{_module.Name} (新)";
            }
            return _module.Name;
        }
    }

    /// <summary>
    /// 清理器描述
    /// </summary>
    public string Description => _module.Description;

    /// <summary>
    /// 清理器分类
    /// </summary>
    public string Category => _module.Category;

    /// <summary>
    /// 图标（Segoe MDL2 Assets Unicode）
    /// </summary>
    public string Icon
    {
        get
        {
            var info = _module.GetModuleInfo();
            // 如果模块提供了图标，尝试转换；否则使用默认图标
            if (!string.IsNullOrEmpty(info.Icon))
            {
                return GetIconUnicode(info.Icon);
            }
            return "\uE74C"; // Delete 默认图标
        }
    }

    /// <summary>
    /// 将图标名称转换为 Unicode
    /// </summary>
    private static string GetIconUnicode(string iconName)
    {
        return iconName switch
        {
            "FolderDelete" => "\uE74C",  // Delete
            "Folder" => "\uE8B7",        // FolderOpen
            "Chrome" => "\uE774",        // Globe
            "Edge" => "\uE774",          // Globe
            "Firefox" => "\uE774",       // Globe
            "Temp" => "\uE74D",          // TempFolder
            "Cache" => "\uE753",         // SaveLocal
            "Log" => "\uE7C3",           // Document
            _ => "\uE74C"                // Delete 默认
        };
    }

    /// <summary>
    /// 是否启用
    /// </summary>
    [ObservableProperty]
    private bool _isEnabled;

    partial void OnIsEnabledChanged(bool value)
    {
        _module.IsEnabled = value;
    }
}
