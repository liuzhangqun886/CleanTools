namespace CleanTools.SDK.Services.FileService.Models;

/// <summary>
/// 驱动器类型（用于动态调整并行度）
/// </summary>
public enum StorageDriveType
{
    /// <summary>
    /// 固态硬盘
    /// </summary>
    SSD,

    /// <summary>
    /// 机械硬盘
    /// </summary>
    HDD,

    /// <summary>
    /// 网络驱动器
    /// </summary>
    Network,

    /// <summary>
    /// 未知类型
    /// </summary>
    Unknown
}
