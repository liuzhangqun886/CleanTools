using System.Collections.ObjectModel;
using System.Windows.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CleanTools.Core.Helpers;
using CleanTools.Core.Services.FileType;
using CleanTools.Core.Services.History;
using CleanTools.UI.Models;
using CleanTools.UI.Services;
using Microsoft.Extensions.Logging;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;

namespace CleanTools.UI.ViewModels;

/// <summary>
/// 数据库管理ViewModel
/// </summary>
public partial class DatabaseManagementViewModel : ObservableObject
{
    private readonly DatabaseCsvService _csvService;
    private readonly IWindowService _windowService;
    private readonly IHistoryService? _historyService;
    private readonly IDialogService _dialogService;
    private readonly ILogger<DatabaseManagementViewModel> _logger;

    // 统计数据
    [ObservableProperty]
    private int _totalCleanCount = 5;

    [ObservableProperty]
    private string _spaceFreed = "15 GB";

    [ObservableProperty]
    private int _itemsCleaned = 2345;

    [ObservableProperty]
    private string _lastCleanDate = "12-06";

    [ObservableProperty]
    private int _totalHistoryCount = 16;

    [ObservableProperty]
    private ObservableCollection<DatabaseTableInfo> _tables = new();

    [ObservableProperty]
    private ObservableCollection<HistoryRecordGroup> _historyRecords = new();

    // 流氓软件规则更新状态
    [ObservableProperty]
    private bool _isUpdatingRogueRules = false;

    [ObservableProperty]
    private string _rogueRulesUpdateStatus = "";

    [ObservableProperty]
    private string _rogueRulesLastUpdate = "未知";

    [ObservableProperty]
    private int _rogueFolderCount = 0;

    [ObservableProperty]
    private int _rogueSignatureCount = 0;

    // 默认更新源
    private const string DefaultFolderUrl = "https://gitee.com/softcnkiller/data/raw/master/folder.txt";
    private const string DefaultSignUrl = "https://gitee.com/softcnkiller/data/raw/master/sign.txt";

    // 自定义更新源（从数据库加载）
    [ObservableProperty]
    private string _customFolderUrl = "";

    [ObservableProperty]
    private string _customSignUrl = "";

    [ObservableProperty]
    private bool _useCustomSource = false;

    public DatabaseManagementViewModel(
        DatabaseCsvService csvService,
        IWindowService windowService,
        IDialogService dialogService,
        ILogger<DatabaseManagementViewModel> logger,
        IHistoryService? historyService = null)
    {
        _csvService = csvService;
        _windowService = windowService;
        _dialogService = dialogService;
        _historyService = historyService;
        _logger = logger;

        InitializeTables();
        InitializeHistoryRecords();
        _ = LoadStatisticsAsync();
        _ = LoadHistoryFromDatabaseAsync();
        _ = LoadRogueRulesStatsAsync();
    }

