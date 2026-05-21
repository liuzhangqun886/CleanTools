using CleanTools.Plugins.Registry.Models;
using CleanTools.Plugins.Registry.Services;
using CleanTools.SDK.Abstractions;
using CleanTools.SDK.Base;
using CleanTools.SDK.Enums;
using CleanTools.SDK.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Win32;

namespace CleanTools.Plugins.Registry;

/// <summary>
/// 注册表清理插件 — 保守策略，只清理 100% 安全的失效注册表引用
/// 清理前自动将受影响键备份为 .reg 文件（位于 %LOCALAPPDATA%\CleanTools\RegistryBackups）
/// </summary>
public class RegistryCleanerPlugin : BaseCleanerPlugin
{
    private readonly ILogger<RegistryCleanerPlugin> _logger;
    private RegistryCleanScanner? _scanner;
    private RegistryBackupService? _backupService;

    // 用于在 CleanItem.Path 中编码 "键路径|||值名称"
    private const string ValueSeparator = "|||";

    public RegistryCleanerPlugin(ILogger<RegistryCleanerPlugin> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public override PluginInfo Info { get; } = new()
    {
        Id = "com.cleantools.builtin.registry",
        Name = "注册表清理",
        Category = "系统优化",
        Description = "扫描并清理失效的注册表项，包括 MUI 缓存、共享 DLL 引用、应用程序路径等",
        Icon = "Database"
    };

    public override Task InitializeAsync(IPluginContext context)
    {
        var loggerFactory = context.GetService<ILoggerFactory>();

        var scannerLogger = loggerFactory?.CreateLogger<RegistryCleanScanner>()
            ?? Microsoft.Extensions.Logging.Abstractions.NullLogger<RegistryCleanScanner>.Instance;
        var backupLogger = loggerFactory?.CreateLogger<RegistryBackupService>()
            ?? Microsoft.Extensions.Logging.Abstractions.NullLogger<RegistryBackupService>.Instance;

        _scanner = new RegistryCleanScanner(scannerLogger);
        _backupService = new RegistryBackupService(backupLogger);

        _logger.LogInformation("注册表清理插件初始化完成");
        return base.InitializeAsync(context);
    }

    public override async Task<PluginScanResult> ScanAsync(
        ScanOptions options,
        IProgress<ScanProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        EnsureInitialized();

        _logger.LogInformation("开始扫描注册表失效项");
        progress?.Report(new ScanProgress { Status = "正在扫描注册表...", Percentage = 0 });

        var groups = new List<ScanResultGroup>();

        try
        {
            var issues = await _scanner!.ScanAllAsync(cancellationToken);

            progress?.Report(new ScanProgress
            {
                Status = $"找到 {issues.Count} 个注册表失效项",
                Percentage = 90
            });

            if (issues.Count > 0)
            {
                // 按类别分组
                foreach (var categoryGroup in issues.GroupBy(i => i.Category))
                {
                    var group = new ScanResultGroup
                    {
                        Name = categoryGroup.First().CategoryDisplayName,
                        Description = GetCategoryDescription(categoryGroup.Key),
                        Items = categoryGroup.Select(ToCleanItem).ToList()
                    };
                    groups.Add(group);
                }

                _logger.LogInformation("注册表扫描完成，找到 {Count} 个失效项", issues.Count);
            }
            else
            {
                _logger.LogInformation("注册表扫描完成，未发现失效项");
            }

            progress?.Report(new ScanProgress { Status = "扫描完成", Percentage = 100 });

            return new PluginScanResult
            {
                PluginId = Info.Id,
                DisplayName = Info.Name,
                Icon = Info.Icon,
                Success = true,
                Groups = groups
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "注册表扫描失败");
            return new PluginScanResult
            {
                PluginId = Info.Id,
                DisplayName = Info.Name,
                Icon = Info.Icon,
                Success = false,
                ErrorMessage = $"扫描失败: {ex.Message}",
                Groups = groups
            };
        }
    }

    public override async Task<CleanResult> CleanAsync(
        IEnumerable<CleanItem> items,
        CleanOptions options,
        IProgress<CleanProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        EnsureInitialized();

        var itemList = items.ToList();
        var successItems = new List<CleanItem>();
        var failedItems = new List<CleanItem>();
        var failureReasons = new Dictionary<string, string>();

        _logger.LogInformation("开始清理 {Count} 个注册表失效项", itemList.Count);

        // 清理前备份
        var keyPaths = itemList
            .Select(i => ExtractKeyPath(i.Path))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        await _backupService!.BackupBeforeCleanAsync(keyPaths, cancellationToken);

        await Task.Run(() =>
        {
            for (int i = 0; i < itemList.Count; i++)
            {
                if (cancellationToken.IsCancellationRequested) break;

                var item = itemList[i];
                progress?.Report(new CleanProgress
                {
                    ProcessedItems = i,
                    TotalItems = itemList.Count,
                    CurrentFile = item.Name
                });

                try
                {
                    DeleteRegistryEntry(item.Path);
                    successItems.Add(item);
                    _logger.LogInformation("已清理注册表失效项: {Name}", item.Name);
                }
                catch (Exception ex)
                {
                    failedItems.Add(item);
                    failureReasons[item.Path] = ex.Message;
                    _logger.LogWarning(ex, "清理注册表失效项失败: {Name}", item.Name);
                }
            }
        }, cancellationToken);

        progress?.Report(new CleanProgress
        {
            ProcessedItems = itemList.Count,
            TotalItems = itemList.Count
        });

        return new CleanResult
        {
            Success = failedItems.Count == 0,
            FreedSpace = 0,
            CleanedItems = successItems.Count,
            TotalItems = itemList.Count,
            SuccessItems = successItems,
            FailedItems = failedItems,
            FailureReasons = failureReasons,
            Status = successItems.Count > 0 ? CleanStatus.Completed : CleanStatus.Failed,
            Message = $"清理完成：成功 {successItems.Count} 个，失败 {failedItems.Count} 个"
        };
    }

    /// <summary>
    /// 根据编码路径执行删除（值删除或键删除）
    /// </summary>
    private static void DeleteRegistryEntry(string encodedPath)
    {
        if (encodedPath.Contains(ValueSeparator))
        {
            var parts = encodedPath.Split(ValueSeparator, 2);
            DeleteRegistryValue(parts[0], parts[1]);
        }
        else
        {
            DeleteRegistryKey(encodedPath);
        }
    }

    private static void DeleteRegistryValue(string fullKeyPath, string valueName)
    {
        var (hive, subKeyPath) = ParseRegistryPath(fullKeyPath);
        using var key = hive.OpenSubKey(subKeyPath, writable: true)
            ?? throw new InvalidOperationException($"注册表键不存在: {subKeyPath}");
        key.DeleteValue(valueName, throwOnMissingValue: false);
    }

    private static void DeleteRegistryKey(string fullKeyPath)
    {
        var (hive, subKeyPath) = ParseRegistryPath(fullKeyPath);
        var lastSlash = subKeyPath.LastIndexOf('\\');
        var parentPath = subKeyPath[..lastSlash];
        var keyName = subKeyPath[(lastSlash + 1)..];

        using var parentKey = hive.OpenSubKey(parentPath, writable: true)
            ?? throw new InvalidOperationException($"父键不存在: {parentPath}");
        parentKey.DeleteSubKeyTree(keyName, throwOnMissingSubKey: false);
    }

    private static (RegistryKey hive, string subKey) ParseRegistryPath(string fullPath)
    {
        if (fullPath.StartsWith("HKEY_LOCAL_MACHINE\\", StringComparison.OrdinalIgnoreCase))
            return (Microsoft.Win32.Registry.LocalMachine, fullPath["HKEY_LOCAL_MACHINE\\".Length..]);
        if (fullPath.StartsWith("HKEY_CURRENT_USER\\", StringComparison.OrdinalIgnoreCase))
            return (Microsoft.Win32.Registry.CurrentUser, fullPath["HKEY_CURRENT_USER\\".Length..]);

        throw new InvalidOperationException($"不支持的注册表根键: {fullPath}");
    }

    private static string ExtractKeyPath(string encodedPath)
    {
        return encodedPath.Contains(ValueSeparator)
            ? encodedPath.Split(ValueSeparator, 2)[0]
            : encodedPath;
    }

    private CleanItem ToCleanItem(RegistryIssue issue)
    {
        var path = issue.ValueName != null
            ? $"{issue.KeyPath}{ValueSeparator}{issue.ValueName}"
            : issue.KeyPath;

        return new CleanItem
        {
            PluginId = Info.Id,
            Name = issue.DisplayName,
            Path = path,
            Size = 0,
            Type = CleanItemType.RegistryKey,
            Category = issue.CategoryDisplayName,
            Description = issue.Description,
            Risk = RiskLevel.Low
        };
    }

    private static string GetCategoryDescription(RegistryIssueCategory category) => category switch
    {
        RegistryIssueCategory.MuiCache =>
            "缓存中指向已卸载程序的文件引用，可安全清除",
        RegistryIssueCategory.SharedDlls =>
            "共享 DLL 引用计数中路径已不存在的条目，可安全清除",
        RegistryIssueCategory.AppPaths =>
            "已卸载应用程序的路径注册项，可安全清除",
        RegistryIssueCategory.HelpFiles =>
            "已不存在目录的帮助文件注册，可安全清除",
        _ => "失效的注册表项"
    };
}
