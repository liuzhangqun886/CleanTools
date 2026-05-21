using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CleanTools.Core.Services.Report;
using CleanTools.SDK.Models;
using CleanTools.UI.Views.Windows;
using Microsoft.Win32;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Text;

namespace CleanTools.UI.ViewModels;

public partial class CleanReportViewModel : ObservableObject
{
    private CleanResult? _mergedResult;

    [ObservableProperty]
    private int _successCount;

    [ObservableProperty]
    private int _failedCount;

    [ObservableProperty]
    private int _skippedCount;

    [ObservableProperty]
    private string _freedSpaceText = "0 B";

    [ObservableProperty]
    private string _cleanTime = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");

    [ObservableProperty]
    private ObservableCollection<CleanItemReport> _successItems = new();

    [ObservableProperty]
    private ObservableCollection<CleanItemReport> _failedItems = new();

    [ObservableProperty]
    private ObservableCollection<CleanItemReport> _skippedItems = new();

    public void LoadReport(Dictionary<string, CleanResult> results)
    {
        SuccessCount = 0;
        FailedCount = 0;
        SkippedCount = 0;
        long totalFreed = 0;

        SuccessItems.Clear();
        FailedItems.Clear();
        SkippedItems.Clear();

        // 创建合并的 CleanResult 用于导出
        _mergedResult = new CleanResult
        {
            StartTime = DateTime.Now,
            EndTime = DateTime.Now,
            Success = true
        };

        foreach (var (moduleName, result) in results)
        {
            SuccessCount += result.CleanedItems;
            FailedCount += result.FailedItems.Count;
            SkippedCount += result.SkippedItems.Count;
            totalFreed += result.FreedSpace;

            // 合并到 _mergedResult
            _mergedResult.SuccessItems.AddRange(result.SuccessItems);
            _mergedResult.FailedItems.AddRange(result.FailedItems);
            _mergedResult.SkippedItems.AddRange(result.SkippedItems);
            foreach (var (key, value) in result.FailureReasons)
            {
                _mergedResult.FailureReasons[key] = value;
            }

            // 添加成功项
            foreach (var item in result.SuccessItems)
            {
                SuccessItems.Add(new CleanItemReport
                {
                    Name = Path.GetFileName(item.Path),
                    Path = item.Path,
                    SizeText = FormatSize(item.Size),
                    Category = item.Category
                });
            }

            // 添加失败项
            foreach (var item in result.FailedItems)
            {
                FailedItems.Add(new CleanItemReport
                {
                    Name = Path.GetFileName(item.Path),
                    Path = item.Path,
                    SizeText = FormatSize(item.Size),
                    Category = item.Category,
                    FailureReason = result.FailureReasons.GetValueOrDefault(item.Path, "未知错误")
                });
            }

            // 添加跳过项
            foreach (var item in result.SkippedItems)
            {
                SkippedItems.Add(new CleanItemReport
                {
                    Name = Path.GetFileName(item.Path),
                    Path = item.Path,
                    SizeText = FormatSize(item.Size),
                    Category = item.Category,
                    SkipReason = result.FailureReasons.GetValueOrDefault(item.Path, "文件被占用或无权限")
                });
            }
        }

        FreedSpaceText = FormatSize(totalFreed);

        // 更新合并结果
        _mergedResult.CleanedItems = SuccessCount;
        _mergedResult.TotalItems = SuccessCount + FailedCount + SkippedCount;
        _mergedResult.FreedSpace = totalFreed;
    }

