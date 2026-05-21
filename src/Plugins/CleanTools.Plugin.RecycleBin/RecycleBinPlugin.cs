using CleanTools.SDK.Abstractions;
using CleanTools.SDK.Base;
using CleanTools.SDK.Enums;
using CleanTools.SDK.Models;
using Microsoft.Extensions.Logging;
using System.Runtime.InteropServices;

namespace CleanTools.Plugins.RecycleBin;

/// <summary>
/// 回收站清理插件
/// 继承 BaseCleanerPlugin，使用 Windows API 清空回收站
/// </summary>
public class RecycleBinPlugin : BaseCleanerPlugin
{
    private readonly ILogger<RecycleBinPlugin> _logger;
    private IEverythingService? _everythingService;

    public RecycleBinPlugin(ILogger<RecycleBinPlugin> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public override PluginInfo Info { get; } = new()
    {
        Id = "com.cleantools.builtin.recyclebin",
        Name = "回收站",
        Category = "系统清理",
        Description = "清空 Windows 回收站，释放磁盘空间",
        Icon = "DeleteEmpty"
    };

    public override async Task InitializeAsync(IPluginContext context)
    {
        await base.InitializeAsync(context);
        
        _everythingService = context.GetService<IEverythingService>();
        
        _logger.LogInformation("回收站插件初始化完成");
    }

    public override async Task<PluginScanResult> ScanAsync(
        ScanOptions options,
        IProgress<ScanProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        EnsureInitialized();
        
        _logger.LogInformation("开始扫描回收站");

        ReportScanProgress(progress, "扫描回收站...", 0, "回收站");

        try
        {
            var size = await GetRecycleBinSizeAsync(cancellationToken);

            var groups = new List<ScanResultGroup>();
            
            if (size > 0)
            {
                groups.Add(new ScanResultGroup
                {
                    Name = "回收站文件",
                    Description = "回收站中的所有文件",
                    IsSelectedByDefault = true,
                    Items = new List<CleanItem>
                    {
                        new CleanItem
                        {
                            PluginId = Info.Id,
                            Name = "回收站",
                            Path = "$RECYCLE.BIN",
                            Size = size,
                            Type = CleanItemType.Directory,
                            Category = "回收站",
                            Description = "回收站中的所有文件",
                            Risk = RiskLevel.Low
                        }
                    }
                });
            }

            _logger.LogInformation("回收站扫描完成，大小 {Size} 字节", size);

            return new PluginScanResult
            {
                PluginId = Info.Id,
                DisplayName = Info.Name,
                Icon = Info.Icon,
                Success = true,
                TotalSize = size,
                TotalItems = size > 0 ? 1 : 0,
                Groups = groups
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "扫描回收站失败");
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

    public override async Task<CleanResult> CleanAsync(
        IEnumerable<CleanItem> items,
        CleanOptions options,
        IProgress<CleanProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        EnsureInitialized();
        
        _logger.LogInformation("开始清空回收站");

        try
        {
            ReportCleanProgress(progress, 0, 1, 0, "回收站");

            var totalSize = items.Sum(i => i.Size);

            await Task.Run(() => EmptyRecycleBin(), cancellationToken);

            ReportCleanProgress(progress, 1, 1, totalSize, "回收站");

            _logger.LogInformation("回收站清空完成");

            return CleanResult.CreateSuccess(1, totalSize, "回收站已清空");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "清空回收站失败");
            return CleanResult.CreateFailure($"清空失败: {ex.Message}");
        }
    }

    private async Task<long> GetRecycleBinSizeAsync(CancellationToken cancellationToken)
    {
        if (_everythingService == null)
            return 0;

        try
        {
            long totalSize = 0;

            var drives = DriveInfo.GetDrives()
                .Where(d => d.IsReady && d.DriveType == DriveType.Fixed);

            foreach (var drive in drives)
            {
                if (cancellationToken.IsCancellationRequested)
                    break;

                var recycleBinPath = Path.Combine(drive.Name, "$RECYCLE.BIN");
                
                if (Directory.Exists(recycleBinPath))
                {
                    try
                    {
                        var query = $"path:\"{recycleBinPath}\"";
                        var results = await _everythingService.SearchAsync(query, cancellationToken);
                        var size = results.Where(r => !r.IsFolder).Sum(r => r.Size);
                        totalSize += size;
                    }
                    catch
                    {
                        // 忽略无法访问的回收站
                    }
                }
            }

            return totalSize;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "获取回收站大小失败");
            return 0;
        }
    }

    private void EmptyRecycleBin()
    {
        try
        {
            const int SHERB_NOCONFIRMATION = 0x00000001;
            const int SHERB_NOPROGRESSUI = 0x00000002;
            const int SHERB_NOSOUND = 0x00000004;

            SHEmptyRecycleBin(
                IntPtr.Zero,
                null,
                SHERB_NOCONFIRMATION | SHERB_NOPROGRESSUI | SHERB_NOSOUND);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "调用 Windows API 清空回收站失败");
            throw;
        }
    }

    #region Windows API

    [DllImport("Shell32.dll", CharSet = CharSet.Unicode)]
    private static extern int SHEmptyRecycleBin(IntPtr hwnd, string? pszRootPath, int dwFlags);

    #endregion
}
