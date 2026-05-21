using System.Security.AccessControl;
using System.Security.Principal;
using CleanTools.SDK.Interfaces;
using CleanTools.SDK.Services.FileService.Models;
using Microsoft.Extensions.Logging;

namespace CleanTools.SDK.Services.FileService.Internal;

/// <summary>
/// 权限检查器 - 负责检查文件权限和白名单
/// </summary>
internal class PermissionChecker
{
    private readonly IWhitelistService? _whitelistService;
    private readonly ILogger? _logger;

    /// <summary>
    /// 系统保护路径（需要管理员权限）
    /// </summary>
    private static readonly HashSet<string> SystemPaths = new(StringComparer.OrdinalIgnoreCase)
    {
        @"C:\Windows",
        @"C:\Program Files",
        @"C:\Program Files (x86)",
        @"C:\ProgramData",
        @"C:\$Recycle.Bin",
        @"C:\System Volume Information"
    };

    /// <summary>
    /// 系统 Junction 目录（应该跳过）
    /// </summary>
    private static readonly HashSet<string> SystemJunctions = new(StringComparer.OrdinalIgnoreCase)
    {
        "Application Data",
        "Local Settings",
        "My Documents",
        "NetHood",
        "PrintHood",
        "Recent",
        "SendTo",
        "Start Menu",
        "Templates",
        "Cookies",
        "Documents and Settings"
    };

    public PermissionChecker(IWhitelistService? whitelistService = null, ILogger? logger = null)
    {
        _whitelistService = whitelistService;
        _logger = logger;
    }