    /// <summary>
    /// 初始化数据表列表
    /// </summary>
    private void InitializeTables()
    {
        Tables = new ObservableCollection<DatabaseTableInfo>
        {
            new DatabaseTableInfo
            {
                Name = "FileTypes",
                DisplayName = "文件类型",
                Description = "管理支持的文件类型和扩展名定义",
                IconPath = "M14,2H6A2,2 0 0,0 4,4V20A2,2 0 0,0 6,22H18A2,2 0 0,0 20,20V8L14,2M18,20H6V4H13V9H18V20M9,13V19H7V13H9M15,15V19H13V15H15M11,11V19H17V11H11Z",
                GradientStartColor = Color.FromRgb(59, 130, 246),
                GradientEndColor = Color.FromRgb(37, 99, 235),
                UsagePercent = 78,
                Trend = "up",
                LastUpdate = "2小时前",
                Priority = "P0",
                ManageCommand = new RelayCommand(() => OpenTableEditor("FileTypes"))
            },
            new DatabaseTableInfo
            {
                Name = "Categories",
                DisplayName = "分类定义",
                Description = "管理清理项目的分类和层级结构",
                IconPath = "M17,9H7V7H17M17,13H7V11H17M14,17H7V15H14M12,3A1,1 0 0,1 13,4A1,1 0 0,1 12,5A1,1 0 0,1 11,4A1,1 0 0,1 12,3M19,3H14.82C14.4,1.84 13.3,1 12,1C10.7,1 9.6,1.84 9.18,3H5A2,2 0 0,0 3,5V19A2,2 0 0,0 5,21H19A2,2 0 0,0 21,19V5A2,2 0 0,0 19,3Z",
                GradientStartColor = Color.FromRgb(168, 85, 247),
                GradientEndColor = Color.FromRgb(147, 51, 234),
                UsagePercent = 45,
                Trend = "stable",
                LastUpdate = "1天前",
                Priority = "P0",
                ManageCommand = new RelayCommand(() => OpenTableEditor("Categories"))
            },
            new DatabaseTableInfo
            {
                Name = "FileTypeDescriptions",
                DisplayName = "文件类型描述",
                Description = "管理各类文件的详细描述信息",
                IconPath = "M14,2H6A2,2 0 0,0 4,4V20A2,2 0 0,0 6,22H18A2,2 0 0,0 20,20V8L14,2M18,20H6V4H13V9H18V20M9.54,15.65L11.63,17.74L10.35,19L7,15.65L10.35,12.3L11.63,13.56L9.54,15.65M17,15.65L13.65,19L12.38,17.74L14.47,15.65L12.38,13.56L13.65,12.3L17,15.65Z",
                GradientStartColor = Color.FromRgb(34, 197, 94),
                GradientEndColor = Color.FromRgb(22, 163, 74),
                UsagePercent = 92,
                Trend = "up",
                LastUpdate = "3小时前",
                Priority = "P1",
                ManageCommand = new RelayCommand(() => OpenTableEditor("FileTypeDescriptions"))
            },
            new DatabaseTableInfo
            {
                Name = "FolderDescriptions",
                DisplayName = "文件夹描述",
                Description = "管理常见文件夹的用途和说明",
                IconPath = "M10,4H4C2.89,4 2,4.89 2,6V18A2,2 0 0,0 4,20H20A2,2 0 0,0 22,18V8C22,6.89 21.1,6 20,6H12L10,4Z",
                GradientStartColor = Color.FromRgb(234, 179, 8),
                GradientEndColor = Color.FromRgb(202, 138, 4),
                UsagePercent = 65,
                Trend = "down",
                LastUpdate = "5小时前",
                Priority = "P1",
                ManageCommand = new RelayCommand(() => OpenTableEditor("FolderDescriptions"))
            },
            new DatabaseTableInfo
            {
                Name = "FileTypeRules",
                DisplayName = "类型规则",
                Description = "管理文件匹配规则和清理策略",
                IconPath = "M12,15.5A3.5,3.5 0 0,1 8.5,12A3.5,3.5 0 0,1 12,8.5A3.5,3.5 0 0,1 15.5,12A3.5,3.5 0 0,1 12,15.5M19.43,12.97C19.47,12.65 19.5,12.33 19.5,12C19.5,11.67 19.47,11.34 19.43,11L21.54,9.37C21.73,9.22 21.78,8.95 21.66,8.73L19.66,5.27C19.54,5.05 19.27,4.96 19.05,5.05L16.56,6.05C16.04,5.66 15.5,5.32 14.87,5.07L14.5,2.42C14.46,2.18 14.25,2 14,2H10C9.75,2 9.54,2.18 9.5,2.42L9.13,5.07C8.5,5.32 7.96,5.66 7.44,6.05L4.95,5.05C4.73,4.96 4.46,5.05 4.34,5.27L2.34,8.73C2.21,8.95 2.27,9.22 2.46,9.37L4.57,11C4.53,11.34 4.5,11.67 4.5,12C4.5,12.33 4.53,12.65 4.57,12.97L2.46,14.63C2.27,14.78 2.21,15.05 2.34,15.27L4.34,18.73C4.46,18.95 4.73,19.03 4.95,18.95L7.44,17.94C7.96,18.34 8.5,18.68 9.13,18.93L9.5,21.58C9.54,21.82 9.75,22 10,22H14C14.25,22 14.46,21.82 14.5,21.58L14.87,18.93C15.5,18.67 16.04,18.34 16.56,17.94L19.05,18.95C19.27,19.03 19.54,18.95 19.66,18.73L21.66,15.27C21.78,15.05 21.73,14.78 21.54,14.63L19.43,12.97Z",
                GradientStartColor = Color.FromRgb(239, 68, 68),
                GradientEndColor = Color.FromRgb(220, 38, 38),
                UsagePercent = 88,
                Trend = "up",
                LastUpdate = "12小时前",
                Priority = "P2",
                ManageCommand = new RelayCommand(() => OpenTableEditor("FileTypeRules"))
            },
            new DatabaseTableInfo
            {
                Name = "WhitelistRules",
                DisplayName = "白名单规则",
                Description = "管理受保护的文件和文件夹列表",
                IconPath = "M12,1L3,5V11C3,16.55 6.84,21.74 12,23C17.16,21.74 21,16.55 21,11V5L12,1M12,5A3,3 0 0,1 15,8A3,3 0 0,1 12,11A3,3 0 0,1 9,8A3,3 0 0,1 12,5M17.13,17C15.92,18.85 14.11,20.24 12,20.92C9.89,20.24 8.08,18.85 6.87,17C6.53,16.5 6.24,16 6,15.47C6,13.82 8.71,12.47 12,12.47C15.29,12.47 18,13.79 18,15.47C17.76,16 17.47,16.5 17.13,17Z",
                GradientStartColor = Color.FromRgb(99, 102, 241),
                GradientEndColor = Color.FromRgb(79, 70, 229),
                UsagePercent = 34,
                Trend = "stable",
                LastUpdate = "1天前",
                Priority = "P1",
                ManageCommand = new RelayCommand(() => OpenTableEditor("WhitelistRules"))
            },
            new DatabaseTableInfo
            {
                Name = "FileIdentificationRules",
                DisplayName = "文件识别规则",
                Description = "管理基于路径、文件名等多维度的文件识别规则",
                IconPath = "M9,5V9H21V5M9,19H21V15H9M9,14H21V10H9M4,9H8V5H4M4,19H8V15H4M4,14H8V10H4V14Z",
                GradientStartColor = Color.FromRgb(16, 185, 129),
                GradientEndColor = Color.FromRgb(5, 150, 105),
                UsagePercent = 0,
                Trend = "stable",
                LastUpdate = "刚刚",
                Priority = "P0",
                ManageCommand = new RelayCommand(() => OpenTableEditor("FileIdentificationRules"))
            },
            new DatabaseTableInfo
            {
                Name = "RogueFolderPatterns",
                DisplayName = "流氓软件目录",
                Description = "流氓软件目录特征库，用于精确匹配检测",
                IconPath = "M12,1L3,5V11C3,16.55 6.84,21.74 12,23C17.16,21.74 21,16.55 21,11V5L12,1M12,7C13.4,7 14.8,8.1 14.8,9.5V11C15.4,11 16,11.6 16,12.3V15.8C16,16.4 15.4,17 14.7,17H9.2C8.6,17 8,16.4 8,15.7V12.2C8,11.6 8.6,11 9.2,11V9.5C9.2,8.1 10.6,7 12,7M12,8.2C11.2,8.2 10.5,8.7 10.5,9.5V11H13.5V9.5C13.5,8.7 12.8,8.2 12,8.2Z",
                GradientStartColor = Color.FromRgb(239, 68, 68),
                GradientEndColor = Color.FromRgb(185, 28, 28),
                UsagePercent = 0,
                Trend = "up",
                LastUpdate = "在线更新",
                Priority = "P0",
                ManageCommand = new RelayCommand(() => OpenTableEditor("RogueFolderPatterns"))
            },
            new DatabaseTableInfo
            {
                Name = "RogueSignatures",
                DisplayName = "流氓软件签名",
                Description = "数字签名黑名单，检测恶意软件发布者",
                IconPath = "M17,3H7A2,2 0 0,0 5,5V21L12,18L19,21V5A2,2 0 0,0 17,3M12,8L14.5,10L12,12L9.5,10L12,8M7,5H17V18L12,15.82L7,18V5Z",
                GradientStartColor = Color.FromRgb(249, 115, 22),
                GradientEndColor = Color.FromRgb(194, 65, 12),
                UsagePercent = 0,
                Trend = "up",
                LastUpdate = "在线更新",
                Priority = "P1",
                ManageCommand = new RelayCommand(() => OpenTableEditor("RogueSignatures"))
            },
            new DatabaseTableInfo
            {
                Name = "RogueWhitelist",
                DisplayName = "流氓软件白名单",
                Description = "用户自定义的排除项，防止误报",
                IconPath = "M10,17L5,12L6.41,10.58L10,14.17L17.59,6.58L19,8M12,2A10,10 0 0,0 2,12A10,10 0 0,0 12,22A10,10 0 0,0 22,12A10,10 0 0,0 12,2Z",
                GradientStartColor = Color.FromRgb(34, 197, 94),
                GradientEndColor = Color.FromRgb(22, 163, 74),
                UsagePercent = 0,
                Trend = "stable",
                LastUpdate = "用户配置",
                Priority = "P2",
                ManageCommand = new RelayCommand(() => OpenTableEditor("RogueWhitelist"))
            }
        };
    }

