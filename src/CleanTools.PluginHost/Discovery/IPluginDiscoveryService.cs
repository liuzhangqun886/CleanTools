using CleanTools.SDK.Models;

namespace CleanTools.PluginHost.Discovery;

/// <summary>
/// 插件发现服务接口
/// </summary>
public interface IPluginDiscoveryService
{
    /// <summary>
    /// 发现所有可用插件（BuiltIn、Official、Community）
    /// </summary>
    /// <returns>发现的插件列表</returns>
    Task<IReadOnlyList<DiscoveredPlugin>> DiscoverAllPluginsAsync();

    /// <summary>
    /// 从指定目录发现插件
    /// </summary>
    /// <param name="directory">插件目录</param>
    /// <param name="source">插件来源类型</param>
    /// <returns>发现的插件列表</returns>
    Task<IReadOnlyList<DiscoveredPlugin>> DiscoverPluginsAsync(string directory, ModuleSource source);
}
