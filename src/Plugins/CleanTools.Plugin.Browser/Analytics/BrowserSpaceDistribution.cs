namespace CleanTools.Plugins.Browser.Analytics;

/// <summary>
/// 浏览器空间分布统计
/// </summary>
public class BrowserSpaceDistribution
{
    /// <summary>
    /// 各浏览器占用空间 (BrowserId -> Size in bytes)
    /// </summary>
    public Dictionary<string, long> BrowserSizes { get; set; } = new();

    /// <summary>
    /// 总占用空间
    /// </summary>
    public long TotalSize { get; set; }

    /// <summary>
    /// 获取浏览器占比
    /// </summary>
    public Dictionary<string, double> GetPercentages()
    {
        if (TotalSize == 0) return new Dictionary<string, double>();

        return BrowserSizes.ToDictionary(
            kvp => kvp.Key,
            kvp => (double)kvp.Value / TotalSize * 100);
    }

    /// <summary>
    /// 获取最大占用的浏览器
    /// </summary>
    public string? GetLargestBrowser()
    {
        return BrowserSizes.Count == 0 
            ? null 
            : BrowserSizes.MaxBy(kvp => kvp.Value).Key;
    }
}
