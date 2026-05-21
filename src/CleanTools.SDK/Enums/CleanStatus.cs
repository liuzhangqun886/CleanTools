namespace CleanTools.SDK.Enums;

/// <summary>
/// 清理状态
/// </summary>
public enum CleanStatus
{
    /// <summary>
    /// 未开始
    /// </summary>
    NotStarted,

    /// <summary>
    /// 正在清理
    /// </summary>
    Cleaning,

    /// <summary>
    /// 已完成
    /// </summary>
    Completed,

    /// <summary>
    /// 已取消
    /// </summary>
    Cancelled,

    /// <summary>
    /// 失败
    /// </summary>
    Failed
}
