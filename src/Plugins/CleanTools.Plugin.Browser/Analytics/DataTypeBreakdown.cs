namespace CleanTools.Plugins.Browser.Analytics;

/// <summary>
/// 数据类型分布统计
/// </summary>
public class DataTypeBreakdown
{
    /// <summary>
    /// 各数据类型占用空间 (DataType -> Size in bytes)
    /// </summary>
    public Dictionary<string, long> TypeSizes { get; set; } = new();

    /// <summary>
    /// 总占用空间
    /// </summary>
    public long TotalSize => TypeSizes.Values.Sum();

    /// <summary>
    /// 获取数据类型占比
    /// </summary>
    public Dictionary<string, double> GetPercentages()
    {
        var total = TotalSize;
        if (total == 0) return new Dictionary<string, double>();

        return TypeSizes.ToDictionary(
            kvp => kvp.Key,
            kvp => (double)kvp.Value / total * 100);
    }

    /// <summary>
    /// 获取最大占用的数据类型
    /// </summary>
    public string? GetLargestType()
    {
        return TypeSizes.Count == 0 
            ? null 
            : TypeSizes.MaxBy(kvp => kvp.Value).Key;
    }

    /// <summary>
    /// 添加数据类型大小
    /// </summary>
    public void AddTypeSize(string dataType, long size)
    {
        if (TypeSizes.ContainsKey(dataType))
            TypeSizes[dataType] += size;
        else
            TypeSizes[dataType] = size;
    }
}
