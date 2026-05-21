using CleanTools.SDK.Models;
using Microsoft.Extensions.Logging;

namespace CleanTools.PluginHost.Discovery;

/// <summary>
/// 插件依赖解析器实现
/// </summary>
public class PluginDependencyResolver : IPluginDependencyResolver
{
    private readonly ILogger<PluginDependencyResolver> _logger;

    public PluginDependencyResolver(ILogger<PluginDependencyResolver> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// 解析依赖顺序（拓扑排序）
    /// </summary>
    public IReadOnlyList<DiscoveredPlugin> ResolveDependencyOrder(IEnumerable<DiscoveredPlugin> plugins)
    {
        var pluginList = plugins.Where(p => p.IsValid && p.Manifest != null).ToList();
        var pluginMap = pluginList.ToDictionary(p => p.Manifest!.Id, p => p);
        var result = new List<DiscoveredPlugin>();
        var visited = new HashSet<string>();
        var visiting = new HashSet<string>(); // 用于检测循环依赖

        foreach (var plugin in pluginList)
        {
            if (!visited.Contains(plugin.Manifest!.Id))
            {
                TopologicalSort(plugin, pluginMap, visited, visiting, result);
            }
        }

        _logger.LogDebug("依赖排序完成，顺序: {Order}",
            string.Join(" -> ", result.Select(p => p.Manifest!.Id)));

        return result.AsReadOnly();
    }

    /// <summary>
    /// 拓扑排序递归
    /// </summary>
    private void TopologicalSort(
        DiscoveredPlugin plugin,
        Dictionary<string, DiscoveredPlugin> pluginMap,
        HashSet<string> visited,
        HashSet<string> visiting,
        List<DiscoveredPlugin> result)
    {
        var pluginId = plugin.Manifest!.Id;

        // 检测循环依赖
        if (visiting.Contains(pluginId))
        {
            _logger.LogWarning("检测到循环依赖: {PluginId}", pluginId);
            return;
        }

        if (visited.Contains(pluginId))
        {
            return;
        }

        visiting.Add(pluginId);

        // 处理依赖
        var dependencies = plugin.Manifest.Dependencies ?? new List<DependencyInfo>();
        foreach (var dep in dependencies)
        {
            if (pluginMap.TryGetValue(dep.Name, out var depPlugin))
            {
                TopologicalSort(depPlugin, pluginMap, visited, visiting, result);
            }
        }

        visiting.Remove(pluginId);
        visited.Add(pluginId);
        result.Add(plugin);
    }

    /// <summary>
    /// 检查插件依赖是否满足
    /// </summary>
    public DependencyCheckResult CheckDependencies(PluginManifest manifest, IEnumerable<PluginManifest> loadedPlugins)
    {
        var dependencies = manifest.Dependencies ?? new List<DependencyInfo>();
        if (dependencies.Count == 0)
        {
            return DependencyCheckResult.Success();
        }

        var loadedMap = loadedPlugins.ToDictionary(p => p.Id, p => p);
        var missing = new List<MissingDependency>();

        foreach (var dep in dependencies)
        {
            if (!loadedMap.TryGetValue(dep.Name, out var loadedPlugin))
            {
                // 依赖未找到
                missing.Add(new MissingDependency
                {
                    PluginId = dep.Name,
                    RequiredVersion = dep.Version,
                    Reason = MissingReason.NotFound
                });
                _logger.LogWarning("插件 {PluginId} 缺少依赖: {DepId}", manifest.Id, dep.Name);
            }
            else
            {
                // 检查版本
                if (!IsVersionSatisfied(loadedPlugin.Version, dep.Version))
                {
                    missing.Add(new MissingDependency
                    {
                        PluginId = dep.Name,
                        RequiredVersion = dep.Version,
                        FoundVersion = loadedPlugin.Version,
                        Reason = MissingReason.VersionTooLow
                    });
                    _logger.LogWarning("插件 {PluginId} 依赖版本不满足: {DepId} 需要 >= {Required}, 找到 {Found}",
                        manifest.Id, dep.Name, dep.Version, loadedPlugin.Version);
                }
            }
        }

        return new DependencyCheckResult { MissingDependencies = missing };
    }

    /// <summary>
    /// 检查版本是否满足要求
    /// </summary>
    private static bool IsVersionSatisfied(string actualVersion, string requiredVersion)
    {
        if (string.IsNullOrWhiteSpace(requiredVersion))
        {
            return true; // 没有版本要求
        }

        if (!Version.TryParse(actualVersion, out var actual))
        {
            return false;
        }

        if (!Version.TryParse(requiredVersion, out var required))
        {
            return false;
        }

        return actual >= required;
    }
}
