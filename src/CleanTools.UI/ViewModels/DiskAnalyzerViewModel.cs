using System.Collections.ObjectModel;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;

namespace CleanTools.UI.ViewModels;

public class DiskDriveItem
{
    public string Name { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public long TotalSize { get; set; }
    public long UsedSpace { get; set; }
    public long FreeSpace { get; set; }
    public double UsedPercent => TotalSize > 0 ? (double)UsedSpace / TotalSize * 100 : 0;
    public string UsedText => FormatSize(UsedSpace);
    public string FreeText => FormatSize(FreeSpace);
    public string TotalText => FormatSize(TotalSize);
    public string DisplayName => string.IsNullOrEmpty(Label) ? Name : $"{Name} ({Label})";

    private static string FormatSize(long bytes)
    {
        if (bytes >= 1024L * 1024 * 1024 * 1024) return $"{bytes / (1024.0 * 1024 * 1024 * 1024):F1} TB";
        if (bytes >= 1024L * 1024 * 1024) return $"{bytes / (1024.0 * 1024 * 1024):F1} GB";
        if (bytes >= 1024 * 1024) return $"{bytes / (1024.0 * 1024):F1} MB";
        return $"{bytes / 1024.0:F1} KB";
    }
}

public class DirectorySizeItem
{
    public string Name { get; set; } = string.Empty;
    public string Path { get; set; } = string.Empty;
    public long Size { get; set; }
    public int FileCount { get; set; }
    public double Percentage { get; set; }
    public string SizeText => FormatSize(Size);
    public string Detail => $"{FileCount:N0} 个文件";

    private static string FormatSize(long bytes)
    {
        if (bytes >= 1024L * 1024 * 1024) return $"{bytes / (1024.0 * 1024 * 1024):F1} GB";
        if (bytes >= 1024 * 1024) return $"{bytes / (1024.0 * 1024):F1} MB";
        if (bytes >= 1024) return $"{bytes / 1024.0:F1} KB";
        return $"{bytes} B";
    }
}

public class DiskFileTypeItem
{
    public string Extension { get; set; } = string.Empty;
    public long Size { get; set; }
    public int FileCount { get; set; }
    public double Percentage { get; set; }
    public string SizeText => FormatSize(Size);
    public string DisplayName => string.IsNullOrEmpty(Extension) ? "(无扩展名)" : Extension.ToUpperInvariant();
    public string Detail => $"{FileCount:N0} 个文件";

    private static string FormatSize(long bytes)
    {
        if (bytes >= 1024L * 1024 * 1024) return $"{bytes / (1024.0 * 1024 * 1024):F1} GB";
        if (bytes >= 1024 * 1024) return $"{bytes / (1024.0 * 1024):F1} MB";
        if (bytes >= 1024) return $"{bytes / 1024.0:F1} KB";
        return $"{bytes} B";
    }
}

/// <summary>
/// 磁盘分析页面 ViewModel
/// </summary>
public partial class DiskAnalyzerViewModel : ObservableObject
{
    private readonly ILogger<DiskAnalyzerViewModel> _logger;
    private CancellationTokenSource? _cts;

    [ObservableProperty]
    private ObservableCollection<DiskDriveItem> _drives = new();

    [ObservableProperty]
    private DiskDriveItem? _selectedDrive;

    [ObservableProperty]
    private bool _isScanning;

    [ObservableProperty]
    private int _scanProgress;

    [ObservableProperty]
    private string _scanStatus = "选择磁盘后点击「开始分析」";

    [ObservableProperty]
    private ObservableCollection<DirectorySizeItem> _topDirectories = new();

    [ObservableProperty]
    private ObservableCollection<DiskFileTypeItem> _fileTypes = new();

    [ObservableProperty]
    private bool _hasResults;

    [ObservableProperty]
    private string _totalSizeText = string.Empty;

    [ObservableProperty]
    private string _totalFileCountText = string.Empty;

    public DiskAnalyzerViewModel(ILogger<DiskAnalyzerViewModel> logger)
    {
        _logger = logger;
        LoadDrives();
    }

    private void LoadDrives()
    {
        Drives.Clear();

        foreach (var drive in DriveInfo.GetDrives())
        {
            try
            {
                if (!drive.IsReady) continue;
                if (drive.DriveType != DriveType.Fixed && drive.DriveType != DriveType.Removable) continue;

                Drives.Add(new DiskDriveItem
                {
                    Name = drive.Name.TrimEnd('\\'),
                    Label = drive.VolumeLabel,
                    TotalSize = drive.TotalSize,
                    UsedSpace = drive.TotalSize - drive.AvailableFreeSpace,
                    FreeSpace = drive.AvailableFreeSpace
                });
            }
            catch (Exception ex)
            {
                _logger.LogDebug(ex, "读取驱动器信息失败: {Drive}", drive.Name);
            }
        }

        if (Drives.Count > 0)
            SelectedDrive = Drives[0];
    }

