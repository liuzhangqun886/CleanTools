using CleanTools.SDK.Enums;

namespace CleanTools.SDK.Models;

/// <summary>
/// 清理结果
/// </summary>
public class CleanResult
{
    /// <summary>
    /// 清理的项数
    /// </summary>
    public int CleanedItems { get; set; }

    /// <summary>
    /// 已删除的项数（别名）
    /// </summary>
    public int DeletedItems
    {
        get => CleanedItems;
        set => CleanedItems = value;
    }

    /// <summary>
    /// 总项数
    /// </summary>
    public int TotalItems { get; set; }

    /// <summary>
    /// 释放的空间（字节）
    /// </summary>
    public long FreedSpace { get; set; }

    /// <summary>
    /// 成功清理的项
    /// </summary>
    public List<CleanItem> SuccessItems { get; set; } = new();

    /// <summary>
    /// 失败的项
    /// </summary>
    public List<CleanItem> FailedItems { get; set; } = new();

    /// <summary>
    /// 跳过的项（被锁定、无权限等）
    /// </summary>
    public List<CleanItem> SkippedItems { get; set; } = new();

    /// <summary>
    /// 失败原因详情
    /// </summary>
    public Dictionary<string, string> FailureReasons { get; set; } = new();

    /// <summary>
    /// 清理状态
    /// </summary>
    public CleanStatus Status { get; set; } = CleanStatus.NotStarted;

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
    /// 清理开始时间
    /// </summary>
    public DateTime? StartTime { get; set; }

    /// <summary>
    /// 清理结束时间
    /// </summary>
    public DateTime? EndTime { get; set; }

    /// <summary>
    /// 清理耗时
    /// </summary>
    public TimeSpan? Duration => EndTime.HasValue && StartTime.HasValue
        ? EndTime.Value - StartTime.Value
        : null;

    /// <summary>
    /// 创建成功结果
    /// </summary>
    public static CleanResult CreateSuccess(string message = "清理成功")
    {
        return new CleanResult
        {
            Success = true,
            Status = CleanStatus.Completed,
            Message = message
        };
    }

    /// <summary>
    /// 创建成功结果（带详细信息）
    /// </summary>
    public static CleanResult CreateSuccess(int deletedCount, long freedSpace, string message)
    {
        return new CleanResult
        {
            Success = true,
            Status = CleanStatus.Completed,
            DeletedItems = deletedCount,
            FreedSpace = freedSpace,
            Message = message
        };
    }

    /// <summary>
    /// 创建失败结果
    /// </summary>
    public static CleanResult CreateFailure(string message, string? errorMessage = null)
    {
        return new CleanResult
        {
            Success = false,
            Status = CleanStatus.Failed,
            Message = message,
            ErrorMessage = errorMessage
        };
    }
}
