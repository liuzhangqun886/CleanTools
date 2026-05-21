namespace CleanTools.Plugins.Browser.Protection;

/// <summary>
/// 备份信息
/// </summary>
public class BackupInfo
{
    /// <summary>
    /// 备份ID
    /// </summary>
    public string Id { get; set; } = Guid.NewGuid().ToString("N")[..8];

    /// <summary>
    /// 浏览器ID
    /// </summary>
    public string BrowserId { get; set; } = string.Empty;

    /// <summary>
    /// 备份类型
    /// </summary>
    public BackupType Type { get; set; }

    /// <summary>
    /// 创建时间
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    /// <summary>
    /// 过期时间
    /// </summary>
    public DateTime ExpiresAt { get; set; }

    /// <summary>
    /// 备份文件路径
    /// </summary>
    public string FilePath { get; set; } = string.Empty;

    /// <summary>
    /// 备份大小（字节）
    /// </summary>
    public long Size { get; set; }

    /// <summary>
    /// 备份描述
    /// </summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// 是否已过期
    /// </summary>
    public bool IsExpired => DateTime.Now > ExpiresAt;

    /// <summary>
    /// 备份文件是否存在
    /// </summary>
    public bool FileExists => File.Exists(FilePath);
}