    /// <summary>
    /// 初始化历史记录分组结构（数据从数据库加载）
    /// </summary>
    private void InitializeHistoryRecords()
    {
        HistoryRecords = new ObservableCollection<HistoryRecordGroup>
        {
            new HistoryRecordGroup
            {
                Id = "scan-history",
                Title = "扫描历史记录",
                IconPath = "M12,3C7.58,3 4,4.79 4,7C4,9.21 7.58,11 12,11C16.42,11 20,9.21 20,7C20,4.79 16.42,3 12,3M4,9V12C4,14.21 7.58,16 12,16C16.42,16 20,14.21 20,12V9C20,11.21 16.42,13 12,13C7.58,13 4,11.21 4,9M4,14V17C4,19.21 7.58,21 12,21C16.42,21 20,19.21 20,17V14C20,16.21 16.42,18 12,18C7.58,18 4,16.21 4,14Z",
                GradientStartColor = Color.FromRgb(59, 130, 246),
                GradientEndColor = Color.FromRgb(37, 99, 235),
                Records = new ObservableCollection<HistoryRecordItem>()
            },
            new HistoryRecordGroup
            {
                Id = "clean-history",
                Title = "清理历史记录",
                IconPath = "M21,7L9,19L3.5,13.5L4.91,12.09L9,16.17L19.59,5.59L21,7Z",
                GradientStartColor = Color.FromRgb(34, 197, 94),
                GradientEndColor = Color.FromRgb(22, 163, 74),
                Records = new ObservableCollection<HistoryRecordItem>()
            }
        };

        TotalHistoryCount = 0;
    }

