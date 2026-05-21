using CleanTools.Plugins.CustomDirectory.Models;
using CleanTools.Plugins.CustomDirectory.Services;
using CleanTools.SDK.Abstractions;
using CleanTools.SDK.Base;
using CleanTools.SDK.Enums;
using CleanTools.SDK.Models;
using CleanTools.SDK.Services.FileService.Models;
using Microsoft.Extensions.Logging;

namespace CleanTools.Plugins.CustomDirectory;

/// <summary>
/// 自定义目录扫描插件
/// 继承 BaseCleanerPlugin，支持用户自定义扫描路径
/// </summary>
public class CustomDirectoryPlugin : BaseCleanerPlugin, IConfigurablePlugin
{
    private readonly ILogger<CustomDirectoryPlugin> _logger;
    private readonly CustomScanConfigService _configService;

    public CustomDirectoryPlugin(ILogger<CustomDirectoryPlugin> logger)
    {
        _logger = logger;
        _configService = new CustomScanConfigService(logger);
    }

    public override PluginInfo Info { get; } = new()
    {
        Id = "com.cleantools.builtin.customdirectory",
        Name = "自定义扫描",
        Category = "自定义",
        Description = "扫描用户指定的自定义目录",
        Icon = "FolderSearch"
    };

    public override async Task InitializeAsync(IPluginContext context)
    {
        await base.InitializeAsync(context);
        _logger.LogInformation("自定义扫描插件初始化完成");
    }

    public CustomScanConfig GetConfig() => _configService.GetConfig();

    public void Configure(CustomScanConfig config)
    {
        _configService.SaveConfig(config);
        _logger.LogInformation("自定义扫描配置已更新");
    }

    public string GetConfigJson()
    {
        var config = _configService.GetConfig();
        return System.Text.Json.JsonSerializer.Serialize(config);
    }

    public void SetConfigJson(string json)
    {
        var config = System.Text.Json.JsonSerializer.Deserialize<CustomScanConfig>(json);
        if (config != null)
        {
            _configService.SaveConfig(config);
            _logger.LogInformation("自定义扫描配置已更新");
        }
    }


    public override async Task<PluginScanResult> ScanAsync(
        ScanOptions options,
        IProgress<ScanProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        EnsureInitialized();

        var config = _configService.GetConfig();

        if (!config.IsConfigured)
        {
            _logger.LogWarning("自定义扫描未配置");
            return new PluginScanResult
            {
                PluginId = Info.Id,
                DisplayName = Info.Name,
                Icon = Info.Icon,
                Success = true,
                Groups = new List<ScanResultGroup>()
            };
        }

        var allItems = new List<CleanItem>();

        try
        {
            ReportScanProgress(progress, "开始扫描自定义路径...", 0);

            foreach (var scanPath in config.ScanPaths)
            {
                if (!Directory.Exists(scanPath))
                {
                    _logger.LogWarning("扫描路径不存在: {Path}", scanPath);
                    continue;
                }

                await ScanDirectoryAsync(scanPath, config, allItems, cancellationToken);
            }

            // 按文件扩展名分组，而不是按目录分组（避免分组数量爆炸）
            var groups = allItems
                .GroupBy(i => Path.GetExtension(i.Path)?.ToLowerInvariant() ?? "无扩展名")
                .OrderByDescending(g => g.Sum(i => i.Size))
                .Select(g => new ScanResultGroup
                {
                    Name = $"{g.Key} 文件",
                    Description = $"共 {g.Count()} 个 {g.Key} 文件",
                    Items = g.OrderByDescending(i => i.Size).ToList(),
                    IsSelectedByDefault = true
                })
                .ToList();

            ReportScanProgress(progress, $"扫描完成，找到 {allItems.Count} 个文件", 100);

            return new PluginScanResult
            {
                PluginId = Info.Id,
                DisplayName = Info.Name,
                Icon = Info.Icon,
                Success = true,
                TotalSize = allItems.Sum(i => i.Size),
                TotalItems = allItems.Count,
                Groups = groups
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "自定义扫描失败");
            return new PluginScanResult
            {
                PluginId = Info.Id,
                DisplayName = Info.Name,
                Icon = Info.Icon,
                Success = false,
                ErrorMessage = $"扫描失败: {ex.Message}",
                Groups = new List<ScanResultGroup>()
            };
        }
    }

