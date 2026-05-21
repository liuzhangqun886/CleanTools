namespace CleanTools.SDK.Models;

/// <summary>
/// 扫描进度
/// </summary>
public class ScanProgress
{
    /// <summary>
    /// 当前文件
    /// </summary>
    public string CurrentFile { get; set; } = string.Empty;

    /// <summary>
    /// 已处理的文件数
    /// </summary>
    public int ProcessedFiles { get; set; }

    /// <summary>
    /// 总文件数（如果已知）
    /// </summary>
    public int? TotalFiles { get; set; }

    /// <summary>
    /// 找到的项数
    /// </summary>
    public int ItemsFound { get; set; }

    /// <summary>
    /// 百分比（0-100）
    /// </summary>
    public int Percentage { get; set; }

    /// <summary>
    /// 状态消息
    /// </summary>
    public string Status { get; set; } = string.Empty;

    /// <summary>
    /// 当前扫描路径
    /// </summary>
    public string? CurrentPath { get; set; }

    /// <summary>
    /// 已处理的项数
    /// </summary>
    public int ProcessedItems { get; set; }

    /// <summary>
    /// 总项数
    /// </summary>
    public int TotalItems { get; set; }
}
