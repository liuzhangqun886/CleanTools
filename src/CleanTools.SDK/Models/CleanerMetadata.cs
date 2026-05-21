using CleanTools.SDK.Enums;

namespace CleanTools.SDK.Models;

/// <summary>
/// 清理器元数据
/// </summary>
public class CleanerMetadata
{
    /// <summary>
    /// 清理器唯一标识
    /// </summary>
    public string Id { get; set; } = string.Empty;

    /// <summary>
    /// 显示名称
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// 描述信息
    /// </summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// 分类（系统清理、浏览器清理、软件清理等）
    /// </summary>
    public string Category { get; set; } = string.Empty;

    /// <summary>
    /// 图标（Material Design 图标名称）
    /// </summary>
    public string Icon { get; set; } = "FolderDelete";

    /// <summary>
    /// 默认是否启用
    /// </summary>
    public bool EnabledByDefault { get; set; } = true;

    /// <summary>
    /// 风险等级
    /// </summary>
    public RiskLevel Risk { get; set; } = RiskLevel.Low;

    /// <summary>
    /// 排序顺序
    /// </summary>
    public int Order { get; set; } = 0;
}
