namespace CleanTools.Core.Services.History;

/// <summary>
/// 历史记录服务接口
/// </summary>
public interface IHistoryService
{
    /// <summary>
    /// 保存扫描历史
    /// </summary>
    Task SaveScanHistoryAsync(ScanHistoryRecord record);

    /// <summary>
    /// 保存清理历史
    /// </summary>
    Task SaveCleanHistoryAsync(CleanHistoryRecord record);

    /// <summary>
    /// 获取扫描历史列表
    /// </summary>
    Task<List<ScanHistoryRecord>> GetScanHistoryAsync(int limit = 50);

    /// <summary>
    /// 获取清理历史列表
    /// </summary>
    Task<List<CleanHistoryRecord>> GetCleanHistoryAsync(int limit = 50);

    /// <summary>
    /// 获取历史统计信息
    /// </summary>
    Task<HistoryStatistics> GetStatisticsAsync();

    /// <summary>
    /// 清理过期和超量的历史记录
    /// </summary>
    Task CleanupOldRecordsAsync();

    /// <summary>
    /// 清空所有历史记录
    /// </summary>
    Task ClearAllHistoryAsync();
}

/// <summary>
/// 扫描历史记录
/// </summary>
public class ScanHistoryRecord
{
    public int Id { get; set; }
    public string ScanId { get; set; } = Guid.NewGuid().ToString("N")[..8];
    public DateTime ScanDate { get; set; } = DateTime.Now;
    public int DurationMs { get; set; }
    public int TotalItemsFound { get; set; }
    public long TotalSizeFound { get; set; }
    public int PluginCount { get; set; }
    public string? ScanType { get; set; }
    public string Status { get; set; } = "Completed";
    public string? ErrorMessage { get; set; }
    public string? ResultJson { get; set; }
    
    /// <summary>
    /// 插件详情摘要，如 "Chrome缓存(500MB), Windows临时文件(1.2GB)"
    /// </summary>
    public string? PluginSummary { get; set; }
}

/// <summary>
/// 清理历史记录
/// </summary>
public class CleanHistoryRecord
{
    public int Id { get; set; }
    public string CleanId { get; set; } = Guid.NewGuid().ToString("N")[..8];
    public string? ScanId { get; set; }
    public DateTime CleanDate { get; set; } = DateTime.Now;
    public int DurationMs { get; set; }
    public int TotalItemsCleaned { get; set; }
    public long TotalSpaceFreed { get; set; }
    public int TotalItemsFailed { get; set; }
    public int PluginCount { get; set; }
    public string? CleanOptions { get; set; }
    public string Status { get; set; } = "Completed";
    public string? ErrorMessage { get; set; }
    public string? ResultJson { get; set; }
    
    /// <summary>
    /// 插件详情摘要，如 "Chrome缓存(10项,50MB), Windows临时文件(100项,1.2GB)"
    /// </summary>
    public string? PluginSummary { get; set; }
}

/// <summary>
/// 历史统计信息
/// </summary>
public class HistoryStatistics
{
    public int TotalScans { get; set; }
    public long TotalItemsScanned { get; set; }
    public long TotalSizeScanned { get; set; }
    public int TotalCleans { get; set; }
    public long TotalItemsCleaned { get; set; }
    public long TotalSpaceFreed { get; set; }
}
