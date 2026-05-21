namespace CleanTools.SDK.Enums;

/// <summary>
/// 规则类型
/// </summary>
public enum RuleType
{
    /// <summary>
    /// 文件路径匹配
    /// </summary>
    FilePath,

    /// <summary>
    /// Everything 查询
    /// </summary>
    EverythingQuery,

    /// <summary>
    /// 注册表路径
    /// </summary>
    Registry,

    /// <summary>
    /// 文件夹大小
    /// </summary>
    FolderSize,

    /// <summary>
    /// 自定义逻辑
    /// </summary>
    Custom
}
