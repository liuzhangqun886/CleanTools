using CleanTools.SDK.Enums;
using CleanTools.SDK.Models;

namespace CleanTools.SDK.Abstractions;

/// <summary>
/// 清理模块接口（内置清理功能和插件都实现此接口）
/// </summary>
public interface ICleanerModule
{
    /// <summary>
    /// 模块 ID
    /// </summary>
    string Id { get; }

    /// <summary>
    /// 模块名称
    /// </summary>
    string Name { get; }

    /// <summary>
    /// 模块描述
    /// </summary>
    string Description { get; }

    /// <summary>
    /// 模块分类
    /// </summary>
    string Category { get; }

    /// <summary>
    /// 是否启用
    /// </summary>
    bool IsEnabled { get; set; }

    /// <summary>
    /// 扫描
    /// </summary>
    Task<ScanResult> ScanAsync(
        ScanOptions options,
        IProgress<ScanProgress>? progress = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 清理
    /// </summary>
    Task<CleanResult> CleanAsync(
        IEnumerable<CleanItem> items,
        CleanOptions options,
        IProgress<CleanProgress>? progress = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 获取模块信息
    /// </summary>
    CleanerModuleInfo GetModuleInfo();
}

/// <summary>
/// 清理模块信息
/// </summary>
public class CleanerModuleInfo
{
    /// <summary>
    /// 模块 ID
    /// </summary>
    public string Id { get; set; } = string.Empty;

    /// <summary>
    /// 模块名称
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// 模块描述
    /// </summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// 模块分类
    /// </summary>
    public string Category { get; set; } = string.Empty;

    /// <summary>
    /// 作者
    /// </summary>
    public string Author { get; set; } = string.Empty;

    /// <summary>
    /// 版本
    /// </summary>
    public string Version { get; set; } = string.Empty;

    /// <summary>
    /// 风险等级
    /// </summary>
    public RiskLevel RiskLevel { get; set; }

    /// <summary>
    /// 是否是内置模块
    /// </summary>
    public bool IsBuiltIn { get; set; }

    /// <summary>
    /// 图标（可选）
    /// </summary>
    public string? Icon { get; set; }
}
