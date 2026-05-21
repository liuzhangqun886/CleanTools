using CleanTools.SDK.Enums;

namespace CleanTools.SDK.Models;

/// <summary>
/// 清理规则
/// </summary>
public class CleanRule
{
    /// <summary>
    /// 规则 ID
    /// </summary>
    public string RuleId { get; set; } = string.Empty;

    /// <summary>
    /// 规则名称
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// 描述
    /// </summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// 是否启用
    /// </summary>
    public bool Enabled { get; set; } = true;

    /// <summary>
    /// 规则类型
    /// </summary>
    public RuleType Type { get; set; }

    /// <summary>
    /// 匹配模式
    /// </summary>
    public string Pattern { get; set; } = string.Empty;

    /// <summary>
    /// 分类
    /// </summary>
    public string Category { get; set; } = string.Empty;

    /// <summary>
    /// 风险级别
    /// </summary>
    public RiskLevel Risk { get; set; } = RiskLevel.Low;

    /// <summary>
    /// 最小文件大小（字节）
    /// </summary>
    public long? MinSize { get; set; }

    /// <summary>
    /// 文件天数（超过此天数才清理）
    /// </summary>
    public int? DaysOld { get; set; }

    /// <summary>
    /// 排除模式
    /// </summary>
    public List<string> Excludes { get; set; } = new();

    /// <summary>
    /// 需要用户确认
    /// </summary>
    public bool RequireConfirm { get; set; }
}
