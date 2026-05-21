using CleanTools.SDK.Models;

namespace CleanTools.Plugins.Browser.Analytics;

/// <summary>
/// 数据分析器接口
/// </summary>
public interface IDataAnalyzer
{
    /// <summary>
    /// 获取各浏览器空间分布
    /// </summary>
    BrowserSpaceDistribution GetSpaceDistribution(IEnumerable<CleanItem> items);

    /// <summary>
    /// 获取指定浏览器的数据类型分布
    /// </summary>
    DataTypeBreakdown GetDataTypeBreakdown(string browserId, IEnumerable<CleanItem> items);

    /// <summary>
    /// 获取缓存趋势数据
    /// </summary>
    TrendData GetCacheTrend(string browserId, int days = 30);

    /// <summary>
    /// 查找重复文件
    /// </summary>
    Task<IEnumerable<DuplicateGroup>> FindDuplicatesAsync(
        IEnumerable<CleanItem> items, 
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 记录扫描结果（用于趋势分析）
    /// </summary>
    Task RecordScanResultAsync(string browserId, long totalSize, int fileCount);
}
