using CleanTools.SDK.Models;
using Microsoft.Extensions.Logging;

namespace CleanTools.Plugins.Browser.Analytics;

/// <summary>
/// 数据分析器实现
/// </summary>
public class DataAnalyzer : IDataAnalyzer
{
    private readonly TrendDataStore _trendStore;
    private readonly DuplicateDetector _duplicateDetector;
    private readonly ILogger<DataAnalyzer>? _logger;

    public DataAnalyzer(
        TrendDataStore? trendStore = null,
        DuplicateDetector? duplicateDetector = null,
        ILogger<DataAnalyzer>? logger = null)
    {
        _trendStore = trendStore ?? new TrendDataStore();
        _duplicateDetector = duplicateDetector ?? new DuplicateDetector();
        _logger = logger;
    }

    public BrowserSpaceDistribution GetSpaceDistribution(IEnumerable<CleanItem> items)
    {
        var distribution = new BrowserSpaceDistribution();
        var itemList = items.ToList();

        // 按浏览器分组统计
        var browserGroups = itemList
            .GroupBy(i => ExtractBrowserId(i))
            .Where(g => !string.IsNullOrEmpty(g.Key));

        foreach (var group in browserGroups)
        {
            var size = group.Sum(i => i.Size);
            distribution.BrowserSizes[group.Key!] = size;
        }

        distribution.TotalSize = itemList.Sum(i => i.Size);

        _logger?.LogDebug("空间分布统计: {Count} 个浏览器, 总计 {Size:N0} 字节",
            distribution.BrowserSizes.Count, distribution.TotalSize);

        return distribution;
    }

    public DataTypeBreakdown GetDataTypeBreakdown(string browserId, IEnumerable<CleanItem> items)
    {
        var breakdown = new DataTypeBreakdown();

        var browserItems = items
            .Where(i => ExtractBrowserId(i) == browserId);

        foreach (var item in browserItems)
        {
            var dataType = ExtractDataType(item);
            breakdown.AddTypeSize(dataType, item.Size);
        }

        _logger?.LogDebug("数据类型分布 ({Browser}): {Count} 种类型, 总计 {Size:N0} 字节",
            browserId, breakdown.TypeSizes.Count, breakdown.TotalSize);

        return breakdown;
    }

    public TrendData GetCacheTrend(string browserId, int days = 30)
    {
        return _trendStore.GetTrend(browserId, days);
    }

    public async Task<IEnumerable<DuplicateGroup>> FindDuplicatesAsync(
        IEnumerable<CleanItem> items,
        CancellationToken cancellationToken = default)
    {
        return await _duplicateDetector.FindDuplicatesAsync(items, cancellationToken);
    }

    public Task RecordScanResultAsync(string browserId, long totalSize, int fileCount)
    {
        _trendStore.RecordPoint(browserId, totalSize, fileCount);
        return Task.CompletedTask;
    }

    /// <summary>
    /// 从 CleanItem 提取浏览器ID
    /// </summary>
    private static string? ExtractBrowserId(CleanItem item)
    {
        // 优先从 PluginId 提取
        if (!string.IsNullOrEmpty(item.PluginId))
        {
            // 格式: com.cleantools.builtin.browser:chrome
            var parts = item.PluginId.Split(':');
            if (parts.Length > 1)
                return parts[1];
        }

        // 从 Category 提取
        if (!string.IsNullOrEmpty(item.Category))
        {
            var category = item.Category.ToLowerInvariant();
            if (category.Contains("chrome")) return "chrome";
            if (category.Contains("edge")) return "edge";
            if (category.Contains("firefox")) return "firefox";
            if (category.Contains("360")) return "360";
            if (category.Contains("qq")) return "qq";
            if (category.Contains("opera")) return "opera";
            if (category.Contains("brave")) return "brave";
            if (category.Contains("vivaldi")) return "vivaldi";
            if (category.Contains("sogou")) return "sogou";
        }

        // 从路径提取
        if (!string.IsNullOrEmpty(item.Path))
        {
            var path = item.Path.ToLowerInvariant();
            if (path.Contains("chrome")) return "chrome";
            if (path.Contains("edge")) return "edge";
            if (path.Contains("firefox")) return "firefox";
            if (path.Contains("360se") || path.Contains("360chrome")) return "360";
            if (path.Contains("qqbrowser")) return "qq";
            if (path.Contains("opera")) return "opera";
            if (path.Contains("brave")) return "brave";
            if (path.Contains("vivaldi")) return "vivaldi";
            if (path.Contains("sogou")) return "sogou";
        }

        return null;
    }

    /// <summary>
    /// 从 CleanItem 提取数据类型
    /// </summary>
    private static string ExtractDataType(CleanItem item)
    {
        var category = item.Category?.ToLowerInvariant() ?? "";
        var name = item.Name?.ToLowerInvariant() ?? "";

        if (category.Contains("cache") || name.Contains("cache") || name.Contains("缓存"))
            return "缓存";
        if (category.Contains("cookie") || name.Contains("cookie"))
            return "Cookie";
        if (category.Contains("history") || name.Contains("history") || name.Contains("历史"))
            return "历史记录";
        if (category.Contains("session") || name.Contains("session") || name.Contains("会话"))
            return "会话数据";
        if (category.Contains("download") || name.Contains("download") || name.Contains("下载"))
            return "下载记录";
        if (category.Contains("form") || name.Contains("form") || name.Contains("表单"))
            return "表单数据";
        if (category.Contains("password") || name.Contains("password") || name.Contains("密码"))
            return "密码数据";
        if (category.Contains("bookmark") || name.Contains("bookmark") || name.Contains("书签"))
            return "书签";
        if (category.Contains("extension") || name.Contains("extension") || name.Contains("扩展"))
            return "扩展数据";
        if (category.Contains("temp") || name.Contains("temp") || name.Contains("临时"))
            return "临时文件";

        return "其他";
    }
}
