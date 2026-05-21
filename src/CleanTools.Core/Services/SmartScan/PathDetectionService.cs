using CleanTools.SDK.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Win32;

namespace CleanTools.Core.Services.SmartScan;

/// <summary>
/// 路径检测服务 - 从注册表检测软件路径
/// </summary>
public class PathDetectionService
{
    private readonly ILogger<PathDetectionService> _logger;

    public PathDetectionService(ILogger<PathDetectionService> logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// 从注册表检测软件路径
    /// </summary>
    public List<string> DetectFromRegistry(string softwareName)
    {
        var paths = new List<string>();

        _logger.LogInformation("从注册表检测软件路径: {Software}", softwareName);

        // 常见的注册表位置
        var registryKeys = new[]
        {
            // 当前用户
            $@"Software\{softwareName}",
            $@"Software\Wow6432Node\{softwareName}",
            
            // 本地机器 (需要尝试两个根键)
            $@"SOFTWARE\{softwareName}",
            $@"SOFTWARE\Wow6432Node\{softwareName}",
            
            // 卸载信息
            $@"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\{softwareName}",
        };

        // 检查 HKEY_CURRENT_USER
        foreach (var keyPath in registryKeys.Take(2))
        {
            var detectedPaths = ReadRegistryPaths(Registry.CurrentUser, keyPath);
            paths.AddRange(detectedPaths);
        }

        // 检查 HKEY_LOCAL_MACHINE
        foreach (var keyPath in registryKeys.Skip(2))
        {
            var detectedPaths = ReadRegistryPaths(Registry.LocalMachine, keyPath);
            paths.AddRange(detectedPaths);
        }

        var uniquePaths = paths.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        _logger.LogInformation("从注册表检测到 {Count} 个路径", uniquePaths.Count);

        return uniquePaths;
    }

    /// <summary>
    /// 读取注册表路径
    /// </summary>
    private List<string> ReadRegistryPaths(RegistryKey rootKey, string keyPath)
    {
        var paths = new List<string>();

        try
        {
            using var key = rootKey.OpenSubKey(keyPath);
            if (key == null)
                return paths;

            // 常见的路径值名称
            var valueNames = new[]
            {
                "InstallPath",
                "InstallLocation",
                "InstallDir",
                "DataPath",
                "CachePath",
                "UserDataPath",
                "Path",
                "Location",
                "Directory",
                "Folder"
            };

            foreach (var valueName in valueNames)
            {
                try
                {
                    var value = key.GetValue(valueName) as string;
                    if (!string.IsNullOrEmpty(value) && Directory.Exists(value))
                    {
                        paths.Add(value);
                        _logger.LogDebug("找到路径: {Path} (来源: {Key}\\{Value})",
                            value, keyPath, valueName);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogDebug(ex, "读取注册表值失败: {Key}\\{Value}", keyPath, valueName);
                }
            }

            // 递归检查子键（限制深度避免过度搜索）
            foreach (var subKeyName in key.GetSubKeyNames().Take(10))
            {
                var subKeyPath = $"{keyPath}\\{subKeyName}";
                var subPaths = ReadRegistryPaths(rootKey, subKeyPath);
                paths.AddRange(subPaths);
            }
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "读取注册表失败: {Key}", keyPath);
        }

        return paths;
    }

    /// <summary>
    /// 检测软件是否安装
    /// </summary>
    public bool IsSoftwareInstalled(string softwareName)
    {
        var paths = DetectFromRegistry(softwareName);
        return paths.Count > 0;
    }

    /// <summary>
    /// 获取软件安装路径
    /// </summary>
    public string? GetInstallPath(string softwareName)
    {
        var paths = DetectFromRegistry(softwareName);
        return paths.FirstOrDefault();
    }
}