    [RelayCommand]
    private async Task AnalyzeAsync()
    {
        if (SelectedDrive == null) return;

        _cts?.Cancel();
        _cts = new CancellationTokenSource();
        var ct = _cts.Token;

        IsScanning = true;
        HasResults = false;
        ScanProgress = 0;
        ScanStatus = $"正在分析 {SelectedDrive.Name}\\...";
        TopDirectories.Clear();
        FileTypes.Clear();

        try
        {
            var rootPath = SelectedDrive.Name + "\\";
            var dirSizes = new Dictionary<string, (long size, int count)>();
            var extSizes = new Dictionary<string, (long size, int count)>(StringComparer.OrdinalIgnoreCase);
            long totalSize = 0;
            int totalFiles = 0;

            await Task.Run(() =>
            {
                // 枚举根目录的直接子目录
                var rootDirs = Directory.GetDirectories(rootPath);
                int processedDirs = 0;

                foreach (var dir in rootDirs)
                {
                    if (ct.IsCancellationRequested) break;

                    processedDirs++;
                    var dirName = Path.GetFileName(dir);
                    ScanStatus = $"正在分析: {dirName}";
                    ScanProgress = processedDirs * 80 / Math.Max(rootDirs.Length, 1);

                    try
                    {
                        long dirSize = 0;
                        int dirFiles = 0;

                        var files = Directory.EnumerateFiles(dir, "*", new EnumerationOptions
                        {
                            IgnoreInaccessible = true,
                            RecurseSubdirectories = true
                        });

                        foreach (var file in files)
                        {
                            if (ct.IsCancellationRequested) break;

                            try
                            {
                                var info = new FileInfo(file);
                                dirSize += info.Length;
                                dirFiles++;
                                totalSize += info.Length;
                                totalFiles++;

                                // 按扩展名统计
                                var ext = info.Extension.ToLowerInvariant();
                                if (extSizes.TryGetValue(ext, out var extVal))
                                    extSizes[ext] = (extVal.size + info.Length, extVal.count + 1);
                                else
                                    extSizes[ext] = (info.Length, 1);
                            }
                            catch { /* 跳过无法访问的文件 */ }
                        }

                        dirSizes[dir] = (dirSize, dirFiles);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogDebug(ex, "分析目录失败: {Dir}", dir);
                    }
                }

                // 还统计根目录下的直接文件
                try
                {
                    foreach (var file in Directory.EnumerateFiles(rootPath))
                    {
                        var info = new FileInfo(file);
                        totalSize += info.Length;
                        totalFiles++;
                        var ext = info.Extension.ToLowerInvariant();
                        if (extSizes.TryGetValue(ext, out var extVal))
                            extSizes[ext] = (extVal.size + info.Length, extVal.count + 1);
                        else
                            extSizes[ext] = (info.Length, 1);
                    }
                }
                catch { /* 忽略根目录文件枚举错误 */ }
            }, ct);

            if (ct.IsCancellationRequested) return;

            ScanStatus = "正在整理结果...";
            ScanProgress = 90;

            // 按大小排序，取前20个目录
            var topDirs = dirSizes
                .Where(d => d.Value.size > 0)
                .OrderByDescending(d => d.Value.size)
                .Take(20)
                .ToList();

            foreach (var (path, (size, count)) in topDirs)
            {
                TopDirectories.Add(new DirectorySizeItem
                {
                    Name = Path.GetFileName(path),
                    Path = path,
                    Size = size,
                    FileCount = count,
                    Percentage = totalSize > 0 ? (double)size / totalSize * 100 : 0
                });
            }

            // 按大小排序，取前15个扩展名
            var topExts = extSizes
                .OrderByDescending(e => e.Value.size)
                .Take(15)
                .ToList();

            foreach (var (ext, (size, count)) in topExts)
            {
                FileTypes.Add(new DiskFileTypeItem
                {
                    Extension = ext,
                    Size = size,
                    FileCount = count,
                    Percentage = totalSize > 0 ? (double)size / totalSize * 100 : 0
                });
            }

            TotalSizeText = FormatSize(totalSize);
            TotalFileCountText = $"{totalFiles:N0} 个文件";
            HasResults = true;
            ScanProgress = 100;
            ScanStatus = $"分析完成：共 {totalFiles:N0} 个文件，占用 {FormatSize(totalSize)}";

            _logger.LogInformation("磁盘分析完成: {Drive}, {Files} 个文件, {Size}",
                SelectedDrive.Name, totalFiles, FormatSize(totalSize));
        }
        catch (OperationCanceledException)
        {
            ScanStatus = "分析已取消";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "磁盘分析失败");
            ScanStatus = $"分析失败: {ex.Message}";
        }
        finally
        {
            IsScanning = false;
        }
    }

    [RelayCommand]
    private void CancelAnalysis()
    {
        _cts?.Cancel();
        ScanStatus = "正在取消...";
    }

    private static string FormatSize(long bytes)
    {
        if (bytes >= 1024L * 1024 * 1024 * 1024) return $"{bytes / (1024.0 * 1024 * 1024 * 1024):F1} TB";
        if (bytes >= 1024L * 1024 * 1024) return $"{bytes / (1024.0 * 1024 * 1024):F1} GB";
        if (bytes >= 1024 * 1024) return $"{bytes / (1024.0 * 1024):F1} MB";
        if (bytes >= 1024) return $"{bytes / 1024.0:F1} KB";
        return $"{bytes} B";
    }
}
