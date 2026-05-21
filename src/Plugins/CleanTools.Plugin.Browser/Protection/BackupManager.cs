using System.IO.Compression;
using System.Text.Json;
using CleanTools.Plugins.Browser.Detection;
using Microsoft.Extensions.Logging;

namespace CleanTools.Plugins.Browser.Protection;

/// <summary>
/// 备份管理器
/// </summary>
public class BackupManager
{
    private readonly string _backupDir;
    private readonly string _indexPath;
    private readonly ILogger<BackupManager>? _logger;
    private List<BackupInfo> _backups = new();
    private readonly object _lock = new();

    /// <summary>
    /// 默认备份保留天数
    /// </summary>
    private const int DefaultRetentionDays = 30;

    public BackupManager(string? backupDir = null, ILogger<BackupManager>? logger = null)
    {
        _backupDir = backupDir ?? GetDefaultBackupDir();
        _indexPath = Path.Combine(_backupDir, "backup_index.json");
        _logger = logger;
        
        EnsureBackupDirExists();
        LoadIndex();
    }

    private static string GetDefaultBackupDir()
    {
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        return Path.Combine(appData, "CleanTools", "BrowserPlugin", "Backups");
    }

    /// <summary>
    /// 创建备份
    /// </summary>
    public async Task<BackupInfo?> CreateBackupAsync(
        BrowserInfo browser, 
        BackupType type,
        int retentionDays = DefaultRetentionDays)
    {
        try
        {
            var sourcePaths = GetSourcePaths(browser, type);
            if (sourcePaths.Count == 0)
            {
                _logger?.LogWarning("未找到要备份的文件: {Browser}, {Type}", browser.Id, type);
                return null;
            }

            var backupInfo = new BackupInfo
            {
                BrowserId = browser.Id,
                Type = type,
                ExpiresAt = DateTime.Now.AddDays(retentionDays),
                Description = $"{browser.Name} - {GetTypeDescription(type)}"
            };

            var backupFileName = $"{browser.Id}_{type}_{backupInfo.Id}.zip";
            backupInfo.FilePath = Path.Combine(_backupDir, backupFileName);

            // 创建 ZIP 备份
            await CreateZipBackupAsync(sourcePaths, backupInfo.FilePath);

            if (File.Exists(backupInfo.FilePath))
            {
                backupInfo.Size = new FileInfo(backupInfo.FilePath).Length;
                
                lock (_lock)
                {
                    _backups.Add(backupInfo);
                    SaveIndex();
                }

                _logger?.LogInformation("创建备份成功: {BackupId}, {Size} 字节", 
                    backupInfo.Id, backupInfo.Size);
                return backupInfo;
            }

            return null;
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "创建备份失败: {Browser}, {Type}", browser.Id, type);
            return null;
        }
    }

    /// <summary>
    /// 恢复备份
    /// </summary>
    public async Task<bool> RestoreBackupAsync(string backupId, BrowserInfo browser)
    {
        BackupInfo? backup;
        lock (_lock)
        {
            backup = _backups.FirstOrDefault(b => b.Id == backupId);
        }

        if (backup == null)
        {
            _logger?.LogWarning("备份不存在: {BackupId}", backupId);
            return false;
        }

        if (!backup.FileExists)
        {
            _logger?.LogWarning("备份文件不存在: {FilePath}", backup.FilePath);
            return false;
        }

        try
        {
            var targetDir = browser.DataPath;
            if (string.IsNullOrEmpty(targetDir) || !Directory.Exists(targetDir))
            {
                _logger?.LogWarning("目标目录不存在: {Path}", targetDir);
                return false;
            }

            // 解压到临时目录
            var tempDir = Path.Combine(Path.GetTempPath(), $"CleanTools_Restore_{Guid.NewGuid():N}");
            Directory.CreateDirectory(tempDir);

            try
            {
                await Task.Run(() => ZipFile.ExtractToDirectory(backup.FilePath, tempDir, true));

                // 复制文件到目标目录
                foreach (var file in Directory.GetFiles(tempDir, "*", SearchOption.AllDirectories))
                {
                    var relativePath = Path.GetRelativePath(tempDir, file);
                    var targetPath = Path.Combine(targetDir, relativePath);
                    
                    var targetFileDir = Path.GetDirectoryName(targetPath);
                    if (!string.IsNullOrEmpty(targetFileDir) && !Directory.Exists(targetFileDir))
                        Directory.CreateDirectory(targetFileDir);

                    File.Copy(file, targetPath, true);
                }

                _logger?.LogInformation("恢复备份成功: {BackupId}", backupId);
                return true;
            }
            finally
            {
                // 清理临时目录
                if (Directory.Exists(tempDir))
                    Directory.Delete(tempDir, true);
            }
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "恢复备份失败: {BackupId}", backupId);
            return false;
        }
    }

    /// <summary>
    /// 获取所有备份
    /// </summary>
    public IEnumerable<BackupInfo> GetAllBackups()
    {
        lock (_lock)
        {
            return _backups.ToList();
        }
    }

    /// <summary>
    /// 获取指定浏览器的备份
    /// </summary>
    public IEnumerable<BackupInfo> GetBackups(string browserId)
    {
        lock (_lock)
        {
            return _backups.Where(b => b.BrowserId == browserId).ToList();
        }
    }

    /// <summary>
    /// 删除备份
    /// </summary>
    public bool DeleteBackup(string backupId)
    {
        lock (_lock)
        {
            var backup = _backups.FirstOrDefault(b => b.Id == backupId);
            if (backup == null) return false;

            try
            {
                if (File.Exists(backup.FilePath))
                    File.Delete(backup.FilePath);

                _backups.Remove(backup);
                SaveIndex();

                _logger?.LogInformation("删除备份成功: {BackupId}", backupId);
                return true;
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "删除备份失败: {BackupId}", backupId);
                return false;
            }
        }
    }

    /// <summary>
    /// 清理过期备份
    /// </summary>
    public int CleanExpiredBackups()
    {
        var expiredBackups = new List<BackupInfo>();
        
        lock (_lock)
        {
            expiredBackups = _backups.Where(b => b.IsExpired).ToList();
        }

        int cleaned = 0;
        foreach (var backup in expiredBackups)
        {
            if (DeleteBackup(backup.Id))
                cleaned++;
        }

        _logger?.LogInformation("清理了 {Count} 个过期备份", cleaned);
        return cleaned;
    }

    private Dictionary<string, string> GetSourcePaths(BrowserInfo browser, BackupType type)
    {
        var paths = new Dictionary<string, string>();
        var dataPath = browser.DataPath;

        if (string.IsNullOrEmpty(dataPath) || !Directory.Exists(dataPath))
            return paths;

        var isChromium = browser.Engine == BrowserEngine.Chromium;

        if (type == BackupType.Bookmarks || type == BackupType.All)
        {
            var bookmarksPath = isChromium
                ? Path.Combine(dataPath, "Default", "Bookmarks")
                : Path.Combine(dataPath, "places.sqlite");
            
            if (File.Exists(bookmarksPath))
                paths["Bookmarks"] = bookmarksPath;
        }

        if (type == BackupType.Passwords || type == BackupType.All)
        {
            var passwordsPath = isChromium
                ? Path.Combine(dataPath, "Default", "Login Data")
                : Path.Combine(dataPath, "logins.json");
            
            if (File.Exists(passwordsPath))
                paths["Passwords"] = passwordsPath;
        }

        if (type == BackupType.Cookies || type == BackupType.All)
        {
            var cookiesPath = isChromium
                ? Path.Combine(dataPath, "Default", "Cookies")
                : Path.Combine(dataPath, "cookies.sqlite");
            
            if (File.Exists(cookiesPath))
                paths["Cookies"] = cookiesPath;
        }

        return paths;
    }

    private async Task CreateZipBackupAsync(Dictionary<string, string> sourcePaths, string zipPath)
    {
        await Task.Run(() =>
        {
            using var archive = ZipFile.Open(zipPath, ZipArchiveMode.Create);
            foreach (var (name, path) in sourcePaths)
            {
                var entryName = $"{name}/{Path.GetFileName(path)}";
                archive.CreateEntryFromFile(path, entryName, CompressionLevel.Optimal);
            }
        });
    }

    private static string GetTypeDescription(BackupType type)
    {
        return type switch
        {
            BackupType.Bookmarks => "书签",
            BackupType.Passwords => "密码",
            BackupType.Cookies => "Cookie",
            BackupType.All => "全部数据",
            _ => type.ToString()
        };
    }

    private void EnsureBackupDirExists()
    {
        if (!Directory.Exists(_backupDir))
            Directory.CreateDirectory(_backupDir);
    }

    private void LoadIndex()
    {
        try
        {
            if (File.Exists(_indexPath))
            {
                var json = File.ReadAllText(_indexPath);
                _backups = JsonSerializer.Deserialize<List<BackupInfo>>(json) ?? new List<BackupInfo>();
                
                // 移除文件不存在的备份记录
                _backups.RemoveAll(b => !b.FileExists);
                
                _logger?.LogDebug("已加载 {Count} 个备份记录", _backups.Count);
            }
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "加载备份索引失败");
            _backups = new List<BackupInfo>();
        }
    }

    private void SaveIndex()
    {
        try
        {
            var json = JsonSerializer.Serialize(_backups, new JsonSerializerOptions
            {
                WriteIndented = true
            });
            File.WriteAllText(_indexPath, json);
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "保存备份索引失败");
        }
    }
}