    [RelayCommand]
    private void ExportReport()
    {
        var dialog = new SaveFileDialog
        {
            Filter = "文本文件|*.txt|CSV文件|*.csv|所有文件|*.*",
            DefaultExt = "txt",
            FileName = $"CleanReport_{DateTime.Now:yyyyMMdd_HHmmss}.txt"
        };

        if (dialog.ShowDialog() == true)
        {
            try
            {
                var sb = new StringBuilder();
                sb.AppendLine("=== CleanTools 清理报告 ===");
                sb.AppendLine($"生成时间: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
                sb.AppendLine();
                sb.AppendLine("=== 统计信息 ===");
                sb.AppendLine($"成功: {SuccessCount} 项");
                sb.AppendLine($"失败: {FailedCount} 项");
                sb.AppendLine($"跳过: {SkippedCount} 项");
                sb.AppendLine($"释放空间: {FreedSpaceText}");
                sb.AppendLine();

                if (SuccessItems.Count > 0)
                {
                    sb.AppendLine("=== 成功项 ===");
                    foreach (var item in SuccessItems)
                    {
                        sb.AppendLine($"- {item.Name}");
                        sb.AppendLine($"  路径: {item.Path}");
                        sb.AppendLine($"  大小: {item.SizeText}");
                        sb.AppendLine($"  类别: {item.Category}");
                        sb.AppendLine();
                    }
                }

                if (FailedItems.Count > 0)
                {
                    sb.AppendLine("=== 失败项 ===");
                    foreach (var item in FailedItems)
                    {
                        sb.AppendLine($"- {item.Name}");
                        sb.AppendLine($"  路径: {item.Path}");
                        sb.AppendLine($"  原因: {item.FailureReason}");
                        sb.AppendLine();
                    }
                }

                if (SkippedItems.Count > 0)
                {
                    sb.AppendLine("=== 跳过项 ===");
                    foreach (var item in SkippedItems)
                    {
                        sb.AppendLine($"- {item.Name}");
                        sb.AppendLine($"  路径: {item.Path}");
                        sb.AppendLine($"  原因: {item.SkipReason}");
                        sb.AppendLine();
                    }
                }

                File.WriteAllText(dialog.FileName, sb.ToString(), Encoding.UTF8);
                ModernDialog.ShowSuccess("导出成功", "报告已成功导出！");
            }
            catch (Exception ex)
            {
                ModernDialog.ShowError("导出失败", ex.Message);
            }
        }
    }

    [RelayCommand]
    private async Task ExportHtmlAsync()
    {
        if (_mergedResult == null)
        {
            ModernDialog.ShowWarning("无法导出", "没有可导出的数据");
            return;
        }

        try
        {
            var exportService = App.GetService<IReportExportService>();
            if (exportService == null)
            {
                ModernDialog.ShowError("导出失败", "导出服务不可用");
                return;
            }

            var dialog = new SaveFileDialog
            {
                Filter = "HTML文件|*.html|所有文件|*.*",
                DefaultExt = "html",
                FileName = $"CleanReport_{DateTime.Now:yyyyMMdd_HHmmss}.html",
                InitialDirectory = exportService.GetDefaultExportDirectory()
            };

            if (dialog.ShowDialog() == true)
            {
                var path = await exportService.ExportToHtmlAsync(_mergedResult, dialog.FileName);

                var result = ModernDialog.ShowConfirm("导出成功",
                    $"HTML 报告已导出到:\n{path}\n\n是否立即打开？");

                if (result == ModernDialogResult.Yes)
                {
                    Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
                }
            }
        }
        catch (Exception ex)
        {
            ModernDialog.ShowError("导出失败", ex.Message);
        }
    }

    [RelayCommand]
    private async Task ExportJsonAsync()
    {
        if (_mergedResult == null)
        {
            ModernDialog.ShowWarning("无法导出", "没有可导出的数据");
            return;
        }

        try
        {
            var exportService = App.GetService<IReportExportService>();
            if (exportService == null)
            {
                ModernDialog.ShowError("导出失败", "导出服务不可用");
                return;
            }

            var dialog = new SaveFileDialog
            {
                Filter = "JSON文件|*.json|所有文件|*.*",
                DefaultExt = "json",
                FileName = $"CleanReport_{DateTime.Now:yyyyMMdd_HHmmss}.json",
                InitialDirectory = exportService.GetDefaultExportDirectory()
            };

            if (dialog.ShowDialog() == true)
            {
                var path = await exportService.ExportToJsonAsync(_mergedResult, dialog.FileName);
                ModernDialog.ShowSuccess("导出成功", $"JSON 报告已导出到:\n{path}");
            }
        }
        catch (Exception ex)
        {
            ModernDialog.ShowError("导出失败", ex.Message);
        }
    }

    [RelayCommand]
    private async Task ExportCsvAsync()
    {
        if (_mergedResult == null)
        {
            ModernDialog.ShowWarning("无法导出", "没有可导出的数据");
            return;
        }

        try
        {
            var exportService = App.GetService<IReportExportService>();
            if (exportService == null)
            {
                ModernDialog.ShowError("导出失败", "导出服务不可用");
                return;
            }

            var dialog = new SaveFileDialog
            {
                Filter = "CSV文件|*.csv|所有文件|*.*",
                DefaultExt = "csv",
                FileName = $"CleanReport_{DateTime.Now:yyyyMMdd_HHmmss}.csv",
                InitialDirectory = exportService.GetDefaultExportDirectory()
            };

            if (dialog.ShowDialog() == true)
            {
                var path = await exportService.ExportToCsvAsync(_mergedResult, dialog.FileName);
                ModernDialog.ShowSuccess("导出成功", $"CSV 报告已导出到:\n{path}");
            }
        }
        catch (Exception ex)
        {
            ModernDialog.ShowError("导出失败", ex.Message);
        }
    }

    private static string FormatSize(long bytes)
    {
        string[] sizes = { "B", "KB", "MB", "GB", "TB" };
        double len = bytes;
        int order = 0;
        while (len >= 1024 && order < sizes.Length - 1)
        {
            order++;
            len /= 1024;
        }
        return $"{len:0.##} {sizes[order]}";
    }
}

public class CleanItemReport
{
    public string Name { get; set; } = string.Empty;
    public string Path { get; set; } = string.Empty;
    public string SizeText { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string FailureReason { get; set; } = string.Empty;
    public string SkipReason { get; set; } = string.Empty;
}
