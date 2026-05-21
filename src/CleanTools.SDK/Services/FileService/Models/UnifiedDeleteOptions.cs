namespace CleanTools.SDK.Services.FileService.Models;

/// <summary>
/// 统一文件服务删除选项
/// </summary>
public class UnifiedDeleteOptions
{
    /// <summary>
    /// 是否移动到回收站（默认 true）
    /// </summary>
    public bool MoveToRecycleBin { get; set; } = true;

    /// <summary>
    /// 最大并行度（默认为 CPU 核心数）
    /// </summary>
    public int MaxParallelism { get; set; } = Environment.ProcessorCount;

    /// <summary>
    /// 批次大小（自动根据文件数量调整）
    /// </summary>
    public int BatchSize { get; set; } = 500;

    /// <summary>
    /// 最大重试次数
    /// </summary>
    public int MaxRetries { get; set; } = 3;

    /// <summary>
    /// 重试延迟
    /// </summary>
    public TimeSpan RetryDelay { get; set; } = TimeSpan.FromMilliseconds(500);

    /// <summary>
    /// 进度报告间隔（每处理多少文件报告一次）
    /// </summary>
    public int ProgressReportInterval { get; set; } = 100;

    /// <summary>
    /// 遇到错误时是否继续（默认 true）
    /// </summary>
    public bool ContinueOnError { get; set; } = true;

    /// <summary>
    /// 是否自动使用管理员权限删除（默认 true）
    /// </summary>
    public bool AutoElevate { get; set; } = true;

    /// <summary>
    /// 根据文件总数计算最优批次大小
    /// </summary>
    public static int CalculateBatchSize(int totalCount)
    {
        return totalCount switch
        {
            < 100 => totalCount,    // 少于100个，一次处理完
            < 1000 => 100,          // 少于1000个，每批100
            < 10000 => 500,         // 少于10000个，每批500
            _ => 1000               // 超过10000个，每批1000
        };
    }

    /// <summary>
    /// 根据驱动器类型计算最优并行度
    /// </summary>
    public static int CalculateParallelism(StorageDriveType driveType)
    {
        return driveType switch
        {
            StorageDriveType.SSD => Environment.ProcessorCount,
            StorageDriveType.HDD => 2,
            StorageDriveType.Network => 4,
            _ => Environment.ProcessorCount / 2
        };
    }
}
