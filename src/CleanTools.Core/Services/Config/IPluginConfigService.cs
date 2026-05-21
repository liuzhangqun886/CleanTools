using CleanTools.SDK.Enums;

namespace CleanTools.Core.Services.Config;

/// <summary>
/// 插件配置服务接口
/// </summary>
public interface IPluginConfigService
{
    /// <summary>
    /// 获取插件配置
    /// </summary>
    Task<T?> GetConfigAsync<T>(string pluginId, string key, T? defaultValue = default);

    /// <summary>
    /// 获取插件所有配置
    /// </summary>
    Task<Dictionary<string, object>> GetAllConfigsAsync(string pluginId);

    /// <summary>
    /// 保存插件配置
    /// </summary>
    Task SaveConfigAsync<T>(string pluginId, string key, T value, string? description = null);

    /// <summary>
    /// 批量保存插件配置
    /// </summary>
    Task SaveConfigsAsync(string pluginId, Dictionary<string, object> configs);

    /// <summary>
    /// 删除插件配置
    /// </summary>
    Task DeleteConfigAsync(string pluginId, string key);

    /// <summary>
    /// 清空插件所有配置
    /// </summary>
    Task ClearConfigsAsync(string pluginId);

    /// <summary>
    /// 获取插件启用状态
    /// </summary>
    Task<bool> GetPluginEnabledAsync(string pluginId);

    /// <summary>
    /// 设置插件启用状态
    /// </summary>
    Task SetPluginEnabledAsync(string pluginId, bool enabled);

    /// <summary>
    /// 获取插件扫描模式
    /// </summary>
    Task<ScanMode?> GetPluginScanModeAsync(string pluginId);

    /// <summary>
    /// 设置插件扫描模式
    /// </summary>
    Task SetPluginScanModeAsync(string pluginId, ScanMode scanMode);

    /// <summary>
    /// 更新插件使用统计
    /// </summary>
    Task UpdatePluginUsageAsync(string pluginId);

    /// <summary>
    /// 获取插件使用次数
    /// </summary>
    Task<int> GetPluginUsageCountAsync(string pluginId);
    
    /// <summary>
    /// 保存清理子项配置
    /// </summary>
    Task SaveCleanItemsConfigAsync(string pluginId, List<SDK.Models.CleanItemDefinition> items);
    
    /// <summary>
    /// 获取清理子项配置
    /// </summary>
    Task<List<SDK.Models.CleanItemDefinition>?> GetCleanItemsConfigAsync(string pluginId);
}
