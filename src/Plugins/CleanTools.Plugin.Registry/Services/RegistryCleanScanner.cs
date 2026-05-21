using CleanTools.Plugins.Registry.Models;
using Microsoft.Extensions.Logging;
using WinRegistry = Microsoft.Win32.Registry;
using WinRegistryKey = Microsoft.Win32.RegistryKey;

namespace CleanTools.Plugins.Registry.Services;

/// <summary>
/// 注册表清理扫描器 — 保守白名单策略，只清理 100% 安全的失效引用
/// </summary>
public class RegistryCleanScanner
{
    private readonly ILogger<RegistryCleanScanner> _logger;

    // 系统关键路径保护名单（包含这些片段的键路径一律跳过）
    private static readonly string[] ProtectedKeyFragments =
    [
        @"SYSTEM\CurrentControlSet",
        @"SYSTEM\ControlSet",
        @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Winlogon",
        @"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies",
        @"SOFTWARE\Microsoft\Windows\CurrentVersion\Authentication",
        @"SOFTWARE\Microsoft\Windows Defender",
        @"SECURITY",
        @"SAM",
    ];

    public RegistryCleanScanner(ILogger<RegistryCleanScanner> logger)
    {
        _logger = logger;
    }

    public async Task<List<RegistryIssue>> ScanAllAsync(CancellationToken cancellationToken = default)
    {
        var issues = new List<RegistryIssue>();

        await Task.Run(() =>
        {
            ScanMuiCache(issues, cancellationToken);

            if (!cancellationToken.IsCancellationRequested)
                ScanSharedDlls(issues, cancellationToken);

            if (!cancellationToken.IsCancellationRequested)
                ScanAppPaths(issues, cancellationToken);

            if (!cancellationToken.IsCancellationRequested)
                ScanHelpFiles(issues, cancellationToken);
        }, cancellationToken);

        return issues;
    }

