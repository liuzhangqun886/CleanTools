using CleanTools.Plugins.DuplicateFinder.Analytics;
using CleanTools.SDK.Abstractions;
using CleanTools.SDK.Base;
using CleanTools.SDK.Enums;
using CleanTools.SDK.Models;
using Microsoft.Extensions.Logging;

namespace CleanTools.Plugins.DuplicateFinder;

/// <summary>
/// 重复文件查找插件 — 扫描常用目录，找出内容完全相同的重复文件
/// 默认扫描: 桌面、下载、文档、图片、视频、音乐
/// </summary>
public class DuplicateFinderPlugin : BaseCleanerPlugin
{
    private readonly ILogger<DuplicateFinderPlugin> _logger;
    private DuplicateDetector? _detector;

    public DuplicateFinderPlugin(ILogger<DuplicateFinderPlugin> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public override PluginInfo Info { get; } = new()
    {
        Id = "com.cleantools.builtin.duplicatefinder",
        Name = "重复文件查找",
        Category = "文件管理",
        Description = "扫描常用目录，找出内容完全相同的重复文件，释放磁盘空间",
        Icon = "FileDuplicate"
    };

    public override Task InitializeAsync(IPluginContext context)
    {
        var loggerFactory = context.GetService<ILoggerFactory>();
        var detectorLogger = loggerFactory?.CreateLogger<DuplicateDetector>();
        _detector = new DuplicateDetector(detectorLogger);

        _logger.LogInformation("重复文件查找插件初始化完成");
        return base.InitializeAsync(context);
    }

    public override async Task<PluginScanResult> ScanAsync(
        ScanOptions options,
        IProgress<ScanProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        EnsureInitialized();

        _logger.LogInformation("开始扫描重复文件");
        progress?.Report(new ScanProgress { Status = "正在枚举文件...", Percentage = 0 });

        var groups = new List<ScanResultGroup>();

        try
        {
            var scanDirs = GetDefaultScanDirectories();
            var allFiles = await EnumerateFilesAsync(scanDirs, progress, cancellationToken);

            progress?.Report(new ScanProgress
            {
                Status = $"正在分析 {allFiles.Count} 个文件的重复情况...",
                Percentage = 50
            });

            var duplicateGroups = (await _detector!.FindDuplicatesAsync(allFiles, cancellationToken)).ToList();

            progress?.Report(new ScanProgress
            {
                Status = $"找到 {duplicateGroups.Count} 组重复文件",
                Percentage = 90
            });

            if (duplicateGroups.Count > 0)
            {
                // 每个重复组作为一个 ScanResultGroup
                var groupIndex = 0;
                foreach (var dupGroup in duplicateGroups.OrderByDescending(g => g.WastedSpace))
                {
                    groupIndex++;
                    var fileName = Path.GetFileName(dupGroup.Items[0].Path);
                    var group = new ScanResultGroup
                    {
                        Name = $"{fileName}",
                        Description = $"{dupGroup.DuplicateCount} 个相同文件，浪费 {FormatSize(dupGroup.WastedSpace)}",
                        Items = dupGroup.Items
                    };
                    groups.Add(group);
                }

                _logger.LogInformation("扫描完成，找到 {Count} 组重复文件", duplicateGroups.Count);
            }
            else
            {
                _logger.LogInformation("扫描完成，未发现重复文件");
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
            _logger.LogError(ex, "重复文件扫描失败");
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
        long freedSpace = 0;

        _logger.LogInformation("开始删除 {Count} 个重复文件", itemList.Count);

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
                    if (File.Exists(item.Path))
                    {
                        File.Delete(item.Path);
                        freedSpace += item.Size;
                        successItems.Add(item);
                        _logger.LogInformation("已删除重复文件: {Path}", item.Path);
                    }
                    else
                    {
                        // 文件已不存在，视为成功
                        successItems.Add(item);
                    }
                }
                catch (Exception ex)
                {
                    failedItems.Add(item);
                    failureReasons[item.Path] = ex.Message;
                    _logger.LogWarning(ex, "删除重复文件失败: {Path}", item.Path);
                }
            }
        }, cancellationToken);

        progress?.Report(new CleanProgress
        {
            ProcessedItems = itemList.Count,
            TotalItems = itemList.Count,
            FreedSpace = freedSpace
        });

        return new CleanResult
        {
            Success = failedItems.Count == 0,
            FreedSpace = freedSpace,
            CleanedItems = successItems.Count,
            TotalItems = itemList.Count,
            SuccessItems = successItems,
            FailedItems = failedItems,
            FailureReasons = failureReasons,
            Status = successItems.Count > 0 ? CleanStatus.Completed : CleanStatus.Failed,
            Message = $"清理完成：删除 {successItems.Count} 个文件，释放 {FormatSize(freedSpace)}"
        };
    }

    /// <summary>
    /// 获取默认扫描目录（桌面、下载、文档、图片、视频、音乐）
    /// </summary>
    private static List<string> GetDefaultScanDirectories()
    {
        var dirs = new List<string>();

        var specialFolders = new[]
        {
            Environment.SpecialFolder.Desktop,
            Environment.SpecialFolder.MyDocuments,
            Environment.SpecialFolder.MyPictures,
            Environment.SpecialFolder.MyVideos,
            Environment.SpecialFolder.MyMusic,
        };

        foreach (var folder in specialFolders)
        {
            var path = Environment.GetFolderPath(folder);
            if (!string.IsNullOrEmpty(path) && Directory.Exists(path))
                dirs.Add(path);
        }

        // 下载目录（没有对应的 SpecialFolder 枚举，手动构造）
        var downloads = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
        if (Directory.Exists(downloads))
            dirs.Add(downloads);

        return dirs;
    }

    private async Task<List<CleanItem>> EnumerateFilesAsync(
        List<string> directories,
        IProgress<ScanProgress>? progress,
        CancellationToken cancellationToken)
    {
        var items = new List<CleanItem>();
        var dirCount = 0;

        await Task.Run(() =>
        {
            foreach (var dir in directories)
            {
                if (cancellationToken.IsCancellationRequested) break;

                dirCount++;
                progress?.Report(new ScanProgress
                {
                    Status = $"正在枚举: {dir}",
                    Percentage = (int)(dirCount * 40.0 / directories.Count)
                });

                try
                {
                    var files = Directory.EnumerateFiles(dir, "*", new EnumerationOptions
                    {
                        IgnoreInaccessible = true,
                        RecurseSubdirectories = true
                    });

                    foreach (var file in files)
                    {
                        if (cancellationToken.IsCancellationRequested) break;

                        try
                        {
                            var info = new FileInfo(file);
                            items.Add(new CleanItem
                            {
                                PluginId = Info.Id,
                                Name = info.Name,
                                Path = file,
                                Size = info.Length,
                                Type = CleanItemType.File,
                                Category = "重复文件",
                                ModifiedTime = info.LastWriteTime,
                                Risk = RiskLevel.Low
                            });
                        }
                        catch
                        {
                            // 跳过无法访问的文件
                        }
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogDebug(ex, "枚举目录失败: {Dir}", dir);
                }
            }
        }, cancellationToken);

        return items;
    }

    private static string FormatSize(long bytes)
    {
        if (bytes >= 1024 * 1024 * 1024)
            return $"{bytes / (1024.0 * 1024 * 1024):F1} GB";
        if (bytes >= 1024 * 1024)
            return $"{bytes / (1024.0 * 1024):F1} MB";
        if (bytes >= 1024)
            return $"{bytes / 1024.0:F1} KB";
        return $"{bytes} B";
    }
}
