namespace CleanTools.Plugins.RogueSoftware.Models;

/// <summary>
/// 流氓软件项目类型
/// </summary>
public enum RogueItemType
{
    /// <summary>运行中的进程</summary>
    Process,

    /// <summary>系统服务</summary>
    Service,

    /// <summary>计划任务</summary>
    ScheduledTask,

    /// <summary>内核驱动</summary>
    Driver,

    /// <summary>注册表启动项</summary>
    RegistryStartup,

    /// <summary>文件</summary>
    File,

    /// <summary>目录</summary>
    Folder,

    /// <summary>已安装程序</summary>
    Application
}
