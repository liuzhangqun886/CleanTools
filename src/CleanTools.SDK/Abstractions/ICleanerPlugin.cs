using CleanTools.SDK.Models;

namespace CleanTools.SDK.Abstractions;

/// <summary>
/// 清理插件接口 - 所有插件必须实现此接口
/// </summary>
public interface ICleanerPlugin : IAsyncDisposable
{
    /// <summary>
    /// 插件信息
    /// </summary>
    PluginInfo Info { get; }

    /// <summary>
    /// 初始化插件
    /// </summary>
    /// <param name="context">插件上下文</param>
    Task InitializeAsync(IPluginContext context);

    /// <summary>
    /// 检查插件是否支持当前环境
    /// </summary>
    /// <returns>如果支持返回 true，否则返回 false</returns>
    Task<bool> IsSupportedAsync();
    
    /// <summary>
    /// 获取插件的清理项定义（目录清理型插件使用）
    /// </summary>
    /// <returns>清理项列表，如果不适用则返回空列表</returns>
    List<CleanItemDefinition> GetCleanItems();
    
    /// <summary>
    /// 获取插件的参数配置（单一任务型插件使用）
    /// </summary>
    /// <returns>参数配置，如果不适用则返回null</returns>
    PluginParameters? GetParameters();

    /// <summary>
    /// 扫描可清理项 - 返回结构化结果
    /// </summary>
    /// <param name="options">扫描选项</param>
    /// <param name="progress">进度报告器</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>插件扫描结果（包含分组信息）</returns>
    Task<PluginScanResult> ScanAsync(
        ScanOptions options,
        IProgress<ScanProgress>? progress = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 执行清理
    /// </summary>
    /// <param name="items">要清理的项</param>
    /// <param name="options">清理选项</param>
    /// <param name="progress">进度报告器</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>清理结果</returns>
    Task<CleanResult> CleanAsync(
        IEnumerable<CleanItem> items,
        CleanOptions options,
        IProgress<CleanProgress>? progress = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 获取插件配置界面（可选）
    /// </summary>
    /// <returns>配置界面对象，如果不需要配置界面返回 null</returns>
    object? GetConfigurationUI();
}
