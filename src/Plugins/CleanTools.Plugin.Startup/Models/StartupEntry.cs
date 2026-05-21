namespace CleanTools.Plugins.Startup.Models;

/// <summary>
/// 启动项来源类型
/// </summary>
public enum StartupEntrySource
{
    /// <summary>HKCU\Software\Microsoft\Windows\CurrentVersion\Run</summary>
    RegistryCurrentUser,
    /// <summary>HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Run</summary>
    RegistryLocalMachine,
    /// <summary>%APPDATA%\Microsoft\Windows\Start Menu\Programs\Startup</summary>
    StartupFolderUser,
    /// <summary>%ProgramData%\Microsoft\Windows\Start Menu\Programs\Startup</summary>
    StartupFolderAllUsers
}

/// <summary>
/// 无效原因
/// </summary>
public enum InvalidReason
{
    /// <summary>程序文件不存在</summary>
    FileNotFound,
    /// <summary>快捷方式目标不存在</summary>
    ShortcutTargetNotFound,
    /// <summary>路径为空或格式无效</summary>
    InvalidPath
}

/// <summary>
/// 开机启动项记录
/// </summary>
public class StartupEntry
{
    /// <summary>注册表值名称或文件名</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>完整命令行（注册表值）或快捷方式路径（启动文件夹）</summary>
    public string Command { get; set; } = string.Empty;

    /// <summary>解析后的可执行文件路径（去除参数后）</summary>
    public string ExecutablePath { get; set; } = string.Empty;

    /// <summary>来源</summary>
    public StartupEntrySource Source { get; set; }

    /// <summary>注册表键路径（仅注册表来源有效）</summary>
    public string RegistryKeyPath { get; set; } = string.Empty;

    /// <summary>快捷方式文件路径（仅启动文件夹来源有效）</summary>
    public string ShortcutPath { get; set; } = string.Empty;

    /// <summary>无效原因</summary>
    public InvalidReason Reason { get; set; }

    /// <summary>来源描述（用于 UI 展示）</summary>
    public string SourceDescription => Source switch
    {
        StartupEntrySource.RegistryCurrentUser => "注册表（当前用户）",
        StartupEntrySource.RegistryLocalMachine => "注册表（所有用户）",
        StartupEntrySource.StartupFolderUser => "启动文件夹（当前用户）",
        StartupEntrySource.StartupFolderAllUsers => "启动文件夹（所有用户）",
        _ => "未知"
    };
}
