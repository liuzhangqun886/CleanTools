using CleanTools.SDK.Abstractions;
using CleanTools.SDK.Helpers;
using Microsoft.Extensions.Logging;
using System.Security.Cryptography;

namespace CleanTools.Core.Services.File;

/// <summary>
/// 文件服务实现
/// </summary>
public class FileService : IFileService
{
    private readonly ILogger<FileService> _logger;
    private readonly PathWhitelistService _whitelistService;

    public FileService(
        ILogger<FileService> logger,
        PathWhitelistService whitelistService)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _whitelistService = whitelistService ?? throw new ArgumentNullException(nameof(whitelistService));
    }

    /// <summary>
    /// 安全删除文件
    /// </summary>
    public async Task<bool> DeleteFileAsync(string path, bool moveToRecycleBin = true)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path, nameof(path));

        try
        {
            if (!System.IO.File.Exists(path))
            {
                _logger.LogWarning("文件不存在: {Path}", path);
                return false;
            }

            if (!IsSafePath(path))
            {
                _logger.LogWarning("路径在白名单保护范围内，拒绝删除: {Path}", path);
                return false;
            }

            if (moveToRecycleBin)
            {
                // 移动到回收站
                await Task.Run(() =>
                {
                    Microsoft.VisualBasic.FileIO.FileSystem.DeleteFile(
                        path,
                        Microsoft.VisualBasic.FileIO.UIOption.OnlyErrorDialogs,
                        Microsoft.VisualBasic.FileIO.RecycleOption.SendToRecycleBin);
                });
            }
            else
            {
                // 永久删除
                await Task.Run(() => System.IO.File.Delete(path));
            }

            _logger.LogInformation("已删除文件: {Path}", path);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "删除文件失败: {Path}", path);
            return false;
        }
    }

    /// <summary>
    /// 批量删除文件
    /// </summary>
    public async Task<(int SuccessCount, List<string> FailedPaths)> DeleteFilesAsync(
        IEnumerable<string> paths,
        bool moveToRecycleBin = true)
    {
        ArgumentNullException.ThrowIfNull(paths, nameof(paths));

        var successCount = 0;
        var failedPaths = new List<string>();

        foreach (var path in paths)
        {
            var success = await DeleteFileAsync(path, moveToRecycleBin);
            if (success)
            {
                successCount++;
            }
            else
            {
                failedPaths.Add(path);
            }
        }

        return (successCount, failedPaths);
    }

    /// <summary>
    /// 删除文件夹
    /// </summary>
    public async Task<bool> DeleteDirectoryAsync(string path, bool recursive = true)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path, nameof(path));

        try
        {
            if (!Directory.Exists(path))
            {
                _logger.LogWarning("目录不存在: {Path}", path);
                return false;
            }

            if (!IsSafePath(path))
            {
                _logger.LogWarning("路径在白名单保护范围内，拒绝删除: {Path}", path);
                return false;
            }

            await Task.Run(() => Directory.Delete(path, recursive));

            _logger.LogInformation("已删除目录: {Path}", path);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "删除目录失败: {Path}", path);
            return false;
        }
    }

    /// <summary>
    /// 计算文件夹大小
    /// </summary>
    public async Task<long> GetFolderSizeAsync(string path, bool includeSubfolders = true)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path, nameof(path));

        return await Task.Run(() =>
        {
            try
            {
                if (!Directory.Exists(path))
                {
                    return 0;
                }

                var dirInfo = new DirectoryInfo(path);
                var searchOption = includeSubfolders ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly;

                return dirInfo.GetFiles("*", searchOption).Sum(file => file.Length);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "计算文件夹大小失败: {Path}", path);
                return 0;
            }
        });
    }

    /// <summary>
    /// 计算文件 MD5
    /// </summary>
    public async Task<string> GetFileMD5Async(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path, nameof(path));

        try
        {
            using var stream = System.IO.File.OpenRead(path);
            var hash = await MD5.HashDataAsync(stream);
            return Convert.ToHexString(hash);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "计算文件 MD5 失败: {Path}", path);
            throw;
        }
    }

    /// <summary>
    /// 检查路径是否安全
    /// </summary>
    public bool IsSafePath(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path, nameof(path));

        return _whitelistService.IsSafePath(path);
    }

    /// <summary>
    /// 创建备份
    /// </summary>
    public async Task<string> CreateBackupAsync(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path, nameof(path));

        try
        {
            var backupPath = $"{path}.backup_{DateTime.Now:yyyyMMddHHmmss}";

            if (System.IO.File.Exists(path))
            {
                await Task.Run(() => System.IO.File.Copy(path, backupPath));
            }
            else if (Directory.Exists(path))
            {
                await Task.Run(() => CopyDirectory(path, backupPath));
            }
            else
            {
                throw new FileNotFoundException("路径不存在", path);
            }

            _logger.LogInformation("已创建备份: {BackupPath}", backupPath);
            return backupPath;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "创建备份失败: {Path}", path);
            throw;
        }
    }

    /// <summary>
    /// 格式化文件大小
    /// </summary>
    public string FormatSize(long bytes)
    {
        return SizeHelper.FormatBytes(bytes);
    }

    /// <summary>
    /// 检查文件是否存在
    /// </summary>
    public bool FileExists(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path, nameof(path));
        return System.IO.File.Exists(path);
    }

    /// <summary>
    /// 检查目录是否存在
    /// </summary>
    public bool DirectoryExists(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path, nameof(path));
        return Directory.Exists(path);
    }

    /// <summary>
    /// 复制目录
    /// </summary>
    private static void CopyDirectory(string sourceDir, string destDir)
    {
        var dir = new DirectoryInfo(sourceDir);

        if (!dir.Exists)
        {
            throw new DirectoryNotFoundException($"源目录不存在: {sourceDir}");
        }

        Directory.CreateDirectory(destDir);

        foreach (var file in dir.GetFiles())
        {
            var targetPath = Path.Combine(destDir, file.Name);
            file.CopyTo(targetPath);
        }

        foreach (var subDir in dir.GetDirectories())
        {
            var targetPath = Path.Combine(destDir, subDir.Name);
            CopyDirectory(subDir.FullName, targetPath);
        }
    }
}
