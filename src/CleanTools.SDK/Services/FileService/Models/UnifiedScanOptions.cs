namespace CleanTools.SDK.Services.FileService.Models;

/// <summary>
/// 统一文件服务扫描选项
/// </summary>
public class UnifiedScanOptions
{
    /// <summary>
    /// 最大并行度（默认为 CPU 核心数）
    /// </summary>
    public int MaxParallelism { get; set; } = Environment.ProcessorCount;

    /// <summary>
    /// 批次大小（每批返回的文件数）
    /// </summary>
    public int BatchSize { get; set; } = 100;

    /// <summary>
    /// Channel 容量（用于背压控制）
    /// </summary>
    public int ChannelCapacity { get; set; } = 1000;

    /// <summary>
    /// 是否包含子目录
    /// </summary>
    public bool IncludeSubdirectories { get; set; } = true;

    /// <summary>
    /// 是否跳过系统 Junction（如 Application Data）
    /// </summary>
    public bool SkipSystemJunctions { get; set; } = true;

    /// <summary>
    /// 摘要模式（只返回统计信息，不返回详细文件列表）
    /// </summary>
    public bool SummaryMode { get; set; } = false;

    /// <summary>
    /// 摘要模式下保留的最大文件数
    /// </summary>
    public int TopLargestFilesCount { get; set; } = 100;

    /// <summary>
    /// 文件匹配模式（如 *.tmp, *.log）
    /// </summary>
    public string[]? FilePatterns { get; set; }

    /// <summary>
    /// 进度报告间隔（每处理多少文件报告一次）
    /// </summary>
    public int ProgressReportInterval { get; set; } = 100;

    /// <summary>
    /// 最大目录深度
    /// </summary>
    public int MaxDepth { get; set; } = 20;

    /// <summary>
    /// 最小文件大小过滤（字节）
    /// </summary>
    public long MinFileSize { get; set; } = 0;

    /// <summary>
    /// 最大文件大小过滤（字节）
    /// </summary>
    public long MaxFileSize { get; set; } = long.MaxValue;
}
