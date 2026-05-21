namespace CleanTools.Core.Configuration;

/// <summary>
/// CleanTools 配置选项
/// </summary>
public class CleanToolsOptions
{
    /// <summary>
    /// 配置节名称
    /// </summary>
    public const string SectionName = "CleanTools";

    /// <summary>
    /// Everything 配置
    /// </summary>
    public EverythingOptions Everything { get; set; } = new();

    /// <summary>
    /// 扫描配置
    /// </summary>
    public ScanOptions Scan { get; set; } = new();

    /// <summary>
    /// 清理配置
    /// </summary>
    public CleanOptions Clean { get; set; } = new();

    /// <summary>
    /// 日志配置
    /// </summary>
    public LoggingOptions Logging { get; set; } = new();

    /// <summary>
    /// UI 配置
    /// </summary>
    public UIOptions UI { get; set; } = new();
}

/// <summary>
/// Everything 配置
/// </summary>
public class EverythingOptions
{
    /// <summary>
    /// 是否启用 Everything
    /// </summary>
    public bool Enabled { get; set; } = true;

    /// <summary>
    /// Everything 安装路径（可选）
    /// </summary>
    public string? InstallPath { get; set; }

    /// <summary>
    /// 搜索超时时间（秒）
    /// </summary>
    public int SearchTimeoutSeconds { get; set; } = 30;

    /// <summary>
    /// 最大搜索结果数
    /// </summary>
    public int MaxResults { get; set; } = 10000;
}

/// <summary>
/// 扫描配置
/// </summary>
public class ScanOptions
{
    /// <summary>
    /// 默认扫描模式
    /// </summary>
    public string DefaultScanMode { get; set; } = "DeepScan";

    /// <summary>
    /// 是否启用智能扫描
    /// </summary>
    public bool EnableSmartScan { get; set; } = true;

    /// <summary>
    /// 扫描超时时间（秒）
    /// </summary>
    public int TimeoutSeconds { get; set; } = 300;

    /// <summary>
    /// 最大并行度
    /// </summary>
    public int MaxParallelism { get; set; } = 4;
}

/// <summary>
/// 清理配置
/// </summary>
public class CleanOptions
{
    /// <summary>
    /// 默认是否移到回收站
    /// </summary>
    public bool MoveToRecycleBin { get; set; } = true;

    /// <summary>
    /// 是否跳过锁定的文件
    /// </summary>
    public bool SkipLockedFiles { get; set; } = true;

    /// <summary>
    /// 是否在清理前备份
    /// </summary>
    public bool BackupBeforeClean { get; set; } = false;

    /// <summary>
    /// 备份目录
    /// </summary>
    public string? BackupDirectory { get; set; }

    /// <summary>
    /// 最大并行度
    /// </summary>
    public int MaxParallelism { get; set; } = 8;
}

/// <summary>
/// 日志配置
/// </summary>
public class LoggingOptions
{
    /// <summary>
    /// 日志级别
    /// </summary>
    public string LogLevel { get; set; } = "Information";

    /// <summary>
    /// 是否启用文件日志
    /// </summary>
    public bool EnableFileLogging { get; set; } = true;

    /// <summary>
    /// 日志文件路径
    /// </summary>
    public string LogFilePath { get; set; } = "logs/cleantools.log";

    /// <summary>
    /// 日志文件最大大小（MB）
    /// </summary>
    public int MaxLogFileSizeMB { get; set; } = 10;

    /// <summary>
    /// 保留的日志文件数量
    /// </summary>
    public int RetainedLogFileCount { get; set; } = 7;
}

/// <summary>
/// UI 配置
/// </summary>
public class UIOptions
{
    /// <summary>
    /// 主题
    /// </summary>
    public string Theme { get; set; } = "Light";

    /// <summary>
    /// 语言
    /// </summary>
    public string Language { get; set; } = "zh-CN";

    /// <summary>
    /// 是否在启动时检查 Everything
    /// </summary>
    public bool CheckEverythingOnStartup { get; set; } = true;

    /// <summary>
    /// 是否显示启动引导
    /// </summary>
    public bool ShowStartupGuide { get; set; } = true;

    /// <summary>
    /// 窗口宽度
    /// </summary>
    public int WindowWidth { get; set; } = 1200;

    /// <summary>
    /// 窗口高度
    /// </summary>
    public int WindowHeight { get; set; } = 800;
}
