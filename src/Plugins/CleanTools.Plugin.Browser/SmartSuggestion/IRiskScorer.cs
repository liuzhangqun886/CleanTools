using CleanTools.SDK.Models;

namespace CleanTools.Plugins.Browser.SmartSuggestion;

/// <summary>
/// 风险评分器接口
/// </summary>
public interface IRiskScorer
{
    /// <summary>
    /// 计算清理项的风险评分
    /// </summary>
    /// <param name="item">清理项</param>
    /// <returns>风险评分结果</returns>
    RiskScore CalculateRiskScore(CleanItem item);

    /// <summary>
    /// 根据文件类型获取基础风险分数
    /// </summary>
    /// <param name="itemType">清理项类型标识</param>
    /// <returns>风险分数 (0.0 - 1.0)</returns>
    double GetFileTypeRisk(string itemType);

    /// <summary>
    /// 根据文件年龄获取风险分数
    /// </summary>
    /// <param name="lastModified">最后修改时间</param>
    /// <returns>风险分数 (0.0 - 1.0)</returns>
    double GetFileAgeRisk(DateTime lastModified);

    /// <summary>
    /// 根据文件大小获取风险分数
    /// </summary>
    /// <param name="sizeInBytes">文件大小（字节）</param>
    /// <returns>风险分数 (0.0 - 1.0)</returns>
    double GetFileSizeRisk(long sizeInBytes);
}
