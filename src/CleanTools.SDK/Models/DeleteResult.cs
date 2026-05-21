namespace CleanTools.SDK.Models;

/// <summary>
/// 删除结果
/// </summary>
public class DeleteResult
{
    /// <summary>
    /// 总文件数
    /// </summary>
    public int TotalCount { get; set; }

    /// <summary>
    /// 成功删除的文件数
    /// </summary>
    public int DeletedCount { get; set; }

    /// <summary>
    /// 失败的文件数
    /// </summary>
    public int FailedCount { get; set; }

    /// <summary>
    /// 跳过的文件数
    /// </summary>
    public int SkippedCount { get; set; }

    /// <summary>
    /// 总删除大小（字节）
    /// </summary>
    public long TotalSize { get; set; }

    /// <summary>
    /// 错误信息列表
    /// </summary>
    public List<string> Errors { get; set; } = new();

    /// <summary>
    /// 警告信息列表
    /// </summary>
    public List<string> Warnings { get; set; } = new();

    /// <summary>
    /// 是否成功
    /// </summary>
    public bool Success => FailedCount == 0;

    /// <summary>
    /// 成功率
    /// </summary>
    public double SuccessRate => TotalCount > 0 
        ? (double)DeletedCount / TotalCount * 100 
        : 0;
}
