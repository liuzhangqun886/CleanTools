namespace CleanTools.Plugins.Uninstaller.Models;

/// <summary>
/// 孤立原因
/// </summary>
public enum OrphanReason
{
    /// <summary>安装目录不存在</summary>
    InstallLocationNotFound,
    /// <summary>卸载程序文件不存在</summary>
    UninstallStringInvalid,
    /// <summary>安装目录和卸载程序都不存在</summary>
    BothInvalid
}

/// <summary>
/// 已安装软件的注册表记录
/// </summary>
public class InstalledSoftware
{
    /// <summary>注册表键名（子键名称）</summary>
    public string RegistryKeyName { get; set; } = string.Empty;

    /// <summary>完整注册表键路径（用于删除）</summary>
    public string FullRegistryKeyPath { get; set; } = string.Empty;

    /// <summary>显示名称（DisplayName）</summary>
    public string DisplayName { get; set; } = string.Empty;

    /// <summary>版本（DisplayVersion）</summary>
    public string Version { get; set; } = string.Empty;

    /// <summary>发布商（Publisher）</summary>
    public string Publisher { get; set; } = string.Empty;

    /// <summary>安装目录（InstallLocation）</summary>
    public string InstallLocation { get; set; } = string.Empty;

    /// <summary>卸载命令（UninstallString）</summary>
    public string UninstallString { get; set; } = string.Empty;

    /// <summary>安装日期（InstallDate, 格式 YYYYMMDD）</summary>
    public string InstallDate { get; set; } = string.Empty;

    /// <summary>估计大小（KB）</summary>
    public long EstimatedSizeKb { get; set; }

    /// <summary>孤立原因</summary>
    public OrphanReason Reason { get; set; }

    /// <summary>孤立原因描述（用于 UI）</summary>
    public string ReasonDescription => Reason switch
    {
        OrphanReason.InstallLocationNotFound => $"安装目录不存在: {InstallLocation}",
        OrphanReason.UninstallStringInvalid => $"卸载程序不存在: {ExtractExePath(UninstallString)}",
        OrphanReason.BothInvalid => "安装目录和卸载程序均不存在",
        _ => "未知原因"
    };

    private static string ExtractExePath(string uninstallString)
    {
        if (string.IsNullOrEmpty(uninstallString)) return "(空)";
        if (uninstallString.StartsWith("\""))
        {
            var end = uninstallString.IndexOf('"', 1);
            return end > 1 ? uninstallString.Substring(1, end - 1) : uninstallString;
        }
        var space = uninstallString.IndexOf(' ');
        return space > 0 ? uninstallString.Substring(0, space) : uninstallString;
    }
}
