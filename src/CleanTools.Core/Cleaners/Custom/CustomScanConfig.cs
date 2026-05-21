namespace CleanTools.Core.Cleaners.Custom;

/// <summary>
/// 自定义扫描配置
/// </summary>
public class CustomScanConfig
{
    /// <summary>
    /// 配置名称
    /// </summary>
    public string Name { get; set; } = "自定义扫描";

    /// <summary>
    /// 扫描路径列表
    /// </summary>
    public List<string> ScanPaths { get; set; } = new();

    /// <summary>
    /// 文件模式列表（如 *.tmp, *.log）
    /// </summary>
    public List<string> FilePatterns { get; set; } = new() { "*.tmp", "*.log", "*.bak" };

    /// <summary>
    /// 是否包含子目录
    /// </summary>
    public bool IncludeSubdirectories { get; set; } = true;

    /// <summary>
    /// 最小文件年龄（天）
    /// </summary>
    public int? MinAgeDays { get; set; }

    /// <summary>
    /// 最大文件年龄（天）
    /// </summary>
    public int? MaxAgeDays { get; set; }

    /// <summary>
    /// 最小文件大小（字节）
    /// </summary>
    public long? MinSizeBytes { get; set; }

    /// <summary>
    /// 最大文件大小（字节）
    /// </summary>
    public long? MaxSizeBytes { get; set; }

    /// <summary>
    /// 排除模式列表
    /// </summary>
    public List<string> ExcludePatterns { get; set; } = new();

    /// <summary>
    /// 是否已配置
    /// </summary>
    public bool IsConfigured => ScanPaths.Count > 0;
}