    // 最大扫描文件数限制，防止扫描过大目录导致内存问题
    private const int MaxScanItems = 50000;

    private async Task ScanDirectoryAsync(
        string path,
        CustomScanConfig config,
        List<CleanItem> items,
        CancellationToken cancellationToken)
    {
        await ScanDirectoryRecursiveAsync(path, config, items, config.IncludeSubdirectories, cancellationToken);
    }

    private async Task ScanDirectoryRecursiveAsync(
        string path,
        CustomScanConfig config,
        List<CleanItem> items,
        bool recursive,
        CancellationToken cancellationToken)
    {
        if (cancellationToken.IsCancellationRequested)
            return;

        // 使用 Task.Run 将 IO 操作移到后台线程，避免阻塞 UI
        await Task.Run(async () =>
        {
            try
            {
                // 检查是否是系统符号链接（如 Application Data, Local Settings 等）
                var dirInfo = new DirectoryInfo(path);
                if (IsSystemJunction(dirInfo))
                {
                    _logger.LogDebug("跳过系统符号链接: {Path}", path);
                    return;
                }

                // 扫描当前目录的文件
                foreach (var pattern in config.FilePatterns)
                {
                    string[] files;
                    try
                    {
                        files = Directory.GetFiles(path, pattern, SearchOption.TopDirectoryOnly);
                    }
                    catch (UnauthorizedAccessException)
                    {
                        _logger.LogDebug("无权限访问目录: {Path}", path);
                        continue;
                    }
                    catch (DirectoryNotFoundException)
                    {
                        continue;
                    }

                    foreach (var file in files)
                    {
                        if (cancellationToken.IsCancellationRequested)
                            break;

                        try
                        {
                            var fileInfo = new FileInfo(file);

                            if (!MatchesFilters(fileInfo, config))
                                continue;

                            lock (items)
                            {
                                // 检查是否达到最大扫描数量
                                if (items.Count >= MaxScanItems)
                                {
                                    _logger.LogWarning("已达到最大扫描数量限制 ({Max})，停止扫描", MaxScanItems);
                                    return;
                                }

                                items.Add(new CleanItem
                                {
                                    PluginId = Info.Id,
                                    Name = fileInfo.Name,
                                    Path = file,
                                    Size = fileInfo.Length,
                                    Type = CleanItemType.File,
                                    Category = "自定义扫描",
                                    LastModified = fileInfo.LastWriteTime,
                                    Description = $"自定义扫描: {fileInfo.Name}",
                                    Risk = RiskLevel.Medium
                                });
                            }
                        }
                        catch (Exception ex)
                        {
                            _logger.LogDebug(ex, "无法访问文件: {File}", file);
                        }
                    }
                }

                // 递归扫描子目录
                if (recursive)
                {
                    // 检查是否已达到最大扫描数量
                    lock (items)
                    {
                        if (items.Count >= MaxScanItems)
                            return;
                    }

                    string[] subdirs;
                    try
                    {
                        subdirs = Directory.GetDirectories(path);
                    }
                    catch (UnauthorizedAccessException)
                    {
                        _logger.LogDebug("无权限访问子目录: {Path}", path);
                        return;
                    }
                    catch (DirectoryNotFoundException)
                    {
                        return;
                    }

                    // 限制并行度，避免过多任务
                    var semaphore = new SemaphoreSlim(4);
                    var tasks = new List<Task>();
                    
                    foreach (var subdir in subdirs)
                    {
                        if (cancellationToken.IsCancellationRequested)
                            break;

                        // 检查是否已达到最大扫描数量
                        lock (items)
                        {
                            if (items.Count >= MaxScanItems)
                                break;
                        }

                        await semaphore.WaitAsync(cancellationToken);
                        tasks.Add(Task.Run(async () =>
                        {
                            try
                            {
                                await ScanDirectoryRecursiveAsync(subdir, config, items, true, cancellationToken);
                            }
                            finally
                            {
                                semaphore.Release();
                            }
                        }, cancellationToken));
                    }
                    
                    await Task.WhenAll(tasks);
                }
            }
            catch (Exception ex)
            {
                _logger.LogDebug(ex, "扫描目录时出错: {Path}", path);
            }
        }, cancellationToken);
    }

