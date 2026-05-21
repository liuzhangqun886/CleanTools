using System.Text.Json.Serialization;

namespace CleanTools.SDK.Models;

/// <summary>
/// 插件清单（plugin.json）
/// </summary>
public class PluginManifest
{
    /// <summary>
    /// 插件唯一标识符（格式：com.author.pluginname）
    /// </summary>
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    /// <summary>
    /// 插件名称
    /// </summary>
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// 插件版本（遵循 SemVer）
    /// </summary>
    [JsonPropertyName("version")]
    public string Version { get; set; } = string.Empty;

    /// <summary>
    /// 作者
    /// </summary>
    [JsonPropertyName("author")]
    public string Author { get; set; } = string.Empty;

    /// <summary>
    /// 描述
    /// </summary>
    [JsonPropertyName("description")]
    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// 网站
    /// </summary>
    [JsonPropertyName("website")]
    public string? Website { get; set; }

    /// <summary>
    /// 许可证
    /// </summary>
    [JsonPropertyName("license")]
    public string License { get; set; } = "MIT";

    /// <summary>
    /// 来源类型
    /// </summary>
    [JsonPropertyName("source")]
    public ModuleSource Source { get; set; } = ModuleSource.Community;

    /// <summary>
    /// 兼容性要求
    /// </summary>
    [JsonPropertyName("compatibility")]
    public CompatibilityInfo Compatibility { get; set; } = new();

    /// <summary>
    /// 程序集信息
    /// </summary>
    [JsonPropertyName("assembly")]
    public AssemblyInfo Assembly { get; set; } = new();

    /// <summary>
    /// 依赖项
    /// </summary>
    [JsonPropertyName("dependencies")]
    public List<DependencyInfo> Dependencies { get; set; } = new();

    /// <summary>
    /// 权限声明
    /// </summary>
    [JsonPropertyName("permissions")]
    public PluginPermissions Permissions { get; set; } = new();

    /// <summary>
    /// 分类
    /// </summary>
    [JsonPropertyName("category")]
    public string Category { get; set; } = "cleaner";

    /// <summary>
    /// 图标文件
    /// </summary>
    [JsonPropertyName("icon")]
    public string? Icon { get; set; }

    /// <summary>
    /// 截图文件
    /// </summary>
    [JsonPropertyName("screenshots")]
    public List<string> Screenshots { get; set; } = new();

    /// <summary>
    /// 设置信息
    /// </summary>
    [JsonPropertyName("settings")]
    public SettingsInfo? Settings { get; set; }
    
    /// <summary>
    /// 清理项定义（用于目录清理型插件）
    /// </summary>
    [JsonPropertyName("cleanItems")]
    public List<CleanItemDefinition>? CleanItems { get; set; }
    
    /// <summary>
    /// 标签
    /// </summary>
    [JsonPropertyName("tags")]
    public List<string> Tags { get; set; } = new();

    /// <summary>
    /// 默认启用状态
    /// </summary>
    [JsonPropertyName("enabled")]
    public bool Enabled { get; set; } = true;
}

/// <summary>
/// 兼容性信息
/// </summary>
public class CompatibilityInfo
{
    /// <summary>
    /// 最小宿主版本
    /// </summary>
    [JsonPropertyName("minHostVersion")]
    public string MinHostVersion { get; set; } = "1.0.0";

    /// <summary>
    /// 最大宿主版本
    /// </summary>
    [JsonPropertyName("maxHostVersion")]
    public string? MaxHostVersion { get; set; }
}

/// <summary>
/// 程序集信息
/// </summary>
public class AssemblyInfo
{
    /// <summary>
    /// 主程序集文件
    /// </summary>
    [JsonPropertyName("main")]
    public string Main { get; set; } = string.Empty;

    /// <summary>
    /// 入口类（完整类型名）
    /// </summary>
    [JsonPropertyName("entryClass")]
    public string EntryClass { get; set; } = string.Empty;
}

/// <summary>
/// 依赖项信息
/// </summary>
public class DependencyInfo
{
    /// <summary>
    /// 依赖包名称
    /// </summary>
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// 版本
    /// </summary>
    [JsonPropertyName("version")]
    public string Version { get; set; } = string.Empty;
}

/// <summary>
/// 插件权限声明
/// </summary>
public class PluginPermissions
{
    /// <summary>
    /// 文件系统权限
    /// </summary>
    [JsonPropertyName("filesystem")]
    public FileSystemPermissions FileSystem { get; set; } = new();

    /// <summary>
    /// 注册表权限
    /// </summary>
    [JsonPropertyName("registry")]
    public RegistryPermissions Registry { get; set; } = new();

    /// <summary>
    /// 网络权限
    /// </summary>
    [JsonPropertyName("network")]
    public NetworkPermissions Network { get; set; } = new();

    /// <summary>
    /// 系统权限
    /// </summary>
    [JsonPropertyName("system")]
    public SystemPermissions System { get; set; } = new();
}

/// <summary>
/// 文件系统权限
/// </summary>
public class FileSystemPermissions
{
    [JsonPropertyName("read")]
    public bool Read { get; set; }

    [JsonPropertyName("write")]
    public bool Write { get; set; }

    [JsonPropertyName("delete")]
    public bool Delete { get; set; }

    [JsonPropertyName("paths")]
    public List<string> Paths { get; set; } = new();
}

/// <summary>
/// 注册表权限
/// </summary>
public class RegistryPermissions
{
    [JsonPropertyName("read")]
    public bool Read { get; set; }

    [JsonPropertyName("write")]
    public bool Write { get; set; }

    [JsonPropertyName("keys")]
    public List<string> Keys { get; set; } = new();
}

/// <summary>
/// 网络权限
/// </summary>
public class NetworkPermissions
{
    [JsonPropertyName("enabled")]
    public bool Enabled { get; set; }

    [JsonPropertyName("allowedDomains")]
    public List<string>? AllowedDomains { get; set; }
}

/// <summary>
/// 系统权限
/// </summary>
public class SystemPermissions
{
    [JsonPropertyName("processInfo")]
    public bool ProcessInfo { get; set; }

    [JsonPropertyName("serviceControl")]
    public bool ServiceControl { get; set; }

    [JsonPropertyName("environmentVariables")]
    public bool EnvironmentVariables { get; set; }
}

/// <summary>
/// 设置信息
/// </summary>
public class SettingsInfo
{
    [JsonPropertyName("configFile")]
    public string? ConfigFile { get; set; }

    [JsonPropertyName("settingsPage")]
    public string? SettingsPage { get; set; }
}
