using CleanTools.Plugins.Uninstaller.Models;
using CleanTools.Plugins.Uninstaller.Services;
using CleanTools.SDK.Abstractions;
using CleanTools.SDK.Base;
using CleanTools.SDK.Enums;
using CleanTools.SDK.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Win32;

namespace CleanTools.Plugins.Uninstaller;

/// <summary>
/// 软件残留清理插件 — 扫描并删除孤立的软件注册表条目
/// 孤立条目：手动删除软件后留下的安装记录（安装目录或卸载程序均已不存在）
/// </summary>
public class UninstallerPlugin : BaseCleanerPlugin
{
    private readonly ILogger<UninstallerPlugin> _logger;
    private OrphanedSoftwareScanner? _scanner;

    public UninstallerPlugin(ILogger<UninstallerPlugin> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public override PluginInfo Info { get; } = new()
    {
        Id = "com.cleantools.builtin.uninstaller",
        Name = "软件残留清理",
        Category = "系统优化",
        Description = "扫描并清理已删除软件遗留的孤立注册表安装记录",
        Icon = "PackageVariantRemove"
    };

    public override Task InitializeAsync(IPluginContext context)
    {
        var loggerFactory = context.GetService<ILoggerFactory>();
        var scannerLogger = loggerFactory?.CreateLogger<OrphanedSoftwareScanner>()
            ?? Microsoft.Extensions.Logging.Abstractions.NullLogger<OrphanedSoftwareScanner>.Instance;

        _scanner = new OrphanedSoftwareScanner(scannerLogger);
        _logger.LogInformation("软件残留清理插件初始化完成");
        return base.InitializeAsync(context);
    }

    public override async Task<PluginScanResult> ScanAsync(
        ScanOptions options,
        IProgress<ScanProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        EnsureInitialized();

        _logger.LogInformation("开始扫描孤立软件条目");
        progress?.Report(new ScanProgress { Status = "正在扫描软件安装记录...", Percentage = 0 });

        var groups = new List<ScanResultGroup>();

        try
        {
            var orphans = await _scanner!.ScanOrphanedEntriesAsync(cancellationToken);

            progress?.Report(new ScanProgress
            {
                Status = $"找到 {orphans.Count} 条软件残留",
                Percentage = 90
            });

            if (orphans.Count > 0)
            {
                var group = new ScanResultGroup
                {
                    Name = "软件残留",
                    Description = "安装目录或卸载程序均不存在的孤立软件注册表记录，可以安全删除",
                    Items = orphans.Select(ToCleanItem).ToList()
                };
                groups.Add(group);
                _logger.LogInformation("扫描完成，找到 {Count} 条孤立软件条目", orphans.Count);
            }
            else
            {
                _logger.LogInformation("扫描完成，未发现软件残留");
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
            _logger.LogError(ex, "扫描软件残留失败");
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

        _logger.LogInformation("开始清理 {Count} 条软件残留", itemList.Count);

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
                    DeleteRegistryKey(item.Path);
                    successItems.Add(item);
                    _logger.LogInformation("已删除软件残留: {Name}", item.Name);
                }
                catch (Exception ex)
                {
                    failedItems.Add(item);
                    failureReasons[item.Path] = ex.Message;
                    _logger.LogWarning(ex, "删除软件残留失败: {Name}", item.Name);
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
            Message = $"清理完成：成功 {successItems.Count} 条，失败 {failedItems.Count} 条"
        };
    }

    /// <summary>
    /// 删除指定注册表键（格式：HKEY_LOCAL_MACHINE\SOFTWARE\...\KeyName）
    /// </summary>
    private static void DeleteRegistryKey(string fullKeyPath)
    {
        var (hive, subKeyPath) = ParseRegistryPath(fullKeyPath);
        var parentPath = subKeyPath.Substring(0, subKeyPath.LastIndexOf('\\'));
        var keyName = subKeyPath.Substring(subKeyPath.LastIndexOf('\\') + 1);

        using var parentKey = hive.OpenSubKey(parentPath, writable: true)
            ?? throw new InvalidOperationException($"父键不存在: {parentPath}");

        parentKey.DeleteSubKeyTree(keyName, throwOnMissingSubKey: false);
    }

    private static (RegistryKey hive, string subKey) ParseRegistryPath(string fullPath)
    {
        if (fullPath.StartsWith("HKEY_LOCAL_MACHINE\\", StringComparison.OrdinalIgnoreCase))
            return (Registry.LocalMachine, fullPath.Substring("HKEY_LOCAL_MACHINE\\".Length));
        if (fullPath.StartsWith("HKEY_CURRENT_USER\\", StringComparison.OrdinalIgnoreCase))
            return (Registry.CurrentUser, fullPath.Substring("HKEY_CURRENT_USER\\".Length));

        throw new InvalidOperationException($"不支持的注册表根键: {fullPath}");
    }

    private CleanItem ToCleanItem(InstalledSoftware software)
    {
        var sizeBytes = software.EstimatedSizeKb * 1024;
        var installInfo = string.IsNullOrEmpty(software.InstallDate)
            ? string.Empty
            : $"，安装日期: {software.InstallDate}";

        return new CleanItem
        {
            PluginId = Info.Id,
            Name = software.DisplayName,
            Path = software.FullRegistryKeyPath,
            Size = sizeBytes,
            Type = CleanItemType.RegistryKey,
            Category = "软件残留",
            Description = $"[{software.Publisher}] {software.ReasonDescription}{installInfo}",
            Risk = RiskLevel.Low
        };
    }
}
