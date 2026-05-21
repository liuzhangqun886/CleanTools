using CleanTools.SDK.Models;

namespace CleanTools.Plugins.Browser.SmartSuggestion;

/// <summary>
/// 智能建议引擎接口
/// </summary>
public interface ISmartSuggestionEngine
{
    /// <summary>
    /// 计算清理项的风险评分
    /// </summary>
    /// <param name="item">清理项</param>
    /// <returns>风险评分</returns>
    RiskScore CalculateRiskScore(CleanItem item);

    /// <summary>
    /// 获取风险等级
    /// </summary>
    /// <param name="score">风险评分</param>
    /// <returns>风险等级</returns>
    RiskLevel GetRiskLevel(RiskScore score);

    /// <summary>
    /// 过滤出安全清理项（仅低风险）
    /// </summary>
    /// <param name="items">清理项列表</param>
    /// <returns>安全清理项列表</returns>
    IEnumerable<CleanItem> FilterSafeItems(IEnumerable<CleanItem> items);

    /// <summary>
    /// 获取清理建议
    /// </summary>
    /// <param name="item">清理项</param>
    /// <returns>清理建议</returns>
    CleaningSuggestion GetSuggestion(CleanItem item);

    /// <summary>
    /// 批量计算风险评分
    /// </summary>
    /// <param name="items">清理项列表</param>
    /// <returns>带风险评分的清理项字典</returns>
    Dictionary<CleanItem, RiskScore> CalculateRiskScores(IEnumerable<CleanItem> items);

    /// <summary>
    /// 按风险等级分组
    /// </summary>
    /// <param name="items">清理项列表</param>
    /// <returns>按风险等级分组的清理项</returns>
    Dictionary<RiskLevel, List<CleanItem>> GroupByRiskLevel(IEnumerable<CleanItem> items);
}
