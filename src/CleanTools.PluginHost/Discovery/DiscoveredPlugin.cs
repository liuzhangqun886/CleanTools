using CleanTools.SDK.Models;

namespace CleanTools.PluginHost.Discovery;

/// <summary>
/// 发现的插件信息
/// </summary>
public class DiscoveredPlugin
{
    /// <summary>
    /// 插件目录路径
    /// </summary>
    public required string Directory { get; init; }

    /// <summary>
    /// 插件清单（如果解析成功）
    /// </summary>
    public PluginManifest? Manifest { get; init; }

    /// <summary>
    /// 插件来源类型
    /// </summary>
    public ModuleSource Source { get; init; }

    /// <summary>
    /// 是否有效（通过验证）
    /// </summary>
    public bool IsValid { get; init; }

    /// <summary>
    /// 验证错误列表
    /// </summary>
    public List<string> ValidationErrors { get; init; } = new();

    /// <summary>
    /// plugin.json 文件路径
    /// </summary>
    public string ManifestPath => Path.Combine(Directory, "plugin.json");

    /// <summary>
    /// 插件ID（如果清单有效）
    /// </summary>
    public string? PluginId => Manifest?.Id;

    /// <summary>
    /// 插件名称（如果清单有效）
    /// </summary>
    public string? PluginName => Manifest?.Name;

    /// <summary>
    /// 插件版本（如果清单有效）
    /// </summary>
    public string? PluginVersion => Manifest?.Version;

    /// <summary>
    /// 创建有效的发现插件
    /// </summary>
    public static DiscoveredPlugin CreateValid(string directory, PluginManifest manifest, ModuleSource source)
    {
        return new DiscoveredPlugin
        {
            Directory = directory,
            Manifest = manifest,
            Source = source,
            IsValid = true,
            ValidationErrors = new List<string>()
        };
    }

    /// <summary>
    /// 创建无效的发现插件
    /// </summary>
    public static DiscoveredPlugin CreateInvalid(string directory, ModuleSource source, IEnumerable<string> errors)
    {
        return new DiscoveredPlugin
        {
            Directory = directory,
            Manifest = null,
            Source = source,
            IsValid = false,
            ValidationErrors = errors.ToList()
        };
    }

    /// <summary>
    /// 创建带验证错误的发现插件
    /// </summary>
    public static DiscoveredPlugin CreateWithErrors(string directory, PluginManifest manifest, ModuleSource source, IEnumerable<string> errors)
    {
        var errorList = errors.ToList();
        return new DiscoveredPlugin
        {
            Directory = directory,
            Manifest = manifest,
            Source = source,
            IsValid = errorList.Count == 0,
            ValidationErrors = errorList
        };
    }
}
