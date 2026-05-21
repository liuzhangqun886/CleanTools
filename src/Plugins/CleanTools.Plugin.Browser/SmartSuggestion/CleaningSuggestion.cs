namespace CleanTools.Plugins.Browser.SmartSuggestion;

/// <summary>
/// 清理建议
/// </summary>
public class CleaningSuggestion
{
    /// <summary>
    /// 风险等级
    /// </summary>
    public RiskLevel Risk { get; set; }

    /// <summary>
    /// 建议描述
    /// </summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// 清理影响说明
    /// </summary>
    public string Impact { get; set; } = string.Empty;

    /// <summary>
    /// 是否推荐清理
    /// </summary>
    public bool RecommendClean { get; set; }

    /// <summary>
    /// 风险评分
    /// </summary>
    public RiskScore? Score { get; set; }

    /// <summary>
    /// 创建安全清理建议
    /// </summary>
    public static CleaningSuggestion Safe(string description) => new()
    {
        Risk = RiskLevel.Low,
        Description = description,
        Impact = "清理后不会影响正常使用",
        RecommendClean = true
    };

    /// <summary>
    /// 创建谨慎清理建议
    /// </summary>
    public static CleaningSuggestion Caution(string description, string impact) => new()
    {
        Risk = RiskLevel.Medium,
        Description = description,
        Impact = impact,
        RecommendClean = false
    };

    /// <summary>
    /// 创建危险清理建议
    /// </summary>
    public static CleaningSuggestion Danger(string description, string impact) => new()
    {
        Risk = RiskLevel.High,
        Description = description,
        Impact = impact,
        RecommendClean = false
    };
}
