namespace CleanTools.SDK.Services.FileService.Models;

/// <summary>
/// 删除进度
/// </summary>
public class UnifiedDeleteProgress
{
    /// <summary>
    /// 总文件数
    /// </summary>
    public int TotalCount { get; set; }

    /// <summary>
    /// 已处理的文件数
    /// </summary>
    public int ProcessedCount { get; set; }

    /// <summary>
    /// 成功删除的文件数
    /// </summary>
    public int SuccessCount { get; set; }

    /// <summary>
    /// 失败的文件数
    /// </summary>
    public int FailedCount { get; set; }

    /// <summary>
    /// 跳过的文件数
    /// </summary>
    public int SkippedCount { get; set; }

    /// <summary>
    /// 已释放的空间（字节）
    /// </summary>
    public long FreedSpace { get; set; }

    /// <summary>
    /// 当前正在处理的文件
    /// </summary>
    public string CurrentFile { get; set; } = string.Empty;

    /// <summary>
    /// 当前批次编号
    /// </summary>
    public int CurrentBatch { get; set; }

    /// <summary>
    /// 总批次数
    /// </summary>
    public int TotalBatches { get; set; }

    /// <summary>
    /// 进度百分比
    /// </summary>
    public double PercentComplete => TotalCount > 0 ? (double)ProcessedCount / TotalCount * 100 : 0;

    /// <summary>
    /// 预计剩余时间
    /// </summary>
    public TimeSpan? EstimatedTimeRemaining { get; set; }

    /// <summary>
    /// 删除速度（文件/秒）
    /// </summary>
    public double FilesPerSecond { get; set; }

    /// <summary>
    /// 是否正在使用管理员权限
    /// </summary>
    public bool IsElevated { get; set; }
}
