namespace CleanTools.SDK.Enums;

/// <summary>
/// 清理项类型
/// </summary>
public enum CleanItemType
{
    /// <summary>
    /// 文件
    /// </summary>
    File,

    /// <summary>
    /// 文件夹
    /// </summary>
    Folder,

    /// <summary>
    /// 目录（Folder 的别名）
    /// </summary>
    Directory = Folder,

    /// <summary>
    /// 注册表项
    /// </summary>
    RegistryKey,

    /// <summary>
    /// 注册表值
    /// </summary>
    RegistryValue,

    /// <summary>
    /// 自定义
    /// </summary>
    Custom,

    /// <summary>
    /// 应用程序
    /// </summary>
    Application
}