    /// <summary>
    /// 加载统计信息
    /// </summary>
    private async Task LoadStatisticsAsync()
    {
        try
        {
            var dbPath = DatabasePathHelper.GetFileTypesDatabasePath();
            if (!File.Exists(dbPath))
            {
                _logger.LogWarning("数据库文件不存在: {Path}", dbPath);
                return;
            }

            await using var connection = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={dbPath}");
            await connection.OpenAsync();

            foreach (var table in Tables)
            {
                await using var cmd = connection.CreateCommand();
                cmd.CommandText = $"SELECT COUNT(*) FROM {table.Name}";
                
                try
                {
                    var count = Convert.ToInt32(await cmd.ExecuteScalarAsync());
                    table.RecordCount = count;
                    _logger.LogInformation("表 {TableName} 记录数: {Count}", table.Name, count);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "查询表 {TableName} 记录数失败", table.Name);
                    table.RecordCount = 0;
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "加载统计信息失败");
        }
    }

    /// <summary>
    /// 从数据库加载历史记录
    /// </summary>
    private async Task LoadHistoryFromDatabaseAsync()
    {
        if (_historyService == null)
        {
            _logger.LogWarning("历史记录服务未注入，使用默认数据");
            return;
        }

        try
        {
            // 加载统计信息
            var stats = await _historyService.GetStatisticsAsync();
            TotalCleanCount = stats.TotalCleans;
            ItemsCleaned = (int)stats.TotalItemsCleaned;
            SpaceFreed = FormatSize(stats.TotalSpaceFreed);

            // 加载扫描历史
            var scanHistory = await _historyService.GetScanHistoryAsync(20);
            var scanGroup = HistoryRecords.FirstOrDefault(g => g.Id == "scan-history");
            if (scanGroup != null)
            {
                scanGroup.Records.Clear();
                foreach (var record in scanHistory)
                {
                    // 构建详情，包含插件摘要
                    var details = $"发现 {record.TotalItemsFound} 个可清理项，预计释放 {FormatSize(record.TotalSizeFound)}";
                    if (!string.IsNullOrEmpty(record.PluginSummary) && record.PluginSummary != "无")
                    {
                        details += $"\n🔍 {record.PluginSummary}";
                    }
                    
                    // 扫描类型显示：统一显示为"系统扫描"，自定义扫描单独标识
                    var actionText = record.ScanType switch
                    {
                        "Custom" => "自定义扫描",
                        _ => "系统扫描"
                    };
                    
                    scanGroup.Records.Add(new HistoryRecordItem
                    {
                        Time = record.ScanDate.ToString("yyyy-MM-dd HH:mm:ss"),
                        Action = actionText,
                        Details = details,
                        Status = record.Status == "Completed" ? "success" : (record.Status == "Cancelled" ? "warning" : "error")
                    });
                }
            }

            // 加载清理历史
            var cleanHistory = await _historyService.GetCleanHistoryAsync(20);
            var cleanGroup = HistoryRecords.FirstOrDefault(g => g.Id == "clean-history");
            if (cleanGroup != null)
            {
                cleanGroup.Records.Clear();
                foreach (var record in cleanHistory)
                {
                    // 判断清理结果状态
                    string status;
                    string actionText;
                    string cleanDetails;
                    
                    if (record.Status == "Cancelled")
                    {
                        status = "warning";
                        actionText = "清理取消";
                        cleanDetails = "用户取消了清理操作";
                    }
                    else if (record.Status == "Failed")
                    {
                        status = "error";
                        actionText = "清理失败";
                        cleanDetails = record.ErrorMessage ?? "清理过程中发生错误";
                    }
                    else if (record.TotalItemsCleaned == 0 && record.TotalItemsFailed == 0)
                    {
                        status = "warning";
                        actionText = "无可清理项";
                        // 使用实际的原因（如白名单保护）
                        cleanDetails = !string.IsNullOrEmpty(record.ErrorMessage) 
                            ? record.ErrorMessage 
                            : "没有找到可清理的文件";
                    }
                    else if (record.TotalItemsCleaned == 0 && record.TotalItemsFailed > 0)
                    {
                        status = "warning";
                        actionText = "已跳过";
                        // 使用实际的原因
                        cleanDetails = !string.IsNullOrEmpty(record.ErrorMessage)
                            ? $"{record.ErrorMessage}"
                            : $"全部 {record.TotalItemsFailed} 项被跳过（可能被保护、占用或锁定）";
                    }
                    else if (record.TotalItemsFailed > 0)
                    {
                        status = "warning";
                        actionText = "部分清理";
                        cleanDetails = $"成功 {record.TotalItemsCleaned} 项，跳过 {record.TotalItemsFailed} 项，释放 {FormatSize(record.TotalSpaceFreed)}";
                        if (!string.IsNullOrEmpty(record.ErrorMessage))
                        {
                            cleanDetails += $"\n⚠️ {record.ErrorMessage}";
                        }
                    }
                    else
                    {
                        status = "success";
                        actionText = "清理完成";
                        cleanDetails = $"成功清理 {record.TotalItemsCleaned} 个文件，释放 {FormatSize(record.TotalSpaceFreed)}";
                    }
                    
                    // 添加插件摘要
                    if (!string.IsNullOrEmpty(record.PluginSummary) && record.PluginSummary != "无")
                    {
                        cleanDetails += $"\n🧹 {record.PluginSummary}";
                    }
                    
                    cleanGroup.Records.Add(new HistoryRecordItem
                    {
                        Time = record.CleanDate.ToString("yyyy-MM-dd HH:mm:ss"),
                        Action = actionText,
                        Details = cleanDetails,
                        Status = status
                    });
                }
            }

            // 更新最后清理日期
            if (cleanHistory.Any())
            {
                LastCleanDate = cleanHistory.First().CleanDate.ToString("MM-dd");
            }

            // 更新总历史记录数
            TotalHistoryCount = HistoryRecords.Sum(g => g.Records.Count);

            _logger.LogInformation("历史记录加载完成，扫描 {ScanCount} 条，清理 {CleanCount} 条", 
                scanHistory.Count, cleanHistory.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "加载历史记录失败");
        }
    }

