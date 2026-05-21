using CleanTools.SDK.Abstractions;
using CleanTools.SDK.Enums;
using CleanTools.SDK.Models;
using Microsoft.Extensions.Logging;

namespace CleanTools.Core.Services.Scan;

/// <summary>
/// 扫描服务实现
/// </summary>
public class ScanService
{
    private readonly ILogger<ScanService> _logger;

    public ScanService(ILogger<ScanService> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// 扫描所有插件
    /// </summary>
    public async Task<ScanResult> ScanAllPluginsAsync(
        IEnumerable<ICleanerPlugin> plugins,
        ScanOptions options,
        IProgress<ScanProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(plugins, nameof(plugins));
        ArgumentNullException.ThrowIfNull(options, nameof(options));

        var result = new ScanResult
        {
            Status = ScanStatus.Scanning,
            StartTime = DateTime.Now
        };

        try
        {
            var enabledPlugins = plugins.Where(p => p.Info.IsEnabled).ToList();
            var allItems = new List<CleanItem>();

            _logger.LogInformation("开始扫描，共 {Count} 个插件", enabledPlugins.Count);

            for (int i = 0; i < enabledPlugins.Count; i++)
            {
                if (cancellationToken.IsCancellationRequested)
                {
                    result.Status = ScanStatus.Cancelled;
                    break;
                }

                var plugin = enabledPlugins[i];

                try
                {
                    // 检查插件是否支持
                    var isSupported = await plugin.IsSupportedAsync();
                    if (!isSupported)
                    {
                        _logger.LogDebug("插件不支持当前环境: {PluginName}", plugin.Info.Name);
                        continue;
                    }

                    // 报告进度
                    var percentage = (int)((double)(i + 1) / enabledPlugins.Count * 100);
                    progress?.Report(new ScanProgress
                    {
                        Status = $"正在扫描: {plugin.Info.Name}",
                        Percentage = percentage
                    });

                    // 执行扫描
                    var pluginResult = await plugin.ScanAsync(options, progress, cancellationToken);

                    if (pluginResult.Success && pluginResult.Groups.Any())
                    {
                        // 从分组中提取所有项
                        var items = pluginResult.Groups.SelectMany(g => g.Items).ToList();
                        allItems.AddRange(items);
                        _logger.LogInformation(
                            "插件 {PluginName} 扫描完成，找到 {Count} 项",
                            plugin.Info.Name,
                            items.Count);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "插件 {PluginName} 扫描失败", plugin.Info.Name);
                }
            }

            result.Items = allItems;
            result.TotalSize = allItems.Sum(i => i.Size);
            result.Status = ScanStatus.Completed;
            result.Success = true;
            result.Message = $"扫描完成，找到 {allItems.Count} 个可清理项，总大小 {FormatSize(result.TotalSize)}";

            _logger.LogInformation(result.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "扫描失败");
            result.Status = ScanStatus.Failed;
            result.Success = false;
            result.ErrorMessage = ex.Message;
        }
        finally
        {
            result.EndTime = DateTime.Now;
        }

        return result;
    }

    /// <summary>
    /// 快速扫描 - 根据 ADR-001: 通过 ScanMode 控制扫描深度
    /// </summary>
    public async Task<ScanResult> QuickScanAsync(
        IEnumerable<ICleanerPlugin> plugins,
        IProgress<ScanProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        var options = new ScanOptions
        {
            ScanMode = ScanMode.Quick,  // 插件根据这个自己决定扫描什么
            Recursive = false,
            MaxDepth = 3
        };

        return await ScanAllPluginsAsync(plugins, options, progress, cancellationToken);
    }

    /// <summary>
    /// 深度扫描 - 根据 ADR-001: 通过 ScanMode 控制扫描深度
    /// </summary>
    public async Task<ScanResult> DeepScanAsync(
        IEnumerable<ICleanerPlugin> plugins,
        IProgress<ScanProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        var options = new ScanOptions
        {
            ScanMode = ScanMode.Deep,  // 插件根据这个自己决定扫描什么
            Recursive = true,
            MaxDepth = 10
        };

        return await ScanAllPluginsAsync(plugins, options, progress, cancellationToken);
    }

    private static string FormatSize(long bytes)
    {
        return SDK.Helpers.SizeHelper.FormatBytes(bytes);
    }
}
