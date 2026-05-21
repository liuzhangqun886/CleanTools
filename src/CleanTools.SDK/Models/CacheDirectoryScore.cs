namespace CleanTools.SDK.Models;

/// <summary>
/// 缓存目录评分
/// </summary>
public class CacheDirectoryScore
{
    /// <summary>
    /// 目录路径
    /// </summary>
    public string Path { get; set; } = string.Empty;

    /// <summary>
    /// 总分
    /// </summary>
    public int TotalScore { get; private set; }

    /// <summary>
    /// 评分原因列表
    /// </summary>
    public List<string> Reasons { get; } = new();

    /// <summary>
    /// 是否很可能是缓存目录（评分 >= 50）
    /// </summary>
    public bool IsLikelyCache => TotalScore >= 50;

    /// <summary>
    /// 置信度等级
    /// </summary>
    public ConfidenceLevel Confidence
    {
        get
        {
            if (TotalScore >= 80) return ConfidenceLevel.VeryHigh;
            if (TotalScore >= 50) return ConfidenceLevel.High;
            if (TotalScore >= 30) return ConfidenceLevel.Medium;
            return ConfidenceLevel.Low;
        }
    }

    /// <summary>
    /// 添加评分
    /// </summary>
    public void AddScore(int points, string reason)
    {
        TotalScore += points;
        Reasons.Add($"+{points}: {reason}");
    }

    /// <summary>
    /// 重置评分
    /// </summary>
    public void Reset()
    {
        TotalScore = 0;
        Reasons.Clear();
    }
}

/// <summary>
/// 置信度等级
/// </summary>
public enum ConfidenceLevel
{
    /// <summary>
    /// 低（0-30）
    /// </summary>
    Low,

    /// <summary>
    /// 中等（30-50）
    /// </summary>
    Medium,

    /// <summary>
    /// 高（50-80）
    /// </summary>
    High,

    /// <summary>
    /// 非常高（80-100）
    /// </summary>
    VeryHigh
}
