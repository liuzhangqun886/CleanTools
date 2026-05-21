using CleanTools.SDK.Abstractions;
using CleanTools.SDK.Base;
using CleanTools.SDK.Models;
using Microsoft.Extensions.Logging;

namespace MyCleanerPlugin;

/// <summary>
/// 我的清理插件
/// </summary>
/// <remarks>
/// 这是一个插件模板，展示了如何创建 CleanTools 清理插件。
/// 请根据你的需求修改此类。
/// </remarks>
public class MyCleanerPlugin : BaseCleanerPlugin
{
    /// <summary>
    /// 插件信息
    /// </summary>
    public override PluginInfo Info => new()
    {
        Id = "com.yourname.myplugin",
        Name = "我的清理插件",
        Description = "这是我的第一个 CleanTools 清理插件",
        Version = new Version(1, 0, 0),
        Author = "Your Name",
        Category = "cleaner",
        Source = ModuleSource.Community,
        IsEnabled = true
    };

    /// <summary>
    /// 初始化插件
    /// </summary>
    public override async Task InitializeAsync(IPluginContext context)
    {
        await base.InitializeAsync(context);
        
        Context?.Logger.LogInformation("插件 {PluginId} 初始化完成", Info.Id);
    }

    /// <summary>
    /// 检查插件是否支持当前环境
    /// </summary>
    public override Task<bool> IsSupportedAsync()
    {
        // 检查运行环境，例如操作系统版本、必需的文件是否存在等
        return Task.FromResult(OperatingSystem.IsWindows());
    }

    /// <summary>
    /// 扫描可清理的文件
    /// </summary>
    public override async Task<PluginScanResult> ScanAsync(
        ScanOptions options,
        IProgress<ScanProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        var items = new List<CleanItem>();
        var errors = new List<string>();

        try
        {
            Context?.Logger.LogInformation("开始扫描...");

            // 获取临时文件夹路径
            var tempPath = Path.GetTempPath();
            
            if (!Directory.Exists(tempPath))
            {
                return new PluginScanResult
                {
                    PluginId = Info.Id,
                    Success = true,
                    Items = items
                };
            }

            // 枚举临时文件
            var files = Directory.EnumerateFiles(tempPath, "*.*", SearchOption.TopDirectoryOnly);
            var fileList = files.ToList();
            var total = fileList.Count;
            var processed = 0;

            foreach (var file in fileList)
            {
                // 检查取消请求
                if (cancellationToken.IsCancellationRequested)
                {
                    Context?.Logger.LogInformation("扫描已取消");
                    break;
                }

                try
                {
                    var info = new FileInfo(file);
                    
                    // 跳过正在使用的文件
                    if (IsFileLocked(file))
                    {
                        continue;
                    }

                    items.Add(new CleanItem
                    {
                        Path = file,
                        Name = info.Name,
                        Size = info.Length,
                        Type = CleanItemType.File,
                        RiskLevel = RiskLevel.Safe,
                        Description = $"临时文件，创建于 {info.CreationTime:yyyy-MM-dd}",
                        IsSelected = true
                    });
                }
                catch (Exception ex)
                {
                    Context?.Logger.LogWarning(ex, "无法访问文件: {Path}", file);
                    errors.Add($"无法访问: {file}");
                }

                // 报告进度
                processed++;
                if (processed % 100 == 0 || processed == total)
                {
                    progress?.Report(new ScanProgress
                    {
                        CurrentItem = file,
                        ProcessedCount = processed,
                        TotalCount = total,
                        Percentage = total > 0 ? (double)processed / total * 100 : 0
                    });
                }
            }

            Context?.Logger.LogInformation("扫描完成，发现 {Count} 个文件", items.Count);
        }
        catch (Exception ex)
        {
            Context?.Logger.LogError(ex, "扫描过程发生错误");
            return new PluginScanResult
            {
                PluginId = Info.Id,
                Success = false,
                ErrorMessage = ex.Message
            };
        }

        return new PluginScanResult
        {
            PluginId = Info.Id,
            Success = true,
            Items = items,
            Warnings = errors
        };
    }

    /// <summary>
    /// 清理选中的文件
    /// </summary>
    public override async Task<CleanResult> CleanAsync(
        IEnumerable<CleanItem> items,
        CleanOptions options,
        IProgress<CleanProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        var itemList = items.ToList();
        var cleaned = 0;
        var failed = 0;
        var freedSpace = 0L;
        var errors = new List<string>();

        Context?.Logger.LogInformation("开始清理 {Count} 个文件", itemList.Count);

        for (var i = 0; i < itemList.Count; i++)
        {
            var item = itemList[i];

            // 检查取消请求
            if (cancellationToken.IsCancellationRequested)
            {
                Context?.Logger.LogInformation("清理已取消");
                break;
            }

            try
            {
                if (File.Exists(item.Path))
                {
                    // 使用 UnifiedFileService 删除文件（推荐）
                    // 或者直接删除
                    if (options.MoveToRecycleBin)
                    {
                        // 移动到回收站（需要额外实现）
                        File.Delete(item.Path);
                    }
                    else
                    {
                        File.Delete(item.Path);
                    }

                    cleaned++;
                    freedSpace += item.Size;
                    
                    Context?.Logger.LogDebug("已删除: {Path}", item.Path);
                }
            }
            catch (UnauthorizedAccessException ex)
            {
                Context?.Logger.LogWarning("无权删除: {Path}", item.Path);
                errors.Add($"无权删除: {item.Path}");
                failed++;
                
                if (!options.ContinueOnError)
                {
                    break;
                }
            }
            catch (IOException ex) when (ex.HResult == -2147024864) // 文件被占用
            {
                Context?.Logger.LogWarning("文件被占用: {Path}", item.Path);
                errors.Add($"文件被占用: {item.Path}");
                failed++;
                
                if (!options.ContinueOnError)
                {
                    break;
                }
            }
            catch (Exception ex)
            {
                Context?.Logger.LogWarning(ex, "删除失败: {Path}", item.Path);
                errors.Add($"删除失败: {item.Path}");
                failed++;
                
                if (!options.ContinueOnError)
                {
                    break;
                }
            }

            // 报告进度
            progress?.Report(new CleanProgress
            {
                CurrentItem = item.Path,
                ProcessedCount = i + 1,
                TotalCount = itemList.Count,
                Percentage = (double)(i + 1) / itemList.Count * 100,
                FreedSpace = freedSpace
            });
        }

        Context?.Logger.LogInformation(
            "清理完成: 成功 {Cleaned}, 失败 {Failed}, 释放 {Size} 字节",
            cleaned, failed, freedSpace);

        return new CleanResult
        {
            Success = failed == 0,
            CleanedItems = cleaned,
            FailedItems = failed,
            FreedSpace = freedSpace,
            Errors = errors
        };
    }

    /// <summary>
    /// 检查文件是否被锁定
    /// </summary>
    private static bool IsFileLocked(string path)
    {
        try
        {
            using var stream = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.None);
            return false;
        }
        catch (IOException)
        {
            return true;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// 释放资源
    /// </summary>
    public override async ValueTask DisposeAsync()
    {
        Context?.Logger.LogDebug("插件 {PluginId} 正在释放资源", Info.Id);
        await base.DisposeAsync();
    }
}
