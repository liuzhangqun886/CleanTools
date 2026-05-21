namespace CleanTools.SDK.Enums;

/// <summary>
/// 插件权限
/// </summary>
[Flags]
public enum PluginPermission
{
    /// <summary>
    /// 无权限
    /// </summary>
    None = 0,

    /// <summary>
    /// 读取文件系统
    /// </summary>
    FileSystemRead = 1 << 0,

    /// <summary>
    /// 写入文件系统
    /// </summary>
    FileSystemWrite = 1 << 1,

    /// <summary>
    /// 删除文件
    /// </summary>
    FileSystemDelete = 1 << 2,

    /// <summary>
    /// 读取注册表
    /// </summary>
    RegistryRead = 1 << 3,

    /// <summary>
    /// 写入注册表
    /// </summary>
    RegistryWrite = 1 << 4,

    /// <summary>
    /// 使用 Everything 搜索
    /// </summary>
    EverythingSearch = 1 << 5,

    /// <summary>
    /// 网络访问
    /// </summary>
    NetworkAccess = 1 << 6,

    /// <summary>
    /// 进程访问
    /// </summary>
    ProcessAccess = 1 << 7,

    /// <summary>
    /// 系统信息
    /// </summary>
    SystemInfo = 1 << 8,

    /// <summary>
    /// 所有权限
    /// </summary>
    All = FileSystemRead | FileSystemWrite | FileSystemDelete |
          RegistryRead | RegistryWrite | EverythingSearch |
          NetworkAccess | ProcessAccess | SystemInfo
}
