namespace CleanTools.SDK.Models;

/// <summary>
/// 软件信息
/// </summary>
public class SoftwareInfo
{
    /// <summary>
    /// 软件名称
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// 软件显示名称
    /// </summary>
    public string DisplayName { get; set; } = string.Empty;

    /// <summary>
    /// 软件安装路径
    /// </summary>
    public string? InstallPath { get; set; }

    /// <summary>
    /// 默认缓存路径
    /// </summary>
    public string DefaultCachePath { get; set; } = string.Empty;

    /// <summary>
    /// 注册表路径（用于检测安装）
    /// </summary>
    public List<string> RegistryPaths { get; set; } = new();

    /// <summary>
    /// 配置文件路径模式
    /// </summary>
    public List<string> ConfigFilePatterns { get; set; } = new();

    /// <summary>
    /// 进程名称（用于检测是否运行）
    /// </summary>
    public List<string> ProcessNames { get; set; } = new();

    /// <summary>
    /// 软件版本
    /// </summary>
    public string? Version { get; set; }

    /// <summary>
    /// 是否已安装
    /// </summary>
    public bool IsInstalled { get; set; }

    /// <summary>
    /// 是否正在运行
    /// </summary>
    public bool IsRunning { get; set; }
}
