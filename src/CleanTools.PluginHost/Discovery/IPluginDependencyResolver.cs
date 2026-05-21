using CleanTools.SDK.Models;

namespace CleanTools.PluginHost.Discovery;

/// <summary>
/// 插件依赖解析器接口
/// </summary>
public interface IPluginDependencyResolver
{
    /// <summary>
    /// 解析依赖顺序（拓扑排序）
    /// </summary>
    /// <param name="plugins">发现的插件列表</param>
    /// <returns>按依赖顺序排列的插件列表</returns>
    IReadOnlyList<DiscoveredPlugin> ResolveDependencyOrder(IEnumerable<DiscoveredPlugin> plugins);

    /// <summary>
    /// 检查插件依赖是否满足
    /// </summary>
    /// <param name="manifest">要检查的插件清单</param>
    /// <param name="loadedPlugins">已加载的插件清单列表</param>
    /// <returns>依赖检查结果</returns>
    DependencyCheckResult CheckDependencies(PluginManifest manifest, IEnumerable<PluginManifest> loadedPlugins);
}

/// <summary>
/// 依赖检查结果
/// </summary>
public class DependencyCheckResult
{
    /// <summary>
    /// 所有依赖是否满足
    /// </summary>
    public bool AllSatisfied => MissingDependencies.Count == 0;

    /// <summary>
    /// 缺失的依赖列表
    /// </summary>
    public List<MissingDependency> MissingDependencies { get; init; } = new();

    /// <summary>
    /// 创建成功结果
    /// </summary>
    public static DependencyCheckResult Success() => new() { MissingDependencies = new List<MissingDependency>() };

    /// <summary>
    /// 创建失败结果
    /// </summary>
    public static DependencyCheckResult Failure(params MissingDependency[] missing) => new()
    {
        MissingDependencies = missing.ToList()
    };
}

/// <summary>
/// 缺失的依赖信息
/// </summary>
public class MissingDependency
{
    /// <summary>
    /// 依赖的插件ID
    /// </summary>
    public required string PluginId { get; init; }

    /// <summary>
    /// 要求的最低版本
    /// </summary>
    public required string RequiredVersion { get; init; }

    /// <summary>
    /// 找到的版本（如果存在但版本不匹配）
    /// </summary>
    public string? FoundVersion { get; init; }

    /// <summary>
    /// 是否为可选依赖
    /// </summary>
    public bool IsOptional { get; init; }

    /// <summary>
    /// 缺失原因
    /// </summary>
    public MissingReason Reason { get; init; }

    public override string ToString()
    {
        return Reason switch
        {
            MissingReason.NotFound => $"依赖插件未找到: {PluginId} (需要 >= {RequiredVersion})",
            MissingReason.VersionTooLow => $"依赖插件版本过低: {PluginId} (需要 >= {RequiredVersion}, 找到 {FoundVersion})",
            _ => $"依赖检查失败: {PluginId}"
        };
    }
}

/// <summary>
/// 依赖缺失原因
/// </summary>
public enum MissingReason
{
    /// <summary>
    /// 插件未找到
    /// </summary>
    NotFound,

    /// <summary>
    /// 版本过低
    /// </summary>
    VersionTooLow
}
