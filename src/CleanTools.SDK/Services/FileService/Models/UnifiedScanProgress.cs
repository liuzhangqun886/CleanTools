namespace CleanTools.SDK.Services.FileService.Models;

/// <summary>
/// 扫描进度
/// </summary>
public class UnifiedScanProgress
{
    /// <summary>
    /// 已扫描的文件数
    /// </summary>
    public int ScannedFileCount { get; set; }

    /// <summary>
    /// 已扫描的目录数
    /// </summary>
    public int ScannedDirectoryCount { get; set; }

    /// <summary>
    /// 已扫描的总大小
    /// </summary>
    public long ScannedSize { get; set; }

    /// <summary>
    /// 当前正在扫描的目录
    /// </summary>
    public string CurrentDirectory { get; set; } = string.Empty;

    /// <summary>
    /// 当前正在处理的文件
    /// </summary>
    public string CurrentFile { get; set; } = string.Empty;

    /// <summary>
    /// 跳过的目录数
    /// </summary>
    public int SkippedDirectoryCount { get; set; }

    /// <summary>
    /// 进度百分比（如果可计算）
    /// </summary>
    public double? PercentComplete { get; set; }

    /// <summary>
    /// 预计剩余时间
    /// </summary>
    public TimeSpan? EstimatedTimeRemaining { get; set; }

    /// <summary>
    /// 扫描速度（文件/秒）
    /// </summary>
    public double FilesPerSecond { get; set; }
}
