using CleanTools.SDK.Enums;

namespace CleanTools.SDK.Models;

/// <summary>
/// 扫描结果
/// </summary>
public class ScanResult
{
    /// <summary>
    /// 扫描项列表
    /// </summary>
    public List<CleanItem> Items { get; set; } = new();

    /// <summary>
    /// 总大小（字节）
    /// </summary>
    public long TotalSize { get; set; }

    /// <summary>
    /// 扫描状态
    /// </summary>
    public ScanStatus Status { get; set; } = ScanStatus.NotStarted;

    /// <summary>
    /// 是否成功
    /// </summary>
    public bool Success { get; set; }

    /// <summary>
    /// 消息
    /// </summary>
    public string Message { get; set; } = string.Empty;

    /// <summary>
    /// 错误信息
    /// </summary>
    public string? ErrorMessage { get; set; }

    /// <summary>
    /// 错误列表
    /// </summary>
    public IEnumerable<string> Errors { get; set; } = Array.Empty<string>();

    /// <summary>
    /// 扫描开始时间
    /// </summary>
    public DateTime? StartTime { get; set; }

    /// <summary>
    /// 扫描结束时间
    /// </summary>
    public DateTime? EndTime { get; set; }

    /// <summary>
    /// 扫描耗时
    /// </summary>
    public TimeSpan? Duration => EndTime.HasValue && StartTime.HasValue
        ? EndTime.Value - StartTime.Value
        : null;
}
