namespace CleanTools.SDK.Abstractions;

/// <summary>
/// 数据库服务接口
/// </summary>
public interface IDatabaseService
{
    /// <summary>
    /// 初始化数据库
    /// </summary>
    Task<bool> InitializeAsync();

    /// <summary>
    /// 检查数据库是否就绪
    /// </summary>
    Task<bool> IsReadyAsync();

    /// <summary>
    /// 获取文件类型列表
    /// </summary>
    Task<List<DatabaseFileTypeInfo>> GetFileTypesAsync();

    /// <summary>
    /// 获取最新的扫描历史
    /// </summary>
    Task<ScanHistoryInfo?> GetLatestScanAsync();

    /// <summary>
    /// 保存扫描历史
    /// </summary>
    Task SaveScanHistoryAsync(ScanHistoryInfo history);

    /// <summary>
    /// 保存清理历史
    /// </summary>
    Task SaveCleanHistoryAsync(CleanHistoryInfo history);
}

/// <summary>
/// 数据库文件类型信息
/// </summary>
public class DatabaseFileTypeInfo
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Extension { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public int RiskLevel { get; set; }
}

/// <summary>
/// 扫描历史信息
/// </summary>
public class ScanHistoryInfo
{
    public int Id { get; set; }
    public DateTime ScanDate { get; set; }
    public int ItemsFound { get; set; }
    public long TotalSize { get; set; }
    public int Duration { get; set; }
}

/// <summary>
/// 清理历史信息
/// </summary>
public class CleanHistoryInfo
{
    public int Id { get; set; }
    public DateTime CleanDate { get; set; }
    public int ItemsCleaned { get; set; }
    public long SizeFreed { get; set; }
    public int Duration { get; set; }
}
