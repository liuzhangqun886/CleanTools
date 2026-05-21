using CleanTools.Plugins.Browser.Detection;
using Microsoft.Extensions.Logging;

namespace CleanTools.Plugins.Browser.Protection;

/// <summary>
/// 数据保护服务实现
/// </summary>
public class DataProtectionService : IDataProtectionService
{
    private readonly BackupManager _backupManager;
    private readonly CookieWhitelist _whitelist;
    private readonly IBrowserDetector? _browserDetector;
    private readonly ILogger<DataProtectionService>? _logger;

    public DataProtectionService(
        BackupManager? backupManager = null,
        CookieWhitelist? whitelist = null,
        IBrowserDetector? browserDetector = null,
        ILogger<DataProtectionService>? logger = null)
    {
        _backupManager = backupManager ?? new BackupManager();
        _whitelist = whitelist ?? new CookieWhitelist();
        _browserDetector = browserDetector;
        _logger = logger;
    }

    public async Task<BackupInfo?> CreateBackupAsync(string browserId, BackupType type)
    {
        var browser = GetBrowserInfo(browserId);
        if (browser == null)
        {
            _logger?.LogWarning("未找到浏览器: {BrowserId}", browserId);
            return null;
        }

        return await _backupManager.CreateBackupAsync(browser, type);
    }

    public async Task<bool> RestoreBackupAsync(string backupId)
    {
        var backup = _backupManager.GetAllBackups().FirstOrDefault(b => b.Id == backupId);
        if (backup == null)
        {
            _logger?.LogWarning("备份不存在: {BackupId}", backupId);
            return false;
        }

        var browser = GetBrowserInfo(backup.BrowserId);
        if (browser == null)
        {
            _logger?.LogWarning("未找到浏览器: {BrowserId}", backup.BrowserId);
            return false;
        }

        return await _backupManager.RestoreBackupAsync(backupId, browser);
    }

    public Task<IEnumerable<BackupInfo>> GetBackupsAsync()
    {
        return Task.FromResult(_backupManager.GetAllBackups());
    }

    public Task<IEnumerable<BackupInfo>> GetBackupsAsync(string browserId)
    {
        return Task.FromResult(_backupManager.GetBackups(browserId));
    }

    public Task<bool> DeleteBackupAsync(string backupId)
    {
        return Task.FromResult(_backupManager.DeleteBackup(backupId));
    }

    public Task CleanExpiredBackupsAsync()
    {
        _backupManager.CleanExpiredBackups();
        return Task.CompletedTask;
    }

    public Task AddToWhitelistAsync(string domain)
    {
        _whitelist.Add(domain);
        return Task.CompletedTask;
    }

    public Task RemoveFromWhitelistAsync(string domain)
    {
        _whitelist.Remove(domain);
        return Task.CompletedTask;
    }

    public Task<IEnumerable<string>> GetWhitelistAsync()
    {
        return Task.FromResult(_whitelist.GetAll());
    }

    public bool IsWhitelisted(string domain)
    {
        return _whitelist.IsWhitelisted(domain);
    }

    private BrowserInfo? GetBrowserInfo(string browserId)
    {
        if (_browserDetector == null)
        {
            // 创建基本的 BrowserInfo
            return new BrowserInfo
            {
                Id = browserId,
                Name = browserId,
                Engine = BrowserEngine.Chromium
            };
        }

        var browsers = _browserDetector.DetectInstalledBrowsers();
        return browsers.TryGetValue(browserId, out var browser) ? browser : null;
    }
}
