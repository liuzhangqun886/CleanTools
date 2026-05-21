namespace CleanTools.Plugins.Browser.SmartSuggestion;

/// <summary>
/// 风险等级枚举
/// </summary>
public enum RiskLevel
{
    /// <summary>
    /// 低风险 - 可以安全清理
    /// </summary>
    Low,

    /// <summary>
    /// 中等风险 - 清理前需要考虑
    /// </summary>
    Medium,

    /// <summary>
    /// 高风险 - 清理可能影响用户数据
    /// </summary>
    High
}
