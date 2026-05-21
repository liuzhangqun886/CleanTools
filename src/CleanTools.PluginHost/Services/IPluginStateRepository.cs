namespace CleanTools.PluginHost.Services;

/// <summary>
/// 插件状态仓储接口
/// </summary>
public interface IPluginStateRepository
{
    /// <summary>
    /// 初始化数据库表
    /// </summary>
    Task InitializeAsync();

    /// <summary>
    /// 获取插件启用状态
    /// </summary>
    /// <param name="pluginId">插件ID</param>
    /// <returns>是否启用，如果没有记录返回 null</returns>
    Task<bool?> GetPluginEnabledAsync(string pluginId);

    /// <summary>
    /// 保存插件启用状态
    /// </summary>
    /// <param name="pluginId">插件ID</param>
    /// <param name="enabled">是否启用</param>
    Task SavePluginEnabledAsync(string pluginId, bool enabled);

    /// <summary>
    /// 获取所有插件状态
    /// </summary>
    /// <returns>插件ID到启用状态的映射</returns>
    Task<Dictionary<string, bool>> GetAllPluginStatesAsync();

    /// <summary>
    /// 删除插件状态
    /// </summary>
    /// <param name="pluginId">插件ID</param>
    Task DeletePluginStateAsync(string pluginId);
}
