namespace CleanTools.SDK.Models;

/// <summary>
/// 清理进度
/// </summary>
public class CleanProgress
{
    /// <summary>
    /// 当前文件
    /// </summary>
    public string CurrentFile { get; set; } = string.Empty;

    /// <summary>
    /// 已处理的项数
    /// </summary>
    public int ProcessedItems { get; set; }

    /// <summary>
    /// 总项数
    /// </summary>
    public int TotalItems { get; set; }

    /// <summary>
    /// 已释放的空间（字节）
    /// </summary>
    public long FreedSpace { get; set; }

    /// <summary>
    /// 百分比（0-100）
    /// </summary>
    public int Percentage { get; set; }

    /// <summary>
    /// 状态消息
    /// </summary>
    public string Status { get; set; } = string.Empty;
}
