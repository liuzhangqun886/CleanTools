namespace CleanTools.SDK.Models;

/// <summary>
/// 删除进度
/// </summary>
public class DeleteProgress
{
    /// <summary>
    /// 总文件数
    /// </summary>
    public int TotalCount { get; set; }

    /// <summary>
    /// 已删除的文件数
    /// </summary>
    public int DeletedCount { get; set; }

    /// <summary>
    /// 失败的文件数
    /// </summary>
    public int FailedCount { get; set; }

    /// <summary>
    /// 当前正在处理的文件
    /// </summary>
    public string? CurrentFile { get; set; }

    /// <summary>
    /// 进度百分比（0-100）
    /// </summary>
    public int Percentage { get; set; }

    /// <summary>
    /// 状态描述
    /// </summary>
    public string Status { get; set; } = string.Empty;

    /// <summary>
    /// 已处理的文件数
    /// </summary>
    public int ProcessedCount => DeletedCount + FailedCount;
}
