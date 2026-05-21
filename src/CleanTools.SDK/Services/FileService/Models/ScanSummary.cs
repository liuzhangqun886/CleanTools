namespace CleanTools.SDK.Services.FileService.Models;

/// <summary>
/// 扫描摘要
/// </summary>
public class ScanSummary
{
    /// <summary>
    /// 总文件数
    /// </summary>
    public int TotalFileCount { get; set; }

    /// <summary>
    /// 总目录数
    /// </summary>
    public int TotalDirectoryCount { get; set; }

    /// <summary>
    /// 总大小（字节）
    /// </summary>
    public long TotalSize { get; set; }

    /// <summary>
    /// 按分类统计的大小
    /// </summary>
    public Dictionary<string, long> SizeByCategory { get; set; } = new();

    /// <summary>
    /// 按分类统计的文件数
    /// </summary>
    public Dictionary<string, int> CountByCategory { get; set; } = new();

    /// <summary>
    /// 最大的 N 个文件
    /// </summary>
    public List<FileItem> LargestFiles { get; set; } = new();

    /// <summary>
    /// 需要管理员权限的文件数
    /// </summary>
    public int ElevationRequiredCount { get; set; }

    /// <summary>
    /// 白名单保护的文件数
    /// </summary>
    public int WhitelistedCount { get; set; }

    /// <summary>
    /// 跳过的目录数（无权限访问）
    /// </summary>
    public int SkippedDirectoryCount { get; set; }

    /// <summary>
    /// 扫描开始时间
    /// </summary>
    public DateTime StartTime { get; set; }

    /// <summary>
    /// 扫描结束时间
    /// </summary>
    public DateTime EndTime { get; set; }

    /// <summary>
    /// 扫描耗时
    /// </summary>
    public TimeSpan Duration => EndTime - StartTime;

    /// <summary>
    /// 扫描的目录列表
    /// </summary>
    public List<string> ScannedDirectories { get; set; } = new();

    /// <summary>
    /// 错误列表
    /// </summary>
    public List<string> Errors { get; set; } = new();

    /// <summary>
    /// 是否成功完成
    /// </summary>
    public bool Success { get; set; } = true;
}