    /// <summary>
    /// 扫描 MUI 缓存 (HKCU) — 缓存中指向已删除程序的条目
    /// 路径: HKCU\Software\Classes\Local Settings\MuiCache
    /// </summary>
    private void ScanMuiCache(List<RegistryIssue> issues, CancellationToken cancellationToken)
    {
        const string muiCachePath = @"Software\Classes\Local Settings\MuiCache";

        try
        {
            using var muiKey = WinRegistry.CurrentUser.OpenSubKey(muiCachePath);
            if (muiKey == null) return;

            foreach (var subKeyName in muiKey.GetSubKeyNames())
            {
                if (cancellationToken.IsCancellationRequested) return;

                try
                {
                    using var subKey = muiKey.OpenSubKey(subKeyName);
                    if (subKey == null) continue;

                    foreach (var valueName in subKey.GetValueNames())
                    {
                        if (cancellationToken.IsCancellationRequested) return;

                        // 跳过空值名和非路径值名
                        if (string.IsNullOrEmpty(valueName)) continue;
                        if (!valueName.Contains('\\')) continue;

                        // 只处理看起来是文件路径的值名
                        if (!File.Exists(valueName))
                        {
                            var keyPath = $@"HKEY_CURRENT_USER\{muiCachePath}\{subKeyName}";
                            if (IsProtectedPath(keyPath)) continue;

                            issues.Add(new RegistryIssue
                            {
                                KeyPath = keyPath,
                                ValueName = valueName,
                                CurrentValue = subKey.GetValue(valueName)?.ToString(),
                                DisplayName = Path.GetFileName(valueName),
                                Category = RegistryIssueCategory.MuiCache,
                                Description = $"已删除程序的 MUI 缓存: {valueName}"
                            });
                        }
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogDebug(ex, "读取 MuiCache 子键失败: {SubKey}", subKeyName);
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "扫描 MUI 缓存失败");
        }
    }

    /// <summary>
    /// 扫描共享 DLL 引用计数 (HKLM) — 路径已不存在的 DLL 条目
    /// 路径: HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\SharedDlls
    /// </summary>
    private void ScanSharedDlls(List<RegistryIssue> issues, CancellationToken cancellationToken)
    {
        const string sharedDllsPath = @"SOFTWARE\Microsoft\Windows\CurrentVersion\SharedDlls";

        try
        {
            using var key = WinRegistry.LocalMachine.OpenSubKey(sharedDllsPath);
            if (key == null) return;

            foreach (var valueName in key.GetValueNames())
            {
                if (cancellationToken.IsCancellationRequested) return;
                if (string.IsNullOrEmpty(valueName)) continue;
                if (!valueName.Contains('\\')) continue;

                // 跳过系统目录（%SystemRoot%、%ProgramFiles%）中的 DLL，避免误判
                if (IsWindowsSystemPath(valueName)) continue;

                if (!File.Exists(valueName))
                {
                    var keyPath = $@"HKEY_LOCAL_MACHINE\{sharedDllsPath}";
                    issues.Add(new RegistryIssue
                    {
                        KeyPath = keyPath,
                        ValueName = valueName,
                        CurrentValue = key.GetValue(valueName)?.ToString(),
                        DisplayName = Path.GetFileName(valueName),
                        Category = RegistryIssueCategory.SharedDlls,
                        Description = $"共享 DLL 路径已不存在: {valueName}"
                    });
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "扫描共享 DLL 引用失败");
        }
    }

    /// <summary>
    /// 扫描应用程序路径注册 (HKLM) — 指向已删除程序的子键
    /// 路径: HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths
    /// </summary>
    private void ScanAppPaths(List<RegistryIssue> issues, CancellationToken cancellationToken)
    {
        ScanAppPathsInHive(WinRegistry.LocalMachine,
            @"SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths",
            "HKEY_LOCAL_MACHINE", issues, cancellationToken);

        if (!cancellationToken.IsCancellationRequested)
        {
            // WOW6432Node (32位应用)
            ScanAppPathsInHive(WinRegistry.LocalMachine,
                @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\App Paths",
                "HKEY_LOCAL_MACHINE", issues, cancellationToken);
        }
    }

    private void ScanAppPathsInHive(
        WinRegistryKey hive,
        string relativePath,
        string hivePrefix,
        List<RegistryIssue> issues,
        CancellationToken cancellationToken)
    {
        try
        {
            using var key = hive.OpenSubKey(relativePath);
            if (key == null) return;

            foreach (var subKeyName in key.GetSubKeyNames())
            {
                if (cancellationToken.IsCancellationRequested) return;

                try
                {
                    using var appKey = key.OpenSubKey(subKeyName);
                    if (appKey == null) continue;

                    // 默认值为可执行文件完整路径
                    var defaultValue = appKey.GetValue(null)?.ToString()?.Trim('"');
                    if (string.IsNullOrEmpty(defaultValue)) continue;

                    // 跳过 Windows 系统路径（notepad.exe 等内置程序）
                    if (IsWindowsSystemPath(defaultValue)) continue;

                    if (!File.Exists(defaultValue))
                    {
                        var keyPath = $@"{hivePrefix}\{relativePath}\{subKeyName}";
                        issues.Add(new RegistryIssue
                        {
                            KeyPath = keyPath,
                            ValueName = null, // 删除整个子键
                            CurrentValue = defaultValue,
                            DisplayName = subKeyName,
                            Category = RegistryIssueCategory.AppPaths,
                            Description = $"已删除应用程序的路径注册: {defaultValue}"
                        });
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogDebug(ex, "读取 App Paths 子键失败: {SubKey}", subKeyName);
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "扫描 App Paths 失败: {Path}", relativePath);
        }
    }

    /// <summary>
    /// 扫描帮助文件注册 (HKLM) — 目录已不存在的条目
    /// 路径: HKLM\SOFTWARE\Microsoft\Windows\Help
    /// </summary>
    private void ScanHelpFiles(List<RegistryIssue> issues, CancellationToken cancellationToken)
    {
        const string helpFilesPath = @"SOFTWARE\Microsoft\Windows\Help";

        try
        {
            using var key = WinRegistry.LocalMachine.OpenSubKey(helpFilesPath);
            if (key == null) return;

            foreach (var valueName in key.GetValueNames())
            {
                if (cancellationToken.IsCancellationRequested) return;
                if (string.IsNullOrEmpty(valueName)) continue;

                var dirPath = key.GetValue(valueName)?.ToString();
                if (string.IsNullOrEmpty(dirPath)) continue;

                // 跳过 Windows 系统目录
                if (IsWindowsSystemPath(dirPath)) continue;

                if (!Directory.Exists(dirPath) && !File.Exists(dirPath))
                {
                    var keyPath = $@"HKEY_LOCAL_MACHINE\{helpFilesPath}";
                    issues.Add(new RegistryIssue
                    {
                        KeyPath = keyPath,
                        ValueName = valueName,
                        CurrentValue = dirPath,
                        DisplayName = valueName,
                        Category = RegistryIssueCategory.HelpFiles,
                        Description = $"帮助文件目录已不存在: {dirPath}"
                    });
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "扫描帮助文件注册失败");
        }
    }

    /// <summary>
    /// 检查路径是否在 Windows 系统目录内（System32、SysWOW64、Windows\Fonts 等）
    /// 在系统目录中的文件即使表面看不存在也不应删除引用
    /// </summary>
    private static bool IsWindowsSystemPath(string path)
    {
        var winDir = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
        var sysDir = Environment.GetFolderPath(Environment.SpecialFolder.System);

        return path.StartsWith(winDir, StringComparison.OrdinalIgnoreCase)
            || path.StartsWith(sysDir, StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsProtectedPath(string keyPath)
    {
        return ProtectedKeyFragments.Any(fragment =>
            keyPath.Contains(fragment, StringComparison.OrdinalIgnoreCase));
    }
}
