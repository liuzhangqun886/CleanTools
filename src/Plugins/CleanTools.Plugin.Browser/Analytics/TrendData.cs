namespace CleanTools.Plugins.Browser.Analytics;

/// <summary>
/// 趋势数据
/// </summary>
public class TrendData
{
    /// <summary>
    /// 趋势数据点列表
    /// </summary>
    public List<TrendPoint> Points { get; set; } = new();

    /// <summary>
    /// 浏览器ID
    /// </summary>
    public string? BrowserId { get; set; }

    /// <summary>
    /// 获取平均值
    /// </summary>
    public long GetAverageSize()
    {
        return Points.Count == 0 ? 0 : (long)Points.Average(p => p.Size);
    }

    /// <summary>
    /// 获取最大值
    /// </summary>
    public long GetMaxSize()
    {
        return Points.Count == 0 ? 0 : Points.Max(p => p.Size);
    }

    /// <summary>
    /// 获取最小值
    /// </summary>
    public long GetMinSize()
    {
        return Points.Count == 0 ? 0 : Points.Min(p => p.Size);
    }

    /// <summary>
    /// 获取增长率（最近一次与第一次相比）
    /// </summary>
    public double GetGrowthRate()
    {
        if (Points.Count < 2) return 0;
        var first = Points.First().Size;
        var last = Points.Last().Size;
        return first == 0 ? 0 : (double)(last - first) / first * 100;
    }
}

/// <summary>
/// 趋势数据点
/// </summary>
public class TrendPoint
{
    /// <summary>
    /// 时间戳
    /// </summary>
    public DateTime Timestamp { get; set; }

    /// <summary>
    /// 大小（字节）
    /// </summary>
    public long Size { get; set; }

    /// <summary>
    /// 文件数量
    /// </summary>
    public int FileCount { get; set; }
}
