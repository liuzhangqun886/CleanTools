using CleanTools.SDK.Abstractions;
using CleanTools.SDK.Enums;
using System.Linq;

namespace CleanTools.SDK.Utilities;

/// <summary>
/// 插件类型检测器
/// </summary>
public static class PluginTypeDetector
{
    /// <summary>
    /// 确定插件类型
    /// </summary>
    /// <param name="plugin">插件实例</param>
    /// <returns>插件类型</returns>
    public static PluginType DeterminePluginType(ICleanerPlugin plugin)
    {
        // 优先级1: 自定义UI
        if (plugin.GetConfigurationUI() != null)
            return PluginType.CustomUI;
        
        // 优先级2: 有子项的目录清理型
        if (plugin.GetCleanItems().Any())
            return PluginType.DirectoryCleaner;
        
        // 优先级3: 有参数的单一任务型
        if (plugin.GetParameters() != null)
            return PluginType.SingleTask;
        
        // 默认: 简单型
        return PluginType.Simple;
    }
    
    /// <summary>
    /// 判断是否为目录清理型插件
    /// </summary>
    public static bool IsDirectoryCleaner(ICleanerPlugin plugin)
    {
        return DeterminePluginType(plugin) == PluginType.DirectoryCleaner;
    }
    
    /// <summary>
    /// 判断是否为单一任务型插件
    /// </summary>
    public static bool IsSingleTask(ICleanerPlugin plugin)
    {
        return DeterminePluginType(plugin) == PluginType.SingleTask;
    }
    
    /// <summary>
    /// 判断是否为自定义UI型插件
    /// </summary>
    public static bool IsCustomUI(ICleanerPlugin plugin)
    {
        return DeterminePluginType(plugin) == PluginType.CustomUI;
    }
}
