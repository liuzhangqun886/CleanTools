using CleanTools.Plugins.Uninstaller.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Win32;

namespace CleanTools.Plugins.Uninstaller.Services;

/// <summary>
/// 孤立软件扫描器 — 检测已删除但注册表记录仍存在的软件残留
/// </summary>
public class OrphanedSoftwareScanner
{
    private readonly ILogger<OrphanedSoftwareScanner> _logger;

    // 注册表卸载键路径（64位和32位）
    private static readonly (RegistryKey Hive, string KeyPath)[] UninstallKeyLocations =
    {
        (Registry.LocalMachine, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall"),
        (Registry.LocalMachine, @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall"),
        (Registry.CurrentUser,  @"Software\Microsoft\Windows\CurrentVersion\Uninstall"),
    };

    // 系统内置软件关键词，不扫描（避免误报）
    private static readonly HashSet<string> SkipPublishers = new(StringComparer.OrdinalIgnoreCase)
    {
        "Microsoft Corporation", "Microsoft", "Windows"
    };

    public OrphanedSoftwareScanner(ILogger<OrphanedSoftwareScanner> logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// 扫描所有孤立的软件注册表条目
    /// </summary>
    public async Task<List<InstalledSoftware>> ScanOrphanedEntriesAsync(CancellationToken cancellationToken = default)
    {
        var results = new List<InstalledSoftware>();

        await Task.Run(() =>
        {
            foreach (var (hive, keyPath) in UninstallKeyLocations)
            {
                if (cancellationToken.IsCancellationRequested) break;
                ScanUninstallKey(hive, keyPath, results, cancellationToken);
            }
        }, cancellationToken);

        return results;
    }

    private void ScanUninstallKey(
        RegistryKey hive,
        string keyPath,
        List<InstalledSoftware> results,
        CancellationToken cancellationToken)
    {
        try
        {
            using var uninstallKey = hive.OpenSubKey(keyPath, writable: false);
            if (uninstallKey == null) return;

            foreach (var subKeyName in uninstallKey.GetSubKeyNames())
            {
                if (cancellationToken.IsCancellationRequested) break;

                try
                {
                    using var softwareKey = uninstallKey.OpenSubKey(subKeyName, writable: false);
                    if (softwareKey == null) continue;

                    var entry = ReadSoftwareEntry(softwareKey, hive, keyPath, subKeyName);
                    if (entry == null) continue;

                    // 跳过系统组件（SystemComponent=1）
                    var isSystemComponent = softwareKey.GetValue("SystemComponent") is int sc && sc == 1;
                    if (isSystemComponent) continue;

                    // 跳过 Microsoft 系统软件
                    if (!string.IsNullOrEmpty(entry.Publisher) &&
                        SkipPublishers.Contains(entry.Publisher)) continue;

                    var orphan = DetermineOrphanStatus(entry);
                    if (orphan != null)
                    {
                        results.Add(orphan);
                        _logger.LogDebug("发现孤立条目: {Name} ({Reason})", orphan.DisplayName, orphan.Reason);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogDebug(ex, "读取软件条目失败: {Key}", subKeyName);
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "扫描卸载键失败: {Hive}\\{Key}", hive.Name, keyPath);
        }
    }

    private static InstalledSoftware? ReadSoftwareEntry(
        RegistryKey key,
        RegistryKey hive,
        string parentKeyPath,
        string subKeyName)
    {
        var displayName = key.GetValue("DisplayName")?.ToString();
        if (string.IsNullOrWhiteSpace(displayName)) return null; // 无名称，跳过

        return new InstalledSoftware
        {
            RegistryKeyName = subKeyName,
            FullRegistryKeyPath = $"{hive.Name}\\{parentKeyPath}\\{subKeyName}",
            DisplayName = displayName,
            Version = key.GetValue("DisplayVersion")?.ToString() ?? string.Empty,
            Publisher = key.GetValue("Publisher")?.ToString() ?? string.Empty,
            InstallLocation = key.GetValue("InstallLocation")?.ToString() ?? string.Empty,
            UninstallString = key.GetValue("UninstallString")?.ToString() ?? string.Empty,
            InstallDate = key.GetValue("InstallDate")?.ToString() ?? string.Empty,
            EstimatedSizeKb = key.GetValue("EstimatedSize") is int size ? size : 0L
        };
    }

    private static InstalledSoftware? DetermineOrphanStatus(InstalledSoftware entry)
    {
        var hasInstallLocation = !string.IsNullOrEmpty(entry.InstallLocation);
        var hasUninstallString = !string.IsNullOrEmpty(entry.UninstallString);

        // 两者都没有 → 无法判断，跳过（可能是正常的虚拟条目）
        if (!hasInstallLocation && !hasUninstallString) return null;

        bool installLocationMissing = hasInstallLocation &&
            !Directory.Exists(Environment.ExpandEnvironmentVariables(entry.InstallLocation));

        bool uninstallExeMissing = hasUninstallString &&
            !IsUninstallStringValid(entry.UninstallString);

        // 只有在有可验证数据且验证失败时才报告
        if (hasInstallLocation && hasUninstallString)
        {
            if (installLocationMissing && uninstallExeMissing)
            {
                entry.Reason = OrphanReason.BothInvalid;
                return entry;
            }
            // 只有一个失效时不报告（卸载程序可能放在其他位置）
            return null;
        }

        if (hasInstallLocation && installLocationMissing)
        {
            entry.Reason = OrphanReason.InstallLocationNotFound;
            return entry;
        }

        if (hasUninstallString && uninstallExeMissing)
        {
            entry.Reason = OrphanReason.UninstallStringInvalid;
            return entry;
        }

        return null;
    }

    /// <summary>
    /// 验证 UninstallString 中的可执行文件是否存在
    /// </summary>
    private static bool IsUninstallStringValid(string uninstallString)
    {
        if (string.IsNullOrWhiteSpace(uninstallString)) return false;

        // 系统内置命令视为有效（msiexec、rundll32 等）
        var lower = uninstallString.TrimStart().ToLowerInvariant();
        if (lower.StartsWith("msiexec") || lower.StartsWith("rundll32") ||
            lower.StartsWith("regsvr32") || lower.StartsWith("wusa"))
            return true;

        // 提取可执行路径
        string exePath;
        if (uninstallString.TrimStart().StartsWith("\""))
        {
            var end = uninstallString.IndexOf('"', 1);
            exePath = end > 1
                ? uninstallString.Substring(1, end - 1)
                : uninstallString.Trim('"');
        }
        else
        {
            var space = uninstallString.IndexOf(' ');
            exePath = space > 0 ? uninstallString.Substring(0, space) : uninstallString;
        }

        exePath = Environment.ExpandEnvironmentVariables(exePath.Trim());
        return File.Exists(exePath);
    }
}
