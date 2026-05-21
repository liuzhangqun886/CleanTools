namespace CleanTools.Plugins.Registry.Models;

/// <summary>
/// 注册表问题类型
/// </summary>
public enum RegistryIssueCategory
{
    /// <summary>MUI 缓存中指向已不存在程序的引用</summary>
    MuiCache,
    /// <summary>共享 DLL 计数表中路径已不存在的条目</summary>
    SharedDlls,
    /// <summary>App Paths 中指向已不存在可执行文件的子键</summary>
    AppPaths,
    /// <summary>帮助文件注册中路径已不存在的条目</summary>
    HelpFiles
}

/// <summary>
/// 单个注册表问题条目
/// </summary>
public class RegistryIssue
{
    /// <summary>完整注册表键路径（含根键，如 HKEY_LOCAL_MACHINE\...）</summary>
    public string KeyPath { get; set; } = string.Empty;

    /// <summary>值名称（null 表示删除整个键，非 null 表示只删除该值）</summary>
    public string? ValueName { get; set; }

    /// <summary>当前值（用于展示）</summary>
    public string? CurrentValue { get; set; }

    /// <summary>展示名称</summary>
    public string DisplayName { get; set; } = string.Empty;

    /// <summary>问题类别</summary>
    public RegistryIssueCategory Category { get; set; }

    /// <summary>问题描述</summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>类别中文名（用于分组展示）</summary>
    public string CategoryDisplayName => Category switch
    {
        RegistryIssueCategory.MuiCache => "MUI 缓存",
        RegistryIssueCategory.SharedDlls => "共享 DLL 引用",
        RegistryIssueCategory.AppPaths => "应用程序路径",
        RegistryIssueCategory.HelpFiles => "帮助文件引用",
        _ => "未知"
    };
}
