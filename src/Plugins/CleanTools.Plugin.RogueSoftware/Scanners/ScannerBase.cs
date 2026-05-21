using CleanTools.Plugins.RogueSoftware.Data;
using CleanTools.Plugins.RogueSoftware.Models;
using CleanTools.SDK.Models;
using Microsoft.Extensions.Logging;

namespace CleanTools.Plugins.RogueSoftware.Scanners;

/// <summary>
/// 扫描器基类
/// </summary>
public abstract class ScannerBase : IRogueScanner
{
    protected readonly ILogger? Logger;

    protected ScannerBase(ILogger? logger = null)
    {
        Logger = logger;
    }

    public abstract string Name { get; }
    public abstract string Description { get; }

    public async Task<List<RogueItem>> ScanAsync(
        RogueRuleService ruleService,
        IProgress<ScanProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        var context = new ScannerContext(ruleService);
        var items = new List<RogueItem>();

        try
        {
            Logger?.LogDebug("开始扫描: {Scanner}", Name);
            items = await ScanCoreAsync(context, progress, cancellationToken);
            Logger?.LogDebug("扫描完成: {Scanner}, 发现 {Count} 项", Name, items.Count);
        }
        catch (OperationCanceledException)
        {
            Logger?.LogDebug("扫描取消: {Scanner}", Name);
            throw;
        }
        catch (Exception ex)
        {
            Logger?.LogWarning(ex, "扫描失败: {Scanner}", Name);
        }

        return items;
    }

    /// <summary>
    /// 核心扫描逻辑，子类实现
    /// </summary>
    protected abstract Task<List<RogueItem>> ScanCoreAsync(
        ScannerContext context,
        IProgress<ScanProgress>? progress,
        CancellationToken cancellationToken);

    /// <summary>
    /// 计算风险评估
    /// </summary>
    protected RiskAssessment CalculateRisk(
        bool matchedFolderPattern,
        bool matchedSignature,
        bool hasValidSignature,
        bool isRunning = false,
        int additionalScore = 0,
        params string[] additionalReasons)
    {
        var score = additionalScore;
        var reasons = new List<string>();

        if (matchedFolderPattern)
        {
            score += RiskScoreRules.FolderPatternMatch;
            reasons.Add("目录特征匹配");
        }

        if (matchedSignature)
        {
            score += RiskScoreRules.SignatureBlacklistMatch;
            reasons.Add("签名黑名单匹配");
        }

        if (!hasValidSignature)
        {
            score += RiskScoreRules.NoDigitalSignature;
            reasons.Add("无有效数字签名");
        }

        if (isRunning)
        {
            score += RiskScoreRules.ProcessRunning;
            reasons.Add("正在运行");
        }

        reasons.AddRange(additionalReasons);

        return new RiskAssessment
        {
            Score = Math.Min(100, score),
            Level = RiskAssessment.GetLevelFromScore(score),
            Reasons = reasons
        };
    }

    /// <summary>
    /// 报告扫描进度
    /// </summary>
    protected void ReportProgress(IProgress<ScanProgress>? progress, string message, int percent)
    {
        progress?.Report(new ScanProgress
        {
            Status = message,
            Percentage = percent
        });
    }
}