    /// <summary>
    /// 格式化文件大小
    /// </summary>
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

    /// <summary>
    /// 刷新命令
    /// </summary>
    [RelayCommand]
    private async Task RefreshAsync()
    {
        _logger.LogInformation("刷新数据库统计信息");
        await LoadStatisticsAsync();
        await LoadHistoryFromDatabaseAsync();
    }

    /// <summary>
    /// 页面导航时刷新（供页面调用）
    /// </summary>
    public async Task RefreshOnNavigateAsync()
    {
        _logger.LogInformation("页面导航，刷新历史记录");
        await LoadHistoryFromDatabaseAsync();
    }

    /// <summary>
    /// 导出命令（暂未实现）
    /// </summary>
    [RelayCommand]
    private void Export()
    {
        // 导出功能暂未实现
        _logger.LogWarning("导出数据库功能暂未实现");
    }

    /// <summary>
    /// 清空历史记录命令
    /// </summary>
    [RelayCommand]
    private async Task ClearHistoryAsync()
    {
        if (_historyService == null)
        {
            await _dialogService.ShowWarningAsync("提示", "历史记录服务不可用");
            return;
        }

        var confirmed = await _dialogService.ShowConfirmAsync("确认清空", "确定要清空所有扫描和清理历史记录吗？\n此操作不可恢复。");
        if (!confirmed) return;

        try
        {
            await _historyService.ClearAllHistoryAsync();
            
            // 立即清空界面上的历史记录列表（使用ClearRecords方法通知UI更新）
            foreach (var group in HistoryRecords)
            {
                group.ClearRecords();
            }
            
            // 重置统计数据
            TotalCleanCount = 0;
            ItemsCleaned = 0;
            SpaceFreed = "0 B";
            TotalHistoryCount = 0;
            LastCleanDate = "--";
            
            _logger.LogInformation("历史记录已清空，界面已更新");
            await _dialogService.ShowSuccessAsync("成功", "历史记录已清空");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "清空历史记录失败");
            await _dialogService.ShowErrorAsync("错误", $"清空历史记录失败: {ex.Message}");
        }
    }

    /// <summary>
    /// 打开表格编辑器
    /// </summary>
    private async void OpenTableEditor(string tableName)
    {
        _logger.LogInformation("打开表格编辑器: {TableName}", tableName);
        await _windowService.ShowDialogAsync<Views.Windows.TableEditorWindow, TableEditorViewModel>(async vm =>
        {
            await vm.LoadTableAsync(tableName);
        });
        
        // 窗体关闭后刷新统计
        await LoadStatisticsAsync();
    }

    /// <summary>
    /// 加载流氓软件规则统计
    /// </summary>
    private async Task LoadRogueRulesStatsAsync()
    {
        try
        {
            var dbPath = DatabasePathHelper.GetFileTypesDatabasePath();
            if (!File.Exists(dbPath)) return;

            await using var connection = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={dbPath}");
            await connection.OpenAsync();

            // 获取目录特征数量
            await using var folderCmd = connection.CreateCommand();
            folderCmd.CommandText = "SELECT COUNT(*) FROM RogueFolderPatterns WHERE IsEnabled = 1";
            RogueFolderCount = Convert.ToInt32(await folderCmd.ExecuteScalarAsync());

            // 获取签名数量
            await using var signCmd = connection.CreateCommand();
            signCmd.CommandText = "SELECT COUNT(*) FROM RogueSignatures WHERE IsEnabled = 1";
            RogueSignatureCount = Convert.ToInt32(await signCmd.ExecuteScalarAsync());

            // 获取上次更新时间
            await using var metaCmd = connection.CreateCommand();
            metaCmd.CommandText = "SELECT Value FROM RogueMetadata WHERE Key = 'LastUpdateTime'";
            var lastUpdate = await metaCmd.ExecuteScalarAsync();
            if (lastUpdate != null && DateTime.TryParse(lastUpdate.ToString(), out var dt))
            {
                RogueRulesLastUpdate = dt.ToString("yyyy-MM-dd HH:mm");
            }

            _logger.LogInformation("流氓软件规则统计: 目录={Folders}, 签名={Signs}, 更新时间={Time}",
                RogueFolderCount, RogueSignatureCount, RogueRulesLastUpdate);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "加载流氓软件规则统计失败");
        }
    }

    /// <summary>
    /// 在线更新流氓软件规则
    /// </summary>
    [RelayCommand]
    private async Task UpdateRogueRulesAsync()
    {
        if (IsUpdatingRogueRules) return;

        // 加载自定义源配置
        await LoadCustomSourceConfigAsync();

        var sourceInfo = UseCustomSource && !string.IsNullOrEmpty(CustomFolderUrl)
            ? "自定义数据源"
            : "SoftCnKiller 项目 (Gitee)";

        var confirmed = await _dialogService.ShowConfirmAsync(
            "更新流氓软件规则",
            $"将下载最新的流氓软件检测规则。\n\n" +
            $"数据来源: {sourceInfo}\n" +
            $"包含: 目录特征库 + 数字签名黑名单\n\n" +
            $"更新将覆盖现有的在线规则数据。\n" +
            $"是否继续？");

        if (!confirmed) return;

        IsUpdatingRogueRules = true;
        RogueRulesUpdateStatus = "正在连接服务器...";

        try
        {
            var dbPath = DatabasePathHelper.GetFileTypesDatabasePath();
            
            using var httpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

            // 确定使用的 URL
            var folderUrl = UseCustomSource && !string.IsNullOrEmpty(CustomFolderUrl) 
                ? CustomFolderUrl : DefaultFolderUrl;
            var signUrl = UseCustomSource && !string.IsNullOrEmpty(CustomSignUrl) 
                ? CustomSignUrl : DefaultSignUrl;

            RogueRulesUpdateStatus = "正在下载目录特征库...";
            var folderContent = await DownloadFileAsync(httpClient, folderUrl);
            
            if (string.IsNullOrEmpty(folderContent))
            {
                await _dialogService.ShowErrorAsync("更新失败", "无法下载目录特征库，请检查网络连接或更新源地址");
                return;
            }

            RogueRulesUpdateStatus = "正在下载签名黑名单...";
            var signContent = await DownloadFileAsync(httpClient, signUrl);
            
            if (string.IsNullOrEmpty(signContent))
            {
                await _dialogService.ShowErrorAsync("更新失败", "无法下载签名黑名单，请检查网络连接或更新源地址");
                return;
            }

            // 解析数据
            var folders = folderContent.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
                .Where(l => !string.IsNullOrWhiteSpace(l) && !l.StartsWith("#"))
                .Select(l => l.Trim())
                .Distinct()
                .ToList();
            var signatures = signContent.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
                .Where(l => !string.IsNullOrWhiteSpace(l) && !l.StartsWith("#"))
                .Select(l => l.Trim())
                .Distinct()
                .ToList();

            if (folders.Count < 10)
            {
                await _dialogService.ShowWarningAsync("数据异常", 
                    $"下载的目录特征数据量过少 ({folders.Count} 条)，可能下载不完整或格式错误");
                return;
            }

            RogueRulesUpdateStatus = $"正在导入 {folders.Count} 条目录特征...";
            
            await using var connection = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={dbPath}");
            await connection.OpenAsync();

            using var transaction = connection.BeginTransaction();

            try
            {
                // 先删除所有在线数据（确保完全覆盖）
                await using var clearCmd = connection.CreateCommand();
                clearCmd.Transaction = transaction;
                clearCmd.CommandText = "DELETE FROM RogueFolderPatterns WHERE Source = 'online'";
                var deletedFolders = await clearCmd.ExecuteNonQueryAsync();
                clearCmd.CommandText = "DELETE FROM RogueSignatures WHERE Source = 'online'";
                var deletedSigns = await clearCmd.ExecuteNonQueryAsync();
                
                _logger.LogInformation("清理旧数据: 目录={Folders}, 签名={Signs}", deletedFolders, deletedSigns);

                // 导入目录特征（使用 INSERT OR IGNORE 避免与内置数据冲突）
                await using var folderCmd = connection.CreateCommand();
                folderCmd.Transaction = transaction;
                folderCmd.CommandText = @"INSERT OR IGNORE INTO RogueFolderPatterns 
                    (FolderName, Source, IsEnabled, CreatedAt, UpdatedAt) 
                    VALUES (@name, 'online', 1, datetime('now'), datetime('now'))";
                var folderParam = folderCmd.CreateParameter();
                folderParam.ParameterName = "@name";
                folderCmd.Parameters.Add(folderParam);

                var importedFolders = 0;
                foreach (var folder in folders)
                {
                    folderParam.Value = folder;
                    importedFolders += await folderCmd.ExecuteNonQueryAsync();
                }

                RogueRulesUpdateStatus = $"正在导入 {signatures.Count} 条签名黑名单...";

                // 导入签名
                await using var signCmd = connection.CreateCommand();
                signCmd.Transaction = transaction;
                signCmd.CommandText = @"INSERT OR IGNORE INTO RogueSignatures 
                    (SignatureName, Source, IsEnabled, CreatedAt, UpdatedAt) 
                    VALUES (@name, 'online', 1, datetime('now'), datetime('now'))";
                var signParam = signCmd.CreateParameter();
                signParam.ParameterName = "@name";
                signCmd.Parameters.Add(signParam);

                var importedSigns = 0;
                foreach (var sign in signatures)
                {
                    signParam.Value = sign;
                    importedSigns += await signCmd.ExecuteNonQueryAsync();
                }

                // 更新元数据
                await using var metaCmd = connection.CreateCommand();
                metaCmd.Transaction = transaction;
                metaCmd.CommandText = "INSERT OR REPLACE INTO RogueMetadata (Key, Value, UpdatedAt) VALUES ('LastUpdateTime', datetime('now'), datetime('now'))";
                await metaCmd.ExecuteNonQueryAsync();
                metaCmd.CommandText = $"INSERT OR REPLACE INTO RogueMetadata (Key, Value, UpdatedAt) VALUES ('LastUpdateStats', 'Folders:{importedFolders},Signs:{importedSigns}', datetime('now'))";
                await metaCmd.ExecuteNonQueryAsync();
                metaCmd.CommandText = $"INSERT OR REPLACE INTO RogueMetadata (Key, Value, UpdatedAt) VALUES ('LastUpdateSource', '{(UseCustomSource ? "custom" : "default")}', datetime('now'))";
                await metaCmd.ExecuteNonQueryAsync();

                transaction.Commit();

                // 重新统计实际数量
                await LoadRogueRulesStatsAsync();

                _logger.LogInformation("流氓软件规则更新成功: 导入目录={Folders}, 导入签名={Signs}", importedFolders, importedSigns);

                await _dialogService.ShowSuccessAsync("更新成功", 
                    $"流氓软件规则已更新！\n\n" +
                    $"目录特征: {RogueFolderCount} 条\n" +
                    $"签名黑名单: {RogueSignatureCount} 条");

                await LoadStatisticsAsync();
            }
            catch
            {
                transaction.Rollback();
                throw;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "更新流氓软件规则失败");
            await _dialogService.ShowErrorAsync("更新失败", $"更新流氓软件规则失败: {ex.Message}");
        }
        finally
        {
            IsUpdatingRogueRules = false;
            RogueRulesUpdateStatus = "";
        }
    }

    /// <summary>
    /// 下载文件内容（强制 UTF-8 编码）
    /// </summary>
    private async Task<string?> DownloadFileAsync(HttpClient client, string url)
    {
        try
        {
            // 下载原始字节
            var bytes = await client.GetByteArrayAsync(url);
            
            // 跳过 BOM（如果有）
            int startIndex = 0;
            if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
            {
                startIndex = 3; // UTF-8 BOM
            }
            else if (bytes.Length >= 2 && bytes[0] == 0xFF && bytes[1] == 0xFE)
            {
                // UTF-16 LE BOM - 用 UTF-16 解码
                return Encoding.Unicode.GetString(bytes, 2, bytes.Length - 2);
            }
            else if (bytes.Length >= 2 && bytes[0] == 0xFE && bytes[1] == 0xFF)
            {
                // UTF-16 BE BOM
                return Encoding.BigEndianUnicode.GetString(bytes, 2, bytes.Length - 2);
            }
            
            // 强制使用 UTF-8 解码
            return Encoding.UTF8.GetString(bytes, startIndex, bytes.Length - startIndex);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "下载文件失败: {Url}", url);
            return null;
        }
    }

    /// <summary>
    /// 加载自定义源配置
    /// </summary>
    private async Task LoadCustomSourceConfigAsync()
    {
        try
        {
            var dbPath = DatabasePathHelper.GetFileTypesDatabasePath();
            if (!File.Exists(dbPath)) return;

            await using var connection = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={dbPath}");
            await connection.OpenAsync();

            await using var cmd = connection.CreateCommand();
            cmd.CommandText = "SELECT Key, Value FROM RogueMetadata WHERE Key IN ('CustomFolderUrl', 'CustomSignUrl', 'UseCustomSource')";
            
            await using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                var key = reader.GetString(0);
                var value = reader.IsDBNull(1) ? "" : reader.GetString(1);
                
                switch (key)
                {
                    case "CustomFolderUrl":
                        CustomFolderUrl = value;
                        break;
                    case "CustomSignUrl":
                        CustomSignUrl = value;
                        break;
                    case "UseCustomSource":
                        UseCustomSource = value == "1" || value.Equals("true", StringComparison.OrdinalIgnoreCase);
                        break;
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "加载自定义源配置失败");
        }
    }

    /// <summary>
    /// 配置更新源
    /// </summary>
    [RelayCommand]
    private async Task ConfigureUpdateSourceAsync()
    {
        await LoadCustomSourceConfigAsync();

        // 使用输入对话框让用户配置
        var message = $"当前配置:\n" +
            $"• 使用自定义源: {(UseCustomSource ? "是" : "否")}\n" +
            $"• 目录特征URL: {(string.IsNullOrEmpty(CustomFolderUrl) ? "(默认)" : CustomFolderUrl)}\n" +
            $"• 签名黑名单URL: {(string.IsNullOrEmpty(CustomSignUrl) ? "(默认)" : CustomSignUrl)}\n\n" +
            $"默认源:\n" +
            $"• {DefaultFolderUrl}\n" +
            $"• {DefaultSignUrl}\n\n" +
            $"是否要切换到{(UseCustomSource ? "默认" : "自定义")}源？";

        var confirmed = await _dialogService.ShowConfirmAsync("配置更新源", message);
        if (!confirmed) return;

        try
        {
            var dbPath = DatabasePathHelper.GetFileTypesDatabasePath();
            await using var connection = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={dbPath}");
            await connection.OpenAsync();

            if (UseCustomSource)
            {
                // 切换回默认源
                await using var cmd = connection.CreateCommand();
                cmd.CommandText = "INSERT OR REPLACE INTO RogueMetadata (Key, Value, UpdatedAt) VALUES ('UseCustomSource', '0', datetime('now'))";
                await cmd.ExecuteNonQueryAsync();
                UseCustomSource = false;
                await _dialogService.ShowSuccessAsync("配置已更新", "已切换到默认更新源 (SoftCnKiller)");
            }
            else
            {
                // 让用户输入自定义URL - 这里简化处理，直接提示用户去数据库配置
                await _dialogService.ShowMessageAsync("配置自定义源", 
                    "请在数据库管理中编辑 RogueMetadata 表:\n\n" +
                    "1. 添加 Key='CustomFolderUrl', Value='你的目录特征URL'\n" +
                    "2. 添加 Key='CustomSignUrl', Value='你的签名黑名单URL'\n" +
                    "3. 设置 Key='UseCustomSource', Value='1'\n\n" +
                    "URL 应指向纯文本文件，每行一条规则。");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "配置更新源失败");
            await _dialogService.ShowErrorAsync("配置失败", $"保存配置失败: {ex.Message}");
        }
    }
}
