namespace CleanTools.SDK.Services.FileService.Models;

/// <summary>
/// 扫描批次（用于流式返回扫描结果）
/// </summary>
public class ScanBatch
{
    /// <summary>
    /// 批次中的文件项
    /// </summary>
    public List<FileItem> Items { get; set; } = new();

    /// <summary>
    /// 批次编号
    /// </summary>
    public int BatchNumber { get; set; }

    /// <summary>
    /// 批次中文件的总大小
    /// </summary>
    public long TotalSizeInBatch { get; set; }

    /// <summary>
    /// 当前正在扫描的目录
    /// </summary>
    public string CurrentDirectory { get; set; } = string.Empty;

    /// <summary>
    /// 批次中的文件数量
    /// </summary>
    public int Count => Items.Count;

    /// <summary>
    /// 是否是最后一个批次
    /// </summary>
    public bool IsLastBatch { get; set; }
}