    /// <summary>
    /// 检查路径是否需要管理员权限
    /// </summary>
    public bool RequiresElevation(string path)
    {
        if (string.IsNullOrEmpty(path))
            return false;

        try
        {
            // 1. 检查是否是系统路径
            if (IsSystemPath(path))
            {
                _logger?.LogDebug("Path requires elevation (system path): {Path}", path);
                return true;
            }

            // 2. 检查当前用户是否有写权限
            if (!HasWritePermission(path))
            {
                _logger?.LogDebug("Path requires elevation (no write permission): {Path}", path);
                return true;
            }

            return false;
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "Error checking elevation requirement for: {Path}", path);
            // 出错时假设需要提权
            return true;
        }
    }

    /// <summary>
    /// 检查路径是否安全（不在白名单中）
    /// </summary>
    public bool IsSafePath(string path)
    {
        if (string.IsNullOrEmpty(path))
            return false;

        if (_whitelistService == null)
            return true;

        try
        {
            return !_whitelistService.IsWhitelistedAsync(path).GetAwaiter().GetResult();
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "Error checking whitelist for: {Path}", path);
            // 出错时假设不安全
            return false;
        }
    }

    /// <summary>
    /// 异步检查路径是否安全
    /// </summary>
    public async Task<bool> IsSafePathAsync(string path)
    {
        if (string.IsNullOrEmpty(path))
            return false;

        if (_whitelistService == null)
            return true;

        try
        {
            return !await _whitelistService.IsWhitelistedAsync(path);
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "Error checking whitelist for: {Path}", path);
            return false;
        }
    }

    /// <summary>
    /// 检查是否是系统 Junction（应该跳过）
    /// </summary>
    public bool IsSystemJunction(string path)
    {
        if (string.IsNullOrEmpty(path))
            return false;

        var dirName = Path.GetFileName(path);
        return SystemJunctions.Contains(dirName);
    }

    /// <summary>
    /// 检查目录是否是 Reparse Point（Junction 或符号链接）
    /// </summary>
    public bool IsReparsePoint(string path)
    {
        try
        {
            if (Directory.Exists(path))
            {
                var info = new DirectoryInfo(path);
                return info.Attributes.HasFlag(FileAttributes.ReparsePoint);
            }
            if (File.Exists(path))
            {
                var info = new FileInfo(path);
                return info.Attributes.HasFlag(FileAttributes.ReparsePoint);
            }
            return false;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// 批量检查路径是否需要管理员权限
    /// </summary>
    public Dictionary<string, bool> CheckElevationRequired(IEnumerable<string> paths)
    {
        var result = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
        foreach (var path in paths)
        {
            result[path] = RequiresElevation(path);
        }
        return result;
    }

    /// <summary>
    /// 分离普通文件和需要提权的文件
    /// </summary>
    public (List<FileItem> normalFiles, List<FileItem> adminFiles) SeparateByPermission(
        IEnumerable<FileItem> items)
    {
        var normalFiles = new List<FileItem>();
        var adminFiles = new List<FileItem>();

        foreach (var item in items)
        {
            if (item.RequiresElevation || RequiresElevation(item.Path))
            {
                adminFiles.Add(item);
            }
            else
            {
                normalFiles.Add(item);
            }
        }

        return (normalFiles, adminFiles);
    }

    /// <summary>
    /// 检查是否是系统路径
    /// </summary>
    private bool IsSystemPath(string path)
    {
        var normalizedPath = Path.GetFullPath(path);

        foreach (var systemPath in SystemPaths)
        {
            if (normalizedPath.StartsWith(systemPath, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        // 检查其他驱动器的系统路径
        var root = Path.GetPathRoot(normalizedPath);
        if (!string.IsNullOrEmpty(root) && !root.Equals(@"C:\", StringComparison.OrdinalIgnoreCase))
        {
            var systemVolInfo = Path.Combine(root, "System Volume Information");
            var recycleBin = Path.Combine(root, "$Recycle.Bin");

            if (normalizedPath.StartsWith(systemVolInfo, StringComparison.OrdinalIgnoreCase) ||
                normalizedPath.StartsWith(recycleBin, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// 检查当前用户是否有写权限
    /// </summary>
    private bool HasWritePermission(string path)
    {
        try
        {
            // 如果路径不存在，检查父目录
            var targetPath = path;
            if (!File.Exists(path) && !Directory.Exists(path))
            {
                targetPath = Path.GetDirectoryName(path) ?? path;
                if (!Directory.Exists(targetPath))
                    return false;
            }

            // 尝试获取访问控制信息
            if (Directory.Exists(targetPath))
            {
                var dirInfo = new DirectoryInfo(targetPath);
                var security = dirInfo.GetAccessControl();
                return CheckAccessRules(security);
            }
            else if (File.Exists(targetPath))
            {
                var fileInfo = new FileInfo(targetPath);
                var security = fileInfo.GetAccessControl();
                return CheckAccessRules(security);
            }

            return false;
        }
        catch (UnauthorizedAccessException)
        {
            return false;
        }
        catch (Exception ex)
        {
            _logger?.LogDebug(ex, "Error checking write permission for: {Path}", path);
            return false;
        }
    }

    /// <summary>
    /// 检查访问控制规则
    /// </summary>
    private bool CheckAccessRules(FileSystemSecurity security)
    {
        try
        {
            var currentUser = WindowsIdentity.GetCurrent();
            var principal = new WindowsPrincipal(currentUser);

            var rules = security.GetAccessRules(true, true, typeof(SecurityIdentifier));

            foreach (FileSystemAccessRule rule in rules)
            {
                if (rule.IdentityReference is SecurityIdentifier sid)
                {
                    // 检查当前用户或其所属组
                    if (currentUser.User?.Equals(sid) == true ||
                        principal.IsInRole(sid))
                    {
                        if (rule.AccessControlType == AccessControlType.Allow &&
                            (rule.FileSystemRights & FileSystemRights.Write) == FileSystemRights.Write)
                        {
                            return true;
                        }
                    }
                }
            }

            // 检查是否是管理员
            if (principal.IsInRole(WindowsBuiltInRole.Administrator))
            {
                return true;
            }

            return false;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// 检测驱动器类型
    /// </summary>
    public StorageDriveType DetectDriveType(string path)
    {
        try
        {
            var root = Path.GetPathRoot(path);
            if (string.IsNullOrEmpty(root))
                return StorageDriveType.Unknown;

            var driveInfo = new DriveInfo(root);

            // 网络驱动器
            if (driveInfo.DriveType == System.IO.DriveType.Network)
                return StorageDriveType.Network;

            // 可移动设备通常是 HDD 性能
            if (driveInfo.DriveType == System.IO.DriveType.Removable)
                return StorageDriveType.HDD;

            // 固定驱动器需要进一步检测 SSD/HDD
            if (driveInfo.DriveType == System.IO.DriveType.Fixed)
            {
                return DetectFixedDriveType(root);
            }

            return StorageDriveType.Unknown;
        }
        catch (Exception ex)
        {
            _logger?.LogDebug(ex, "Error detecting drive type for: {Path}", path);
            return StorageDriveType.Unknown;
        }
    }

    /// <summary>
    /// 检测固定驱动器是 SSD 还是 HDD
    /// </summary>
    private StorageDriveType DetectFixedDriveType(string root)
    {
        // 简化实现：假设 C 盘是 SSD（现代系统通常如此）
        // 完整实现需要使用 WMI 查询 MSFT_PhysicalDisk
        if (root.StartsWith("C", StringComparison.OrdinalIgnoreCase))
        {
            return StorageDriveType.SSD;
        }

        // 其他驱动器默认假设为 HDD
        return StorageDriveType.HDD;
    }
}
