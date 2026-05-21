namespace CleanTools.SDK.Enums;

/// <summary>
/// 扫描状态
/// </summary>
public enum ScanStatus
{
    /// <summary>
    /// 未开始
    /// </summary>
    NotStarted,

    /// <summary>
    /// 正在扫描
    /// </summary>
    Scanning,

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
