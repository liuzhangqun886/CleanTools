namespace CleanTools.Plugins.Browser.Protection;

/// <summary>
/// 数据保护服务接口
/// </summary>
public interface IDataProtectionService
{
    /// <summary>
    /// 创建备份
    /// </summary>
    Task<BackupInfo?> CreateBackupAsync(string browserId, BackupType type);

    /// <summary>
    /// 恢复备份
    /// </summary>
    Task<bool> RestoreBackupAsync(string backupId);

    /// <summary>
    /// 获取所有备份
    /// </summary>
    Task<IEnumerable<BackupInfo>> GetBackupsAsync();

    /// <summary>
    /// 获取指定浏览器的备份
    /// </summary>
    Task<IEnumerable<BackupInfo>> GetBackupsAsync(string browserId);

    /// <summary>
    /// 删除备份
    /// </summary>
    Task<bool> DeleteBackupAsync(string backupId);

    /// <summary>
    /// 清理过期备份
    /// </summary>
    Task CleanExpiredBackupsAsync();

    /// <summary>
    /// 添加域名到白名单
    /// </summary>
    Task AddToWhitelistAsync(string domain);

    /// <summary>
    /// 从白名单移除域名
    /// </summary>
    Task RemoveFromWhitelistAsync(string domain);

    /// <summary>
    /// 获取白名单
    /// </summary>
    Task<IEnumerable<string>> GetWhitelistAsync();

    /// <summary>
    /// 检查域名是否在白名单中
    /// </summary>
    bool IsWhitelisted(string domain);
}
