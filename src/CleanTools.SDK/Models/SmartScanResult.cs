namespace CleanTools.SDK.Models;

/// <summary>
/// 智能扫描结果
/// </summary>
public class SmartScanResult
{
    /// <summary>
    /// 软件名称
    /// </summary>
    public string SoftwareName { get; set; } = string.Empty;

    /// <summary>
    /// 所有检测到的路径
    /// </summary>
    public List<string> AllPaths { get; } = new();

    /// <summary>
    /// 路径来源映射（路径 -> 来源）
    /// </summary>
    public Dictionary<string, string> PathSources { get; } = new();

    /// <summary>
    /// 路径分析结果（路径 -> 评分）
    /// </summary>
    public Dictionary<string, CacheDirectoryScore> AnalysisResults { get; } = new();

    /// <summary>
    /// 扫描结果（清理项列表）
    /// </summary>
    public List<CleanItem> ScanResults { get; } = new();

    /// <summary>
    /// 确认的缓存路径（评分 >= 50）
    /// </summary>
    public List<string> ConfirmedPaths => AnalysisResults
        .Where(kvp => kvp.Value.IsLikelyCache)
        .Select(kvp => kvp.Key)
        .ToList();

    /// <summary>
    /// 需要用户确认的路径（30 &lt;= 评分 &lt; 50）
    /// </summary>
    public List<string> UncertainPaths => AnalysisResults
        .Where(kvp => kvp.Value.TotalScore >= 30 && kvp.Value.TotalScore < 50)
        .Select(kvp => kvp.Key)
        .ToList();

    /// <summary>
    /// 总大小（字节）
    /// </summary>
    public long TotalSize => ScanResults.Sum(item => item.Size);

    /// <summary>
    /// 总文件数
    /// </summary>
    public int TotalFileCount => ScanResults.Count;

    /// <summary>
    /// 添加路径
    /// </summary>
    public void AddPaths(IEnumerable<string> paths, string source)
    {
        foreach (var path in paths)
        {
            if (!AllPaths.Contains(path, StringComparer.OrdinalIgnoreCase))
            {
                AllPaths.Add(path);
                PathSources[path] = source;
            }
        }
    }

    /// <summary>
    /// 设置分析结果
    /// </summary>
    public void SetAnalysisResults(Dictionary<string, CacheDirectoryScore> results)
    {
        foreach (var kvp in results)
        {
            AnalysisResults[kvp.Key] = kvp.Value;
        }
    }

    /// <summary>
    /// 设置扫描结果
    /// </summary>
    public void SetScanResults(List<CleanItem> items)
    {
        ScanResults.Clear();
        ScanResults.AddRange(items);
    }

    /// <summary>
    /// 添加扫描结果
    /// </summary>
    public void AddScanResults(IEnumerable<CleanItem> items)
    {
        ScanResults.AddRange(items);
    }
}
