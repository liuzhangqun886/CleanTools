namespace CleanTools.SDK.Enums;

/// <summary>
/// 风险级别
/// </summary>
public enum RiskLevel
{
    /// <summary>
    /// 低风险 - 可以安全删除
    /// </summary>
    Low,

    /// <summary>
    /// 中等风险 - 建议用户确认
    /// </summary>
    Medium,

    /// <summary>
    /// 高风险 - 需要用户明确确认
    /// </summary>
    High,

    /// <summary>
    /// 极高风险 - 可能导致系统问题
    /// </summary>
    Critical
}
