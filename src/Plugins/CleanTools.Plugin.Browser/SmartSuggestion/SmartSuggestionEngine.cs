using CleanTools.SDK.Models;
using Microsoft.Extensions.Logging;

namespace CleanTools.Plugins.Browser.SmartSuggestion;

/// <summary>
/// 智能建议引擎实现
/// </summary>
public class SmartSuggestionEngine : ISmartSuggestionEngine
{
    private readonly IRiskScorer _riskScorer;
    private readonly ILogger<SmartSuggestionEngine>? _logger;

    /// <summary>
    /// 安全清理阈值（低于此值为安全）
    /// </summary>
    private const double SafeThreshold = 0.3;

    public SmartSuggestionEngine(
        IRiskScorer? riskScorer = null,
        ILogger<SmartSuggestionEngine>? logger = null)
    {
        _riskScorer = riskScorer ?? new RiskScorer();
        _logger = logger;
    }

    public RiskScore CalculateRiskScore(CleanItem item)
    {
        return _riskScorer.CalculateRiskScore(item);
    }

    public RiskLevel GetRiskLevel(RiskScore score)
    {
        return score.Level;
    }

    public IEnumerable<CleanItem> FilterSafeItems(IEnumerable<CleanItem> items)
    {
        var safeItems = new List<CleanItem>();

        foreach (var item in items)
        {
            var score = CalculateRiskScore(item);
            if (score.Value < SafeThreshold)
            {
                safeItems.Add(item);
            }
        }

        _logger?.LogInformation("安全清理过滤: {Total} 项中有 {Safe} 项为安全项",
            items.Count(), safeItems.Count);

        return safeItems;
    }

    public CleaningSuggestion GetSuggestion(CleanItem item)
    {
        var score = CalculateRiskScore(item);

        var suggestion = score.Level switch
        {
            RiskLevel.Low => CleaningSuggestion.Safe(score.Reason),
            RiskLevel.Medium => CleaningSuggestion.Caution(
                score.Reason,
                GetMediumRiskImpact(item)),
            RiskLevel.High => CleaningSuggestion.Danger(
                score.Reason,
                GetHighRiskImpact(item)),
            _ => CleaningSuggestion.Caution("未知风险", "请谨慎操作")
        };

        suggestion.Score = score;
        return suggestion;
    }

    public Dictionary<CleanItem, RiskScore> CalculateRiskScores(IEnumerable<CleanItem> items)
    {
        var result = new Dictionary<CleanItem, RiskScore>();

        foreach (var item in items)
        {
            result[item] = CalculateRiskScore(item);
        }

        return result;
    }

    public Dictionary<RiskLevel, List<CleanItem>> GroupByRiskLevel(IEnumerable<CleanItem> items)
    {
        var groups = new Dictionary<RiskLevel, List<CleanItem>>
        {
            [RiskLevel.Low] = new List<CleanItem>(),
            [RiskLevel.Medium] = new List<CleanItem>(),
            [RiskLevel.High] = new List<CleanItem>()
        };

        foreach (var item in items)
        {
            var score = CalculateRiskScore(item);
            groups[score.Level].Add(item);
        }

        _logger?.LogInformation("风险分组: 低风险 {Low}, 中风险 {Medium}, 高风险 {High}",
            groups[RiskLevel.Low].Count,
            groups[RiskLevel.Medium].Count,
            groups[RiskLevel.High].Count);

        return groups;
    }

    /// <summary>
    /// 获取中等风险项的影响说明
    /// </summary>
    private string GetMediumRiskImpact(CleanItem item)
    {
        var category = item.Category?.ToLowerInvariant() ?? "";

        if (category.Contains("history"))
            return "清理后将无法查看浏览历史记录";
        if (category.Contains("cookies"))
            return "清理后需要重新登录已登录的网站";
        if (category.Contains("session"))
            return "清理后需要重新打开之前的标签页";
        if (category.Contains("form"))
            return "清理后表单自动填充功能将失效";

        return "清理后可能需要重新配置部分设置";
    }

    /// <summary>
    /// 获取高风险项的影响说明
    /// </summary>
    private string GetHighRiskImpact(CleanItem item)
    {
        var category = item.Category?.ToLowerInvariant() ?? "";

        if (category.Contains("password"))
            return "⚠️ 清理后所有保存的密码将丢失，无法恢复！";
        if (category.Contains("bookmark"))
            return "⚠️ 清理后所有书签将丢失，无法恢复！";
        if (category.Contains("autofill"))
            return "⚠️ 清理后自动填充数据将丢失，包括地址和支付信息！";
        if (category.Contains("extension"))
            return "⚠️ 清理后扩展程序数据将丢失，可能需要重新配置！";

        return "⚠️ 清理后数据将无法恢复，请确认是否继续！";
    }
}
