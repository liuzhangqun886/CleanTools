namespace CleanTools.SDK.Services.FileService.Models;

/// <summary>
/// 批量删除结果（用于流式返回）
/// </summary>
public class BatchDeleteResult
{
    /// <summary>
    /// 批次编号
    /// </summary>
    public int BatchNumber { get; set; }

    /// <summary>
    /// 批次中的文件数
    /// </summary>
    public int BatchCount { get; set; }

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
    /// 释放的空间
    /// </summary>
    public long FreedSpace { get; set; }

    /// <summary>
    /// 批次中每个文件的结果
    /// </summary>
    public List<DeleteItemResult> Results { get; set; } = new();

    /// <summary>
    /// 是否是最后一个批次
    /// </summary>
    public bool IsLastBatch { get; set; }

    /// <summary>
    /// 累计成功数
    /// </summary>
    public int CumulativeSuccessCount { get; set; }

    /// <summary>
    /// 累计失败数
    /// </summary>
    public int CumulativeFailedCount { get; set; }

    /// <summary>
    /// 累计释放空间
    /// </summary>
    public long CumulativeFreedSpace { get; set; }
}
