using CleanTools.Plugins.Startup.Models;
using CleanTools.Plugins.Startup.Services;
using CleanTools.SDK.Abstractions;
using CleanTools.SDK.Base;
using CleanTools.SDK.Enums;
using CleanTools.SDK.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Win32;

namespace CleanTools.Plugins.Startup;

/// <summary>
/// 启动项管理插件 — 扫描并清理无效的开机启动项
/// 无效启动项：程序文件不存在、快捷方式目标不存在
/// </summary>
public class StartupManagerPlugin : BaseCleanerPlugin
{
    private readonly ILogger<StartupManagerPlugin> _logger;
    private StartupEntryScanner? _scanner;

    public StartupManagerPlugin(ILogger<StartupManagerPlugin> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public override PluginInfo Info { get; } = new()
    {
        Id = "com.cleantools.builtin.startup",
        Name = "启动项管理",
        Category = "系统优化",
        Description = "扫描并清理无效的开机启动项（程序文件不存在的注册表条目和快捷方式）",
        Icon = "Rocket"
    };

    public override Task InitializeAsync(IPluginContext context)
    {
        var loggerFactory = context.GetService<ILoggerFactory>();
        var scannerLogger = loggerFactory?.CreateLogger<StartupEntryScanner>()
            ?? Microsoft.Extensions.Logging.Abstractions.NullLogger<StartupEntryScanner>.Instance;

        _scanner = new StartupEntryScanner(scannerLogger);
        _logger.LogInformation("启动项管理插件初始化完成");
        return base.InitializeAsync(context);
    }

    public override async Task<PluginScanResult> ScanAsync(
        ScanOptions options,
        IProgress<ScanProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        EnsureInitialized();

        _logger.LogInformation("开始扫描无效启动项");
        progress?.Report(new ScanProgress { Status = "正在扫描启动项...", Percentage = 0 });

        var groups = new List<ScanResultGroup>();

        try
        {
            var invalidEntries = await _scanner!.ScanInvalidEntriesAsync(cancellationToken);

            progress?.Report(new ScanProgress { Status = $"找到 {invalidEntries.Count} 个无效启动项", Percentage = 90 });

            if (invalidEntries.Count > 0)
            {
                var group = new ScanResultGroup
                {
                    Name = "无效启动项",
                    Description = "程序文件不存在的开机启动条目，可以安全删除",
                    Items = invalidEntries.Select(ToCleanItem).ToList()
                };
                groups.Add(group);
                _logger.LogInformation("扫描完成，找到 {Count} 个无效启动项", invalidEntries.Count);
            }
            else
            {
                _logger.LogInformation("扫描完成，未发现无效启动项");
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
            _logger.LogError(ex, "扫描启动项失败");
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

        _logger.LogInformation("开始清理 {Count} 个无效启动项", itemList.Count);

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
                    RemoveStartupEntry(item);
                    successItems.Add(item);
                    _logger.LogInformation("已删除启动项: {Name}", item.Name);
                }
                catch (Exception ex)
                {
                    failedItems.Add(item);
                    failureReasons[item.Path] = ex.Message;
                    _logger.LogWarning(ex, "删除启动项失败: {Name}", item.Name);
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
            FreedSpace = 0, // 注册表项无文件大小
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
    /// 根据 CleanItem 中存储的信息删除启动项
    /// </summary>
    private static void RemoveStartupEntry(CleanItem item)
    {
        // Path 字段约定：
        //   注册表项  => "REG:HKEY_...\Run|ValueName"
        //   快捷方式  => "LNK:C:\...\shortcut.lnk"
        if (item.Path.StartsWith("REG:", StringComparison.OrdinalIgnoreCase))
        {
            var parts = item.Path.Substring(4).Split('|');
            if (parts.Length != 2) throw new InvalidOperationException($"无效的注册表路径格式: {item.Path}");

            var keyPath = parts[0];
            var valueName = parts[1];

            var (hive, subKey) = ParseRegistryPath(keyPath);
            using var key = hive.OpenSubKey(subKey, writable: true);
            key?.DeleteValue(valueName, throwOnMissingValue: false);
        }
        else if (item.Path.StartsWith("LNK:", StringComparison.OrdinalIgnoreCase))
        {
            var filePath = item.Path.Substring(4);
            if (File.Exists(filePath))
                File.Delete(filePath);
        }
    }

    /// <summary>
    /// 解析注册表路径，返回 (根键, 子键路径)
    /// </summary>
    private static (RegistryKey hive, string subKey) ParseRegistryPath(string fullPath)
    {
        if (fullPath.StartsWith("HKEY_CURRENT_USER\\", StringComparison.OrdinalIgnoreCase))
            return (Registry.CurrentUser, fullPath.Substring("HKEY_CURRENT_USER\\".Length));
        if (fullPath.StartsWith("HKEY_LOCAL_MACHINE\\", StringComparison.OrdinalIgnoreCase))
            return (Registry.LocalMachine, fullPath.Substring("HKEY_LOCAL_MACHINE\\".Length));

        throw new InvalidOperationException($"不支持的注册表根键: {fullPath}");
    }

    /// <summary>
    /// 将 StartupEntry 转换为 CleanItem
    /// </summary>
    private CleanItem ToCleanItem(StartupEntry entry)
    {
        // Path 编码规则：区分注册表项和快捷方式文件
        string path;
        string description;

        if (entry.Source is StartupEntrySource.StartupFolderUser or StartupEntrySource.StartupFolderAllUsers)
        {
            path = $"LNK:{entry.ShortcutPath}";
            description = $"快捷方式目标不存在: {entry.ExecutablePath}";
        }
        else
        {
            path = $"REG:{entry.RegistryKeyPath}|{entry.Name}";
            description = entry.Reason switch
            {
                InvalidReason.FileNotFound => $"程序文件不存在: {entry.ExecutablePath}",
                InvalidReason.InvalidPath => $"路径无效: {entry.Command}",
                _ => entry.Command
            };
        }

        return new CleanItem
        {
            PluginId = Info.Id,
            Name = entry.Name,
            Path = path,
            Size = 0,
            Type = CleanItemType.RegistryKey,
            Category = "无效启动项",
            Description = $"[{entry.SourceDescription}] {description}",
            Risk = RiskLevel.Low
        };
    }
}