    /// <summary>
    /// 检查目录是否是系统符号链接（Junction）
    /// Windows 用户目录下有一些兼容性符号链接，如 Application Data, Local Settings 等
    /// </summary>
    private static bool IsSystemJunction(DirectoryInfo dirInfo)
    {
        try
        {
            // 检查是否是重解析点（符号链接/Junction）
            if ((dirInfo.Attributes & FileAttributes.ReparsePoint) != 0)
            {
                // 常见的系统符号链接名称
                var systemJunctions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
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

                return systemJunctions.Contains(dirInfo.Name);
            }
            return false;
        }
        catch
        {
            return true; // 无法访问的目录视为需要跳过
        }
    }

    private bool MatchesFilters(FileInfo fileInfo, CustomScanConfig config)
    {
        if (config.MinAgeDays.HasValue || config.MaxAgeDays.HasValue)
        {
            var age = (DateTime.Now - fileInfo.LastWriteTime).Days;

            if (config.MinAgeDays.HasValue && age < config.MinAgeDays.Value)
                return false;

            if (config.MaxAgeDays.HasValue && age > config.MaxAgeDays.Value)
                return false;
        }

        if (config.MinSizeBytes.HasValue && fileInfo.Length < config.MinSizeBytes.Value)
            return false;

        if (config.MaxSizeBytes.HasValue && fileInfo.Length > config.MaxSizeBytes.Value)
            return false;

        return true;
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

        // 尝试使用 UnifiedFileService
        var fileService = GetFileService();
        if (fileService != null)
        {
            var fileItems = itemList.Select(ToFileItem).ToList();
            var deleteOptions = new UnifiedDeleteOptions
            {
                MoveToRecycleBin = options.MoveToRecycleBin,
                ContinueOnError = true,
                AutoElevate = true
            };

            var deleteProgress = progress != null
                ? new Progress<UnifiedDeleteProgress>(p =>
                {
                    ReportCleanProgress(progress, p.ProcessedCount, p.TotalCount, p.FreedSpace, p.CurrentFile);
                })
                : null;

            var result = await fileService.DeleteAsync(fileItems, deleteOptions, deleteProgress, cancellationToken);

            foreach (var itemResult in result.Results)
            {
                var original = itemList.FirstOrDefault(i => i.Path.Equals(itemResult.Path, StringComparison.OrdinalIgnoreCase));
                if (original != null)
                {
                    if (itemResult.Success)
                        successItems.Add(original);
                    else
                    {
                        failedItems.Add(original);
                        failureReasons[original.Path] = itemResult.ErrorMessage ?? "未知错误";
                    }
                }
            }

            return new CleanResult
            {
                Success = result.FailedCount == 0,
                FreedSpace = result.FreedSpace,
                CleanedItems = result.SuccessCount,
                TotalItems = itemList.Count,
                SuccessItems = successItems,
                FailedItems = failedItems,
                FailureReasons = failureReasons,
                Status = result.SuccessCount > 0 ? CleanStatus.Completed : CleanStatus.Failed,
                Message = $"清理完成：成功{result.SuccessCount}个，失败{result.FailedCount}个"
            };
        }

        // 回退到旧方法
        long freedSpace = 0;
        int totalItems = itemList.Count;

        for (int i = 0; i < totalItems; i++)
        {
            if (cancellationToken.IsCancellationRequested)
                break;

            var item = itemList[i];

            try
            {
                if (File.Exists(item.Path))
                {
                    File.Delete(item.Path);
                    freedSpace += item.Size;
                    successItems.Add(item);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "删除文件失败: {Path}", item.Path);
                failedItems.Add(item);
                failureReasons[item.Path] = ex.Message;
            }

            ReportCleanProgress(progress, i + 1, totalItems, freedSpace, item.Path);
        }

        return new CleanResult
        {
            Success = failedItems.Count == 0,
            FreedSpace = freedSpace,
            CleanedItems = successItems.Count,
            TotalItems = totalItems,
            SuccessItems = successItems,
            FailedItems = failedItems,
            FailureReasons = failureReasons,
            Status = successItems.Count > 0 ? CleanStatus.Completed : CleanStatus.Failed,
            Message = $"清理完成：成功{successItems.Count}个，失败{failedItems.Count}个"
        };
    }
}
