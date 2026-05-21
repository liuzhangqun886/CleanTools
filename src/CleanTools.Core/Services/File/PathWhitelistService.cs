using Microsoft.Extensions.Logging;

namespace CleanTools.Core.Services.File;

/// <summary>
/// 路径白名单服务 - 保护系统关键路径
/// </summary>
public class PathWhitelistService
{
    private readonly ILogger<PathWhitelistService> _logger;

    /// <summary>
    /// 受保护的路径列表
    /// </summary>
    private static readonly string[] ProtectedPaths =
    {
        @"C:\Windows\System32",
        @"C:\Windows\SysWOW64",
        @"C:\Windows\WinSxS",
        @"C:\Windows\Boot",
        @"C:\Windows\Fonts",
        @"C:\Program Files\Windows Defender",
        @"C:\Program Files\WindowsApps",
        @"C:\ProgramData\Microsoft\Windows\Start Menu",
        @"C:\ProgramData\Microsoft\Windows Defender",
        @"C:\Users\Default",
        @"C:\$Recycle.Bin",
        @"C:\System Volume Information"
    };

    /// <summary>
    /// 受保护的文件扩展名
    /// </summary>
    private static readonly string[] ProtectedExtensions =
    {
        ".sys",
        ".dll",
        ".exe",  // 在 System32 等目录下
        ".drv",
        ".ocx"
    };

    public PathWhitelistService(ILogger<PathWhitelistService> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// 检查路径是否安全（不在保护列表中）
    /// </summary>
    /// <param name="path">要检查的路径</param>
    /// <returns>如果安全返回 true，否则返回 false</returns>
    public bool IsSafePath(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return false;
        }

        try
        {
            // 获取完整路径
            var fullPath = Path.GetFullPath(path);

            // 检查是否在受保护的路径中
            foreach (var protectedPath in ProtectedPaths)
            {
                if (fullPath.StartsWith(protectedPath, StringComparison.OrdinalIgnoreCase))
                {
                    _logger.LogWarning("路径在保护列表中: {Path}", fullPath);
                    return false;
                }
            }

            // 检查是否是系统驱动器根目录
            var systemDrive = Path.GetPathRoot(Environment.SystemDirectory);
            if (fullPath.Equals(systemDrive, StringComparison.OrdinalIgnoreCase))
            {
                _logger.LogWarning("不能删除系统驱动器根目录: {Path}", fullPath);
                return false;
            }

            // 检查是否是用户配置文件目录
            var userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            if (fullPath.Equals(userProfile, StringComparison.OrdinalIgnoreCase))
            {
                _logger.LogWarning("不能删除用户配置文件目录: {Path}", fullPath);
                return false;
            }

            // 检查是否是系统关键文件
            if (IsSystemCriticalFile(fullPath))
            {
                _logger.LogWarning("这是系统关键文件: {Path}", fullPath);
                return false;
            }

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "检查路径安全性时出错: {Path}", path);
            return false;
        }
    }

    /// <summary>
    /// 检查是否是系统关键文件
    /// </summary>
    private bool IsSystemCriticalFile(string path)
    {
        try
        {
            // 检查是否在 System32 等关键目录下
            var systemDir = Environment.SystemDirectory;
            var windowsDir = Environment.GetFolderPath(Environment.SpecialFolder.Windows);

            if (path.StartsWith(systemDir, StringComparison.OrdinalIgnoreCase) ||
                path.StartsWith(Path.Combine(windowsDir, "SysWOW64"), StringComparison.OrdinalIgnoreCase))
            {
                // 检查扩展名
                var extension = Path.GetExtension(path);
                if (ProtectedExtensions.Contains(extension, StringComparer.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }
        catch
        {
            return true; // 出错时保守处理，认为是关键文件
        }
    }

    /// <summary>
    /// 添加自定义保护路径（暂未实现）
    /// </summary>
    public void AddProtectedPath(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path, nameof(path));
        _logger.LogWarning("AddProtectedPath 功能暂未实现: {Path}", path);
        throw new NotImplementedException("动态添加保护路径功能暂未实现");
    }
}
