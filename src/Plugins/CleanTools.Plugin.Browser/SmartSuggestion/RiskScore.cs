namespace CleanTools.Plugins.Browser.SmartSuggestion;

/// <summary>
/// 风险评分结果
/// </summary>
public class RiskScore
{
    /// <summary>
    /// 风险分数 (0.0 - 1.0)
    /// 0.0 = 最低风险，1.0 = 最高风险
    /// </summary>
    public double Value { get; set; }

    /// <summary>
    /// 风险等级
    /// </summary>
    public RiskLevel Level => Value switch
    {
        < 0.3 => RiskLevel.Low,
        < 0.7 => RiskLevel.Medium,
        _ => RiskLevel.High
    };

    /// <summary>
    /// 风险原因说明
    /// </summary>
    public string Reason { get; set; } = string.Empty;

    /// <summary>
    /// 各因子的详细评分
    /// </summary>
    public RiskFactors Factors { get; set; } = new();

    /// <summary>
    /// 创建低风险评分
    /// </summary>
    public static RiskScore Low(string reason = "低风险项，可安全清理") =>
        new() { Value = 0.1, Reason = reason };

    /// <summary>
    /// 创建中等风险评分
    /// </summary>
    public static RiskScore Medium(string reason = "中等风险，清理前请确认") =>
        new() { Value = 0.5, Reason = reason };

    /// <summary>
    /// 创建高风险评分
    /// </summary>
    public static RiskScore High(string reason = "高风险项，可能影响用户数据") =>
        new() { Value = 0.85, Reason = reason };
}

/// <summary>
/// 风险因子详细评分
/// </summary>
public class RiskFactors
{
    /// <summary>
    /// 文件类型因子 (权重 40%)
    /// </summary>
    public double FileType { get; set; }

    /// <summary>
    /// 文件年龄因子 (权重 30%)
    /// </summary>
    public double FileAge { get; set; }

    /// <summary>
    /// 文件大小因子 (权重 20%)
    /// </summary>
    public double FileSize { get; set; }

    /// <summary>
    /// 访问频率因子 (权重 10%)
    /// </summary>
    public double AccessFrequency { get; set; }

    /// <summary>
    /// 计算加权总分
    /// </summary>
    public double CalculateWeightedScore()
    {
        return FileType * 0.4 + FileAge * 0.3 + FileSize * 0.2 + AccessFrequency * 0.1;
    }
}
