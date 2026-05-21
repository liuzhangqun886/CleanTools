namespace CleanTools.SDK.Services.FileService.Models;

/// <summary>
/// 文件操作错误分类
/// </summary>
public enum ErrorCategory
{
    /// <summary>
    /// 权限被拒绝
    /// </summary>
    PermissionDenied,

    /// <summary>
    /// 文件正在使用中
    /// </summary>
    FileInUse,

    /// <summary>
    /// 文件未找到
    /// </summary>
    FileNotFound,

    /// <summary>
    /// 路径过长
    /// </summary>
    PathTooLong,

    /// <summary>
    /// 白名单保护
    /// </summary>
    WhitelistProtected,

    /// <summary>
    /// 未知错误
    /// </summary>
    Unknown
}
