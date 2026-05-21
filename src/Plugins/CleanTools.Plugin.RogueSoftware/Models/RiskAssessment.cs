using CleanTools.SDK.Enums;

namespace CleanTools.Plugins.RogueSoftware.Models;

/// <summary>
/// 软件分类
/// </summary>
public enum RogueCategory
{
    /// <summary>纯流氓软件 - 可自动清理</summary>
    Rogue,

    /// <summary>捆绑类软件 - 仅提醒，建议手动卸载</summary>
    Bundleware
}

/// <summary>
/// 风险评估结果
/// </summary>
public class RiskAssessment
{
    /// <summary>风险分数 (0-100)</summary>
    public int Score { get; set; }

    /// <summary>风险等级</summary>
    public RiskLevel Level { get; set; }

    /// <summary>软件分类</summary>
    public RogueCategory Category { get; set; } = RogueCategory.Rogue;

    /// <summary>是否确认为流氓软件 (Score >= 60)</summary>
    public bool IsConfirmed => Score >= 60;

    /// <summary>是否可疑 (Score >= 40)</summary>
    public bool IsSuspicious => Score >= 40;

    /// <summary>是否可自动清理（流氓类可以，捆绑类不行）</summary>
    public bool CanAutoClean => Category == RogueCategory.Rogue && IsConfirmed;

    /// <summary>是否建议手动卸载（捆绑类杀毒软件等）</summary>
    public bool SuggestManualUninstall => Category == RogueCategory.Bundleware;

    /// <summary>命中原因列表</summary>
    public List<string> Reasons { get; set; } = new();

    /// <summary>
    /// 根据分数计算风险等级
    /// </summary>
    public static RiskLevel GetLevelFromScore(int score) => score switch
    {
        >= 60 => RiskLevel.High,    // 高危（确认流氓）
        >= 40 => RiskLevel.Medium,  // 中危（可疑）
        _ => RiskLevel.Low          // 低危（仅提醒）
    };

    /// <summary>
    /// 创建评估结果
    /// </summary>
    public static RiskAssessment Create(int score, params string[] reasons)
    {
        return new RiskAssessment
        {
            Score = Math.Min(100, Math.Max(0, score)),
            Level = GetLevelFromScore(score),
            Reasons = reasons.ToList()
        };
    }
}

/// <summary>
/// 风险评分规则
/// </summary>
public static class RiskScoreRules
{
    /// <summary>目录特征匹配</summary>
    public const int FolderPatternMatch = 40;

    /// <summary>签名黑名单匹配</summary>
    public const int SignatureBlacklistMatch = 50;

    /// <summary>无数字签名</summary>
    public const int NoDigitalSignature = 20;

    /// <summary>数据库已知流氓</summary>
    public const int KnownInDatabase = 30;

    /// <summary>多个启动位置同时存在</summary>
    public const int MultipleStartupLocations = 20;

    /// <summary>进程正在运行</summary>
    public const int ProcessRunning = 10;

    /// <summary>服务正在运行</summary>
    public const int ServiceRunning = 10;
}
