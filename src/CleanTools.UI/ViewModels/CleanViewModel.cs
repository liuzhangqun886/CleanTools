using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CleanTools.Core.Services.Config;
using CleanTools.Core.Services.History;
using CleanTools.Core.Helpers;
using CleanTools.SDK.Models;
using CleanTools.SDK.Interfaces;
using CleanTools.SDK.Abstractions;
using CleanTools.UI.Models;
using CleanTools.UI.Services;
using Microsoft.Extensions.Logging;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;

namespace CleanTools.UI.ViewModels;

/// <summary>
/// 清理页面 ViewModel
/// </summary>
public partial class CleanViewModel : ObservableObject
{
    private readonly CleanTools.PluginHost.PluginManager _pluginManager;
    private readonly IDialogService _dialogService;
    private readonly INavigationService _navigationService;
    private readonly IWhitelistService _whitelistService;
    private readonly IDatabaseService _databaseService;
    private readonly IHistoryService? _historyService;
    private readonly ILogger<CleanViewModel> _logger;
    private readonly ISettingsService? _settingsService;
    private bool _confirmBeforeClean = true;

    [ObservableProperty]
    private bool _isCleaning;

    [ObservableProperty]
    private int _progress;

    [ObservableProperty]
    private string _statusText = "准备清理...";

    [ObservableProperty]
    private int _selectedCount;

    [ObservableProperty]
    private long _selectedSize;

    [ObservableProperty]
    private bool _moveToRecycleBin = true;

    /// <summary>
    /// 数据库是否就绪
    /// </summary>
    [ObservableProperty]
    private bool _isDatabaseReady = true;

    /// <summary>
    /// 数据库状态文本
    /// </summary>
    [ObservableProperty]
    private string _databaseStatusText = "初始化成功";

    /// <summary>
    /// 是否正在更新数据库
    /// </summary>
    [ObservableProperty]
    private bool _isDatabaseUpdating;

    /// <summary>
    /// 总项目数（包含所有项目，不仅仅是已显示的）
    /// </summary>
    public int TotalItemCount => CleanResultGroups.Sum(g => g.TotalItemCount);

    /// <summary>
    /// 格式化的总大小（扫描到的所有内容）
    /// </summary>
    public string TotalSizeFormatted => FormatSize(CleanResultGroups.Sum(g => g.TotalSize));

    /// <summary>
    /// 格式化的选中大小
    /// </summary>
    public string SelectedSizeFormatted => FormatSize(SelectedSize);

    [ObservableProperty]
    private bool _createBackup = false;

    public ObservableCollection<ScanResultGroupViewModel> CleanResultGroups { get; } = new();

    public ObservableCollection<string> FileTypeCategories { get; } = new();
    public ObservableCollection<string> RiskLevels { get; } = new();
    public ObservableCollection<string> SizeRanges { get; } = new();
    public ObservableCollection<string> FileExtensions { get; } = new();
    public ObservableCollection<string> SortOptions { get; } = new();
    public ObservableCollection<string> SizeUnits { get; } = new();

    [ObservableProperty]
    private string _selectedFileTypeCategory = "全部";

    [ObservableProperty]
    private string _selectedRiskLevel = "全部";

    [ObservableProperty]
    private string _selectedSizeRange = "全部";

    [ObservableProperty]
    private string _selectedFileExtension = "全部";

    [ObservableProperty]
    private string _selectedSortOption = "大小（从大到小）";

    // 自定义大小范围（数值 + 单位），默认不限制（0 - 无穷大）
    [ObservableProperty]
    private double? _minSizeValue = null;

    [ObservableProperty]
    private string _minSizeUnit = "MB";

    [ObservableProperty]
    private double? _maxSizeValue = null;

    [ObservableProperty]
    private string _maxSizeUnit = "GB";

    /// <summary>
    /// 筛选栏可见性（扫描中隐藏，扫描完成后显示）
    /// </summary>
    [ObservableProperty]
    private bool _isFilterBarVisible = true;

    public CleanViewModel(
        CleanTools.PluginHost.PluginManager pluginManager,
        IDialogService dialogService,
        INavigationService navigationService,
        IWhitelistService whitelistService,
        IDatabaseService databaseService,
        ILogger<CleanViewModel> logger,
        IHistoryService? historyService = null,
        ISettingsService? settingsService = null)
    {
        _pluginManager = pluginManager ?? throw new ArgumentNullException(nameof(pluginManager));
        _dialogService = dialogService;
        _navigationService = navigationService;
        _whitelistService = whitelistService;
        _databaseService = databaseService;
        _historyService = historyService;
        _logger = logger;
        _settingsService = settingsService;

        InitializeSortOptions();
        InitializeSizeUnits();
        _ = LoadSettingsAsync();
    }

    private async Task LoadSettingsAsync()
    {
        if (_settingsService == null) return;
        try
        {
            MoveToRecycleBin = await _settingsService.GetAsync("clean.moveToRecycleBin", true);
            _confirmBeforeClean = await _settingsService.GetAsync("clean.confirmBeforeClean", true);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "加载清理设置失败");
        }
    }

    /// <summary>
    /// 加载扫描结果（从扫描页面传入分组）
    /// </summary>
    public void LoadScanResults(IEnumerable<ScanResultGroupViewModel> groups)
    {
        if (groups == null)
        {
            _logger.LogWarning("LoadScanResults 被调用，但传入的 groups 为 null");
            CleanResultGroups.Clear();
            return;
        }
        
        _logger.LogInformation("LoadScanResults 被调用，分组数: {Count}", groups.Count());
        CleanResultGroups.Clear();
        
        foreach (var group in groups)
        {
            if (group != null && group.Items != null)
            {
                _logger.LogInformation("加载分组: {CategoryName}, 项目数: {ItemCount}", 
                    group.CategoryName ?? "未命名", group.Items.Count);
                
                CleanResultGroups.Add(group);
                
                // 订阅选择变化（ViewModel已经处理了内部事件）
                group.PropertyChanged += (s, e) =>
                {
                    if (e.PropertyName == nameof(ScanResultGroupViewModel.SelectedSize) ||
                        e.PropertyName == nameof(ScanResultGroupViewModel.SelectedCount))
                    {
                        UpdateStatistics();
                    }
                };
            }
        }

        // 显示筛选栏
        IsFilterBarVisible = true;

        InitializeFilters();
        ApplyFilters();
        ApplySort();
        UpdateStatistics();
        
        // 异步填充文件识别信息（不阻塞UI）
        _ = FillFileIdentificationAsync();
    }

    /// <summary>
    /// 异步填充文件识别信息
    /// </summary>
    private async Task FillFileIdentificationAsync()
    {
        try
        {
            var fileIdentificationService = App.GetService<Core.Services.FileIdentification.IFileIdentificationService>();
            if (fileIdentificationService == null)
            {
                _logger.LogWarning("FileIdentificationService 未注册");
                return;
            }
            
            // 先重新加载规则缓存，确保使用最新的规则
            await fileIdentificationService.ReloadRulesAsync();
            _logger.LogInformation("文件识别规则已重新加载");
            
            // 收集所有文件和文件夹路径（文件夹也需要识别）
            var allItems = CleanResultGroups
                .SelectMany(g => g.AllItems)
                .Where(item => item.Type == SDK.Enums.CleanItemType.File || 
                               item.Type == SDK.Enums.CleanItemType.Folder ||
                               item.Type == SDK.Enums.CleanItemType.Directory)
                .ToList();
            
            if (!allItems.Any())
            {
                _logger.LogInformation("没有文件需要识别");
                return;
            }
            
            _logger.LogInformation("开始文件识别，共 {Count} 个文件", allItems.Count);
            
            // 批量识别文件
            var filePaths = allItems.Select(item => item.Path).ToList();
            var results = await fileIdentificationService.IdentifyFilesAsync(filePaths);
            
            var matchedCount = 0;
            
            // 填充识别结果到 ExtendedData
            foreach (var item in allItems)
            {
                if (results.TryGetValue(item.Path, out var result) && result.IsMatched)
                {
                    item.Model.ExtendedData["FileTypeCategory"] = result.Category;
                    item.Model.ExtendedData["FileTypeDisplayName"] = result.DisplayName;
                    item.Model.ExtendedData["FileTypeRiskLevel"] = result.RiskLevel;
                    matchedCount++;
                }
            }
            
            _logger.LogInformation("文件识别完成，匹配 {MatchedCount}/{TotalCount} 个文件", matchedCount, allItems.Count);
            
            // 在UI线程通知属性变化和刷新筛选器
            await System.Windows.Application.Current.Dispatcher.InvokeAsync(() =>
            {
                // 通知所有匹配项的属性变化
                foreach (var item in allItems)
                {
                    if (item.Model.ExtendedData.ContainsKey("FileTypeCategory"))
                    {
                        item.OnPropertyChanged(nameof(CleanItemViewModel.FileTypeCategory));
                        item.OnPropertyChanged(nameof(CleanItemViewModel.FileTypeDisplayName));
                        item.OnPropertyChanged(nameof(CleanItemViewModel.FileTypeRiskLevel));
                    }
                }
                
                // 重新初始化筛选器以包含新的分类（会自动保持或重置选择）
                InitializeFilters();
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "文件识别失败");
        }
    }

    /// <summary>
    /// 开始清理
    /// </summary>
    [RelayCommand(CanExecute = nameof(CanStartClean))]
    private async Task StartCleanAsync()
    {
        // 确认对话框（由 confirmBeforeClean 设置控制）
        if (_confirmBeforeClean)
        {
            var confirmed = await _dialogService.ShowConfirmAsync(
                "确认清理",
                $"确定要清理 {SelectedCount} 项吗？\n将释放 {FormatSize(SelectedSize)} 空间。\n\n" +
                (MoveToRecycleBin ? "文件将移动到回收站。" : "⚠️ 文件将被永久删除！"));

            if (!confirmed)
                return;
        }

        IsCleaning = true;
        var cleanStopwatch = Stopwatch.StartNew();
        var cleanId = Guid.NewGuid().ToString("N")[..8];
        int whitelistProtectedCount = 0; // 记录白名单保护数量
        string? skipReason = null; // 记录跳过原因

        try
        {
            _logger.LogInformation("开始清理 {Count} 项", SelectedCount);

            // 收集所有选中的项（包括子分组）
            var selectedItems = GetAllItemsFromGroups()
                .Where(i => i.IsSelected && i.IsVisible)
                .Select(i => i.Model)
                .ToList();

            _logger.LogInformation("选中了 {Count} 个项目", selectedItems.Count);

            // 白名单过滤
            var filteredItems = await _whitelistService.FilterWhitelistedItemsAsync(selectedItems);
            
            whitelistProtectedCount = selectedItems.Count - filteredItems.Count;
            if (whitelistProtectedCount > 0)
            {
                _logger.LogInformation("白名单保护: {ProtectedCount} 项被保护", whitelistProtectedCount);
                skipReason = $"白名单保护 {whitelistProtectedCount} 项";
                
                // 可选：提示用户有多少项被保护
                await _dialogService.ShowMessageAsync(
                    "白名单保护",
                    $"有 {whitelistProtectedCount} 项被白名单保护，已自动排除。\n\n" +
                    $"将清理 {filteredItems.Count} 项。"
                );
            }
            
            selectedItems = filteredItems;

            // 按模块分组
            var itemsByModule = selectedItems
                .GroupBy(i => i.PluginId)
                .ToDictionary(g => g.Key, g => g.AsEnumerable());

            _logger.LogInformation("分组结果: {Groups}", string.Join(", ", itemsByModule.Keys.Select(k => $"{k}({itemsByModule[k].Count()}项)")));

            var options = new CleanOptions
            {
                MoveToRecycleBin = MoveToRecycleBin,
                CreateBackup = CreateBackup,
                ContinueOnError = true
            };

            var progress = new Progress<CleanProgress>(p =>
            {
                Progress = (int)((double)p.ProcessedItems / p.TotalItems * 100);
                StatusText = $"正在清理: {p.CurrentFile}";
            });

            // 使用插件系统执行清理
            var results = new Dictionary<string, CleanResult>();
            
            foreach (var (pluginId, items) in itemsByModule)
            {
                try
                {
                    var plugin = _pluginManager.GetPlugin(pluginId);
                    if (plugin != null)
                    {
                        _logger.LogInformation("使用插件 {PluginId} 清理 {Count} 项", pluginId, items.Count());
                        var result = await plugin.CleanAsync(items, options, progress);
                        results[pluginId] = result;
                    }
                    else
                    {
                        _logger.LogWarning("未找到插件: {PluginId}", pluginId);
                        results[pluginId] = new CleanResult
                        {
                            Success = false,
                            Message = $"未找到插件: {pluginId}",
                            CleanedItems = 0,
                            FreedSpace = 0,
                            FailedItems = items.Select(i => i).ToList()
                        };
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "插件 {PluginId} 清理失败", pluginId);
                    results[pluginId] = new CleanResult
                    {
                        Success = false,
                        Message = $"清理失败: {ex.Message}",
                        CleanedItems = 0,
                        FreedSpace = 0,
                        FailedItems = items.Select(i => i).ToList()
                    };
                }
            }

            // 统计结果
            cleanStopwatch.Stop();
            var totalCleaned = results.Values.Sum(r => r.CleanedItems);
            var totalFreed = results.Values.Sum(r => r.FreedSpace);
            var totalFailed = results.Values.Sum(r => r.FailedItems.Count);

            StatusText = $"清理完成！已清理 {totalCleaned} 项";
            _logger.LogInformation("清理完成，成功 {Success} 项，失败 {Failed} 项", totalCleaned, totalFailed);

            // 生成插件清理摘要
            var pluginSummary = GenerateCleanPluginSummary(results);
            
            // 构建完整的清理说明（包含白名单保护信息）
            string? cleanNote = null;
            if (whitelistProtectedCount > 0)
            {
                cleanNote = $"白名单保护 {whitelistProtectedCount} 项已排除";
            }
            
            // 保存清理历史
            await SaveCleanHistoryAsync(cleanId, cleanStopwatch.ElapsedMilliseconds, 
                totalCleaned, totalFreed, totalFailed + whitelistProtectedCount, results.Count, "Completed", cleanNote, pluginSummary);

            // 移除已清理的项
            var allCleanedItems = results.Values
                .Where(r => r.Success)
                .SelectMany(r => r.SuccessItems)
                .ToList();
                
            foreach (var group in CleanResultGroups.ToList())
            {
                // 找到该分组中被清理的项
                var groupCleanedItems = group.Items
                    .Where(item => allCleanedItems.Any(cleaned => cleaned.Path == item.Path))
                    .ToList();
                    
                if (groupCleanedItems.Any())
                {
                    RemoveCleanedItems(group, groupCleanedItems);
                }
                
                // 如果分组为空，移除分组
                if (group.Items.Count == 0)
                {
                    CleanResultGroups.Remove(group);
                }
            }

            UpdateStatistics();

            // 显示详细清理报告
            var reportDialog = new Views.Dialogs.CleanReportDialog();
            var reportViewModel = new CleanReportViewModel();
            reportViewModel.LoadReport(results);
            reportDialog.DataContext = reportViewModel;
            reportDialog.Owner = System.Windows.Application.Current.MainWindow;
            reportDialog.ShowDialog();
        }
        catch (OperationCanceledException)
        {
            cleanStopwatch.Stop();
            _logger.LogInformation("清理操作被取消");
            StatusText = "清理被取消";
            await SaveCleanHistoryAsync(cleanId, cleanStopwatch.ElapsedMilliseconds, 0, 0, 0, 0, "Cancelled", null, null);
        }
        catch (IOException ex)
        {
            cleanStopwatch.Stop();
            _logger.LogError(ex, "清理失败(IO错误)");
            StatusText = "清理失败";
            await _dialogService.ShowErrorAsync("清理失败", ex.Message);
            await SaveCleanHistoryAsync(cleanId, cleanStopwatch.ElapsedMilliseconds, 0, 0, 0, 0, "Failed", ex.Message, null);
        }
        catch (UnauthorizedAccessException ex)
        {
            cleanStopwatch.Stop();
            _logger.LogError(ex, "清理失败(权限错误)");
            StatusText = "清理失败";
            await _dialogService.ShowErrorAsync("清理失败", ex.Message);
            await SaveCleanHistoryAsync(cleanId, cleanStopwatch.ElapsedMilliseconds, 0, 0, 0, 0, "Failed", ex.Message, null);
        }
        catch (Exception ex)
        {
            cleanStopwatch.Stop();
            // 作为最后手段，捕获其他未预期的异常
            _logger.LogError(ex, "清理失败(未预期错误)");
            StatusText = "清理失败";
            await _dialogService.ShowErrorAsync("清理失败", ex.Message);
            await SaveCleanHistoryAsync(cleanId, cleanStopwatch.ElapsedMilliseconds, 0, 0, 0, 0, "Failed", ex.Message, null);
        }
        finally
        {
            IsCleaning = false;
        }
    }

    /// <summary>
    /// 保存清理历史记录
    /// </summary>
    private async Task SaveCleanHistoryAsync(
        string cleanId, long durationMs, int itemsCleaned, long spaceFreed, 
        int itemsFailed, int pluginCount, string status, string? errorMessage, string? pluginSummary)
    {
        if (_historyService == null) return;
        
        try
        {
            var record = new CleanHistoryRecord
            {
                CleanId = cleanId,
                CleanDate = DateTime.Now,
                DurationMs = (int)durationMs,
                TotalItemsCleaned = itemsCleaned,
                TotalSpaceFreed = spaceFreed,
                TotalItemsFailed = itemsFailed,
                PluginCount = pluginCount,
                CleanOptions = MoveToRecycleBin ? "MoveToRecycleBin" : "PermanentDelete",
                Status = status,
                ErrorMessage = errorMessage,
                PluginSummary = pluginSummary
            };
            
            await _historyService.SaveCleanHistoryAsync(record);
            _logger.LogInformation("清理历史已保存: {CleanId}", cleanId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "保存清理历史失败");
        }
    }

    /// <summary>
    /// 生成插件清理摘要
    /// </summary>
    private string GenerateCleanPluginSummary(Dictionary<string, CleanResult> results)
    {
        var summaries = new List<string>();
        
        foreach (var (pluginId, result) in results)
        {
            if (result.CleanedItems > 0)
            {
                // 从插件管理器获取插件名称
                var pluginInfo = _pluginManager.GetAllPluginInfos().FirstOrDefault(p => p.Id == pluginId);
                var name = pluginInfo?.Name ?? pluginId;
                var size = FormatSize(result.FreedSpace);
                summaries.Add($"{name}({result.CleanedItems}项,{size})");
            }
        }
        
        return summaries.Any() ? string.Join(", ", summaries) : "无";
    }

    private bool CanStartClean() => !IsCleaning && SelectedCount > 0;

    /// <summary>
    /// 是否全选状态
    /// </summary>
    [ObservableProperty]
    private bool _isAllSelected;

    /// <summary>
    /// 安全清理项数量（低风险项）
    /// </summary>
    public int SafeCleanCount => GetAllItemsFromGroups().Count(i => i.Risk == SDK.Enums.RiskLevel.Low);

    /// <summary>
    /// 安全清理项大小
    /// </summary>
    public long SafeCleanSize => GetAllItemsFromGroups().Where(i => i.Risk == SDK.Enums.RiskLevel.Low).Sum(i => i.Size);

    /// <summary>
    /// 格式化的安全清理大小
    /// </summary>
    public string SafeCleanSizeFormatted => FormatSize(SafeCleanSize);

    /// <summary>
    /// 全选/取消全选
    /// </summary>
    [RelayCommand]
    private void ToggleSelectAll()
    {
        var allSelected = CleanResultGroups.All(g => g.IsSelected == true);
        foreach (var group in CleanResultGroups)
        {
            group.IsSelected = !allSelected;
        }
        IsAllSelected = !allSelected;
    }

    /// <summary>
    /// 安全清理 - 只选择低风险项
    /// </summary>
    [RelayCommand]
    private async Task SelectSafeItemsAsync()
    {
        var safeCount = 0;
        var safeSize = 0L;

        foreach (var group in CleanResultGroups)
        {
            foreach (var item in group.Items)
            {
                var isSafe = item.Risk == SDK.Enums.RiskLevel.Low;
                item.IsSelected = isSafe;
                if (isSafe)
                {
                    safeCount++;
                    safeSize += item.Size;
                }
            }
            group.RefreshStatistics();
        }

        UpdateStatistics();

        if (safeCount > 0)
        {
            await _dialogService.ShowSuccessAsync(
                "安全清理模式",
                $"已选择 {safeCount} 个低风险项目\n共 {FormatSize(safeSize)}\n\n这些项目可以安全删除，不会影响系统或应用程序。");
        }
        else
        {
            await _dialogService.ShowMessageAsync(
                "安全清理模式",
                "没有找到低风险项目。\n\n当前扫描结果中的所有项目都需要谨慎处理。");
        }
    }

    /// <summary>
    /// 重新扫描（返回扫描页面）
    /// </summary>
    [RelayCommand]
    private void Rescan()
    {
        _logger.LogInformation("用户点击重新扫描，返回扫描页面");
        
        // 导航回扫描页面
        _navigationService.NavigateTo(typeof(Views.Pages.ScanPage));
    }

    /// <summary>
    /// 点击数据库状态，触发更新
    /// </summary>
    [RelayCommand]
    private async Task UpdateDatabaseAsync()
    {
        if (IsDatabaseUpdating)
            return;

        try
        {
            IsDatabaseUpdating = true;
            DatabaseStatusText = "正在更新";
            _logger.LogInformation("开始更新数据库");

            // 强制 UI 更新
            await Task.Delay(100);

            // 初始化数据库
            var initialized = await _databaseService.InitializeAsync();
            if (!initialized)
            {
                throw new Exception("数据库初始化失败");
            }

            // 检查数据库是否就绪
            var isReady = await _databaseService.IsReadyAsync();
            IsDatabaseReady = isReady;

            if (!isReady)
            {
                throw new Exception("数据库未就绪");
            }

            // 延迟1秒让用户看到更新过程
            await Task.Delay(1000);

            DatabaseStatusText = "初始化成功";
            _logger.LogInformation("数据库更新完成");
        }
        catch (Exception ex)
        {
            IsDatabaseReady = false;
            DatabaseStatusText = "更新失败";
            _logger.LogError(ex, "数据库更新失败");
        }
        finally
        {
            IsDatabaseUpdating = false;
        }
    }

    /// <summary>
    /// 更新统计信息
    /// </summary>
    private void UpdateStatistics()
    {
        // 使用分组的统计数据（包含所有项目，不仅仅是已显示的）
        SelectedCount = CleanResultGroups.Sum(g => g.SelectedCount);
        SelectedSize = CleanResultGroups.Sum(g => g.SelectedSize);
        
        // 更新全选状态
        IsAllSelected = CleanResultGroups.Any() && CleanResultGroups.All(g => g.IsSelected == true);
        
        // 通知计算属性变化
        OnPropertyChanged(nameof(TotalItemCount));
        OnPropertyChanged(nameof(TotalSizeFormatted));
        OnPropertyChanged(nameof(SelectedSizeFormatted));
        OnPropertyChanged(nameof(SafeCleanCount));
        OnPropertyChanged(nameof(SafeCleanSize));
        OnPropertyChanged(nameof(SafeCleanSizeFormatted));
        
        // 通知命令状态变化
        StartCleanCommand.NotifyCanExecuteChanged();
    }

    private void InitializeFilters()
    {
        // 保存当前选择
        var savedCategory = SelectedFileTypeCategory;
        var savedRisk = SelectedRiskLevel;
        var savedExtension = SelectedFileExtension;
        
        FileTypeCategories.Clear();
        RiskLevels.Clear();
        SizeRanges.Clear();
        FileExtensions.Clear();

        FileTypeCategories.Add("全部");
        RiskLevels.Add("全部");
        FileExtensions.Add("全部");

        var items = GetAllItemsFromGroups();

        var categories = items
            .Select(i => i.FileTypeCategory)
            .Where(c => !string.IsNullOrWhiteSpace(c))
            .Distinct()
            .OrderBy(c => c);

        foreach (var category in categories)
        {
            FileTypeCategories.Add(category!);
        }

        var risks = items
            .Select(i => i.FileTypeRiskLevel)
            .Where(r => !string.IsNullOrWhiteSpace(r))
            .Distinct()
            .OrderBy(r => r);

        foreach (var risk in risks)
        {
            RiskLevels.Add(risk!);
        }

        var extensions = items
            .Select(i => i.FileExtension)
            .Where(e => !string.IsNullOrWhiteSpace(e))
            .Distinct()
            .OrderBy(e => e);

        foreach (var ext in extensions)
        {
            FileExtensions.Add(ext);
        }

        SizeRanges.Add("全部");
        SizeRanges.Add("小于 100 MB");
        SizeRanges.Add("100 MB - 500 MB");
        SizeRanges.Add("500 MB - 1 GB");
        SizeRanges.Add("1 GB - 5 GB");
        SizeRanges.Add("大于 5 GB");
        
        // 恢复选择（如果仍然有效），否则重置为"全部"
        SelectedFileTypeCategory = FileTypeCategories.Contains(savedCategory) ? savedCategory : "全部";
        SelectedRiskLevel = RiskLevels.Contains(savedRisk) ? savedRisk : "全部";
        SelectedFileExtension = FileExtensions.Contains(savedExtension) ? savedExtension : "全部";
    }

    partial void OnSelectedFileTypeCategoryChanged(string value)
    {
        ApplyFilters();
        UpdateStatistics();
    }

    partial void OnSelectedRiskLevelChanged(string value)
    {
        ApplyFilters();
        UpdateStatistics();
    }

    partial void OnSelectedSizeRangeChanged(string value)
    {
        ApplyFilters();
        UpdateStatistics();
    }

    partial void OnSelectedFileExtensionChanged(string value)
    {
        ApplyFilters();
        UpdateStatistics();
    }

    partial void OnSelectedSortOptionChanged(string value)
    {
        ApplySort();
    }

    partial void OnMinSizeValueChanged(double? value)
    {
        NormalizeSizeRange();
        ApplyFilters();
        UpdateStatistics();
    }

    partial void OnMaxSizeValueChanged(double? value)
    {
        NormalizeSizeRange();
        ApplyFilters();
        UpdateStatistics();
    }

    partial void OnMinSizeUnitChanged(string value)
    {
        NormalizeSizeRange();
        ApplyFilters();
        UpdateStatistics();
    }

    partial void OnMaxSizeUnitChanged(string value)
    {
        NormalizeSizeRange();
        ApplyFilters();
        UpdateStatistics();
    }

    private void ApplyFilters()
    {
        foreach (var group in CleanResultGroups)
        {
            ApplyFiltersToGroup(group);
        }
    }

    /// <summary>
    /// 应用筛选器到分组
    /// </summary>
    private void ApplyFiltersToGroup(ScanResultGroupViewModel group)
    {
        var hasVisibleItem = false;
        foreach (var item in group.Items)
        {
            var visible = MatchFilters(item);
            item.IsVisible = visible;
            if (visible)
            {
                hasVisibleItem = true;
            }
        }

        _logger.LogInformation("分组 {CategoryName}: hasVisibleItem={HasVisibleItem}, ItemCount={ItemCount}", 
            group.CategoryName, hasVisibleItem, group.Items.Count);
        
        group.IsVisible = hasVisibleItem;
        group.RefreshStatistics();
    }

    private bool MatchFilters(CleanItemViewModel item)
    {
        // 如果过滤条件是"全部"，则不过滤该属性
        if (SelectedFileTypeCategory != "全部")
        {
            // 如果项目的 FileTypeCategory 为 null，则不过滤（显示所有项目）
            if (!string.IsNullOrEmpty(item.FileTypeCategory) &&
                !string.Equals(item.FileTypeCategory, SelectedFileTypeCategory, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
        }

        if (SelectedRiskLevel != "全部")
        {
            // 如果项目的 FileTypeRiskLevel 为 null，则不过滤（显示所有项目）
            if (!string.IsNullOrEmpty(item.FileTypeRiskLevel) &&
                !string.Equals(item.FileTypeRiskLevel, SelectedRiskLevel, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
        }

        if (SelectedFileExtension != "全部")
        {
            // 如果项目的 FileExtension 为 null 或空，则不过滤（显示所有项目）
            if (!string.IsNullOrEmpty(item.FileExtension) &&
                !string.Equals(item.FileExtension, SelectedFileExtension, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
        }

        if (!IsInCustomSizeRange(item.Size))
        {
            return false;
        }

        return true;
    }

    /// <summary>
    /// 调试方法：检查项目的过滤属性
    /// </summary>
    private void DebugItemFilters(CleanItemViewModel item)
    {
        _logger.LogInformation(
            "项目过滤属性 - Name={Name}, FileTypeCategory={FileTypeCategory}, FileTypeRiskLevel={FileTypeRiskLevel}, FileExtension={FileExtension}, Size={Size}",
            item.Name, item.FileTypeCategory ?? "null", item.FileTypeRiskLevel ?? "null", item.FileExtension ?? "null", item.Size);
    }

    private static bool IsInSizeRange(long size, string range)
    {
        const long oneHundredMb = 100L * 1024 * 1024;
        const long fiveHundredMb = 500L * 1024 * 1024;
        const long oneGb = 1024L * 1024 * 1024;
        const long fiveGb = 5L * 1024 * 1024 * 1024;

        return range switch
        {
            "小于 100 MB" => size < oneHundredMb,
            "100 MB - 500 MB" => size >= oneHundredMb && size < fiveHundredMb,
            "500 MB - 1 GB" => size >= fiveHundredMb && size < oneGb,
            "1 GB - 5 GB" => size >= oneGb && size <= fiveGb,
            "大于 5 GB" => size > fiveGb,
            _ => true
        };
    }

    private void InitializeSizeUnits()
    {
        SizeUnits.Clear();
        SizeUnits.Add("MB");
        SizeUnits.Add("GB");
        SizeUnits.Add("TB");

        if (!SizeUnits.Contains(MinSizeUnit))
        {
            MinSizeUnit = SizeUnits.First();
        }

        if (!SizeUnits.Contains(MaxSizeUnit))
        {
            MaxSizeUnit = SizeUnits.First();
        }
    }

    private void NormalizeSizeRange()
    {
        var minBytes = ToBytes(MinSizeValue, MinSizeUnit);
        var maxBytes = ToBytes(MaxSizeValue, MaxSizeUnit);

        if (!minBytes.HasValue || !maxBytes.HasValue)
        {
            return;
        }

        if (maxBytes.Value >= minBytes.Value)
        {
            return;
        }

        if (MinSizeValue.HasValue && MaxSizeValue.HasValue && MaxSizeValue.Value > MinSizeValue.Value)
        {
            var orderedUnits = new[] { "MB", "GB", "TB" };
            var currentIndex = Array.IndexOf(orderedUnits, MaxSizeUnit);
            if (currentIndex < 0)
            {
                currentIndex = 0;
            }

            for (var i = currentIndex; i < orderedUnits.Length; i++)
            {
                var candidateUnit = orderedUnits[i];
                var candidateBytes = ToBytes(MaxSizeValue, candidateUnit);
                if (candidateBytes.HasValue && candidateBytes.Value >= minBytes.Value)
                {
                    if (MaxSizeUnit != candidateUnit)
                    {
                        MaxSizeUnit = candidateUnit;
                    }

                    return;
                }
            }
        }

        if (MaxSizeValue != MinSizeValue || MaxSizeUnit != MinSizeUnit)
        {
            MaxSizeValue = MinSizeValue;
            MaxSizeUnit = MinSizeUnit;
        }
    }

    private bool IsInCustomSizeRange(long size)
    {
        var minBytes = ToBytes(MinSizeValue, MinSizeUnit);
        var maxBytes = ToBytes(MaxSizeValue, MaxSizeUnit);

        if (minBytes.HasValue && size < minBytes.Value)
        {
            return false;
        }

        if (maxBytes.HasValue && size > maxBytes.Value)
        {
            return false;
        }

        return true;
    }

    private static long? ToBytes(double? value, string unit)
    {
        if (!value.HasValue || value.Value <= 0)
        {
            return null;
        }

        double factor = unit switch
        {
            "MB" => 1024d * 1024,
            "GB" => 1024d * 1024 * 1024,
            "TB" => 1024d * 1024 * 1024 * 1024,
            _ => 1d
        };

        var bytes = value.Value * factor;
        if (bytes > long.MaxValue)
        {
            return long.MaxValue;
        }

        return (long)bytes;
    }

    private void InitializeSortOptions()
    {
        SortOptions.Clear();
        SortOptions.Add("大小（从大到小）");
        SortOptions.Add("大小（从小到大）");
        SortOptions.Add("名称（A-Z）");
        SortOptions.Add("名称（Z-A）");
        SortOptions.Add("修改时间（新→旧）");
        SortOptions.Add("修改时间（旧→新）");
        SortOptions.Add("类型（A-Z）");
        SortOptions.Add("磁盘（A-Z）");
        SortOptions.Add("目录（A-Z）");

        if (!SortOptions.Contains(SelectedSortOption))
        {
            SelectedSortOption = SortOptions.First();
        }
    }

    private void ApplySort()
    {
        foreach (var group in CleanResultGroups)
        {
            ApplySortToGroup(group);
        }
    }

    /// <summary>
    /// 应用排序到分组
    /// </summary>
    private void ApplySortToGroup(ScanResultGroupViewModel group)
    {
        var sorted = SortGroupItems(group.Items).ToList();
        group.Items.Clear();
        foreach (var item in sorted)
        {
            group.Items.Add(item);
        }
    }

    private IEnumerable<CleanItemViewModel> SortGroupItems(IEnumerable<CleanItemViewModel> items)
    {
        return SelectedSortOption switch
        {
            "大小（从小到大）" => items.OrderBy(i => i.Size),
            "名称（A-Z）" => items.OrderBy(i => i.Name, StringComparer.OrdinalIgnoreCase),
            "名称（Z-A）" => items.OrderByDescending(i => i.Name, StringComparer.OrdinalIgnoreCase),
            "修改时间（新→旧）" => items.OrderByDescending(i => i.ModifiedTime ?? DateTime.MinValue),
            "修改时间（旧→新）" => items.OrderBy(i => i.ModifiedTime ?? DateTime.MinValue),
            "类型（A-Z）" => items
                .OrderBy(i => i.FileTypeCategory ?? string.Empty, StringComparer.OrdinalIgnoreCase)
                .ThenBy(i => i.Name, StringComparer.OrdinalIgnoreCase),
            "磁盘（A-Z）" => items
                .OrderBy(i => i.DriveRoot, StringComparer.OrdinalIgnoreCase)
                .ThenBy(i => i.Path, StringComparer.OrdinalIgnoreCase),
            "目录（A-Z）" => items
                .OrderBy(i => i.DirectoryPath, StringComparer.OrdinalIgnoreCase)
                .ThenBy(i => i.Name, StringComparer.OrdinalIgnoreCase),
            _ => items.OrderByDescending(i => i.Size)
        };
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
    /// 移除已清理的项
    /// </summary>
    private void RemoveCleanedItems(ScanResultGroupViewModel group, List<CleanItemViewModel> cleanedItems)
    {
        // 移除已清理的项
        foreach (var item in cleanedItems)
        {
            group.Items.Remove(item);
        }
        group.RefreshStatistics();
    }

    /// <summary>
    /// 获取所有分组的所有项（扁平化）
    /// </summary>
    private IEnumerable<CleanItemViewModel> GetAllItemsFromGroups()
    {
        return CleanResultGroups.SelectMany(g => g.Items);
    }

    #region 右键菜单命令

    /// <summary>
    /// 打开文件所在文件夹
    /// </summary>
    [RelayCommand]
    private void OpenFileLocation(CleanItemViewModel? item)
    {
        if (item == null) return;

        try
        {
            var path = item.Path;
            if (File.Exists(path))
            {
                // 打开文件夹并选中文件
                Process.Start("explorer.exe", $"/select,\"{path}\"");
            }
            else if (Directory.Exists(path))
            {
                // 直接打开文件夹
                Process.Start("explorer.exe", $"\"{path}\"");
            }
            else
            {
                // 文件不存在，尝试打开父目录
                var directory = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(directory) && Directory.Exists(directory))
                {
                    Process.Start("explorer.exe", $"\"{directory}\"");
                }
                else
                {
                    _dialogService.ShowWarningAsync("无法打开", "文件或文件夹不存在");
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "打开文件位置失败: {Path}", item.Path);
            _dialogService.ShowErrorAsync("打开失败", $"无法打开文件位置: {ex.Message}");
        }
    }

    /// <summary>
    /// 添加文件类型到数据库（创建文件识别规则）
    /// </summary>
    [RelayCommand]
    private async Task AddToDatabase(CleanItemViewModel? item)
    {
        if (item == null) return;

        try
        {
            var dialog = new Views.Windows.AddFileTypeDialog(item)
            {
                Owner = System.Windows.Application.Current.MainWindow
            };

            if (dialog.ShowDialog() == true && dialog.Result != null)
            {
                var result = dialog.Result;
                
                // 创建文件识别规则
                await InsertFileIdentificationRule(result);
                
                // 构建匹配模式描述
                var patternDesc = result.RuleType switch
                {
                    "PathPattern" => $"路径模式: {result.PathPattern}",
                    "FileNamePattern" => $"文件名模式: {result.FileNamePattern}",
                    "Extension" => $"扩展名: {result.Extension}",
                    _ => $"模式: {result.PathPattern ?? result.FileNamePattern ?? result.Extension}"
                };
                
                await _dialogService.ShowSuccessAsync("添加成功", 
                    $"已为 {result.DisplayName} 创建识别规则。\n\n" +
                    $"{patternDesc}\n" +
                    "下次扫描时将自动识别匹配的文件。");
                
                _logger.LogInformation("添加文件识别规则: {DisplayName}, 类型: {RuleType}", 
                    result.DisplayName, result.RuleType);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "添加文件识别规则失败");
            await _dialogService.ShowErrorAsync("添加失败", $"无法添加识别规则: {ex.Message}");
        }
    }

    /// <summary>
    /// 插入文件识别规则到数据库
    /// </summary>
    private async Task InsertFileIdentificationRule(Views.Windows.FileTypeDialogResult result)
    {
        var dbPath = DatabasePathHelper.GetFileTypesDatabasePath();
        _logger.LogInformation("准备插入文件识别规则: {DisplayName}, 规则类型: {RuleType}, 数据库路径: {DbPath}", 
            result.DisplayName, result.RuleType, dbPath);
        
        using var connection = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={dbPath}");
        await connection.OpenAsync();
        
        // 创建规则名称
        var ruleName = $"用户规则: {result.DisplayName}";
        
        // 根据规则类型确定匹配模式
        var pathPattern = result.PathPattern;
        var fileNamePattern = result.FileNamePattern;
        var extension = result.RuleType == "Extension" ? result.Extension : null;
        
        // 检查是否已存在相同模式的规则
        bool exists;
        using (var checkCmd = connection.CreateCommand())
        {
            checkCmd.CommandText = @"
                SELECT COUNT(*) FROM FileIdentificationRules
                WHERE (PathPattern = @pathPattern OR (@pathPattern IS NULL AND PathPattern IS NULL))
                  AND (FileNamePattern = @fileNamePattern OR (@fileNamePattern IS NULL AND FileNamePattern IS NULL))
                  AND (Extension = @extension OR (@extension IS NULL AND Extension IS NULL))";
            checkCmd.Parameters.AddWithValue("@pathPattern", pathPattern ?? (object)DBNull.Value);
            checkCmd.Parameters.AddWithValue("@fileNamePattern", fileNamePattern ?? (object)DBNull.Value);
            checkCmd.Parameters.AddWithValue("@extension", extension ?? (object)DBNull.Value);
            exists = Convert.ToInt32(await checkCmd.ExecuteScalarAsync()) > 0;
        }

        if (exists)
        {
            // 更新现有规则
            using var updateCmd = connection.CreateCommand();
            updateCmd.CommandText = @"
                UPDATE FileIdentificationRules SET
                    RuleName = @ruleName,
                    RuleType = @ruleType,
                    Category = @category,
                    DisplayName = @displayName,
                    Description = @description,
                    RiskLevel = @riskLevel,
                    Priority = @priority,
                    UpdatedAt = @updatedAt
                WHERE (PathPattern = @pathPattern OR (@pathPattern IS NULL AND PathPattern IS NULL))
                  AND (FileNamePattern = @fileNamePattern OR (@fileNamePattern IS NULL AND FileNamePattern IS NULL))
                  AND (Extension = @extension OR (@extension IS NULL AND Extension IS NULL))";
            updateCmd.Parameters.AddWithValue("@pathPattern", pathPattern ?? (object)DBNull.Value);
            updateCmd.Parameters.AddWithValue("@fileNamePattern", fileNamePattern ?? (object)DBNull.Value);
            updateCmd.Parameters.AddWithValue("@extension", extension ?? (object)DBNull.Value);
            updateCmd.Parameters.AddWithValue("@ruleName", ruleName);
            updateCmd.Parameters.AddWithValue("@ruleType", result.RuleType);
            updateCmd.Parameters.AddWithValue("@category", result.Category);
            updateCmd.Parameters.AddWithValue("@displayName", result.DisplayName);
            updateCmd.Parameters.AddWithValue("@description", result.Description ?? (object)DBNull.Value);
            updateCmd.Parameters.AddWithValue("@riskLevel", result.RiskLevel);
            updateCmd.Parameters.AddWithValue("@priority", result.DeletionPriority);
            updateCmd.Parameters.AddWithValue("@updatedAt", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            await updateCmd.ExecuteNonQueryAsync();
            _logger.LogInformation("更新文件识别规则成功: {RuleName}", ruleName);
        }
        else
        {
            // 插入新规则
            using var insertCmd = connection.CreateCommand();
            insertCmd.CommandText = @"
                INSERT INTO FileIdentificationRules (
                    RuleName, RuleType, PathPattern, FileNamePattern, Extension,
                    Category, DisplayName, Description, RiskLevel,
                    Priority, IsEnabled, IsCaseSensitive, Source,
                    CreatedAt, UpdatedAt
                ) VALUES (
                    @ruleName, @ruleType, @pathPattern, @fileNamePattern, @extension,
                    @category, @displayName, @description, @riskLevel,
                    @priority, 1, 0, 'user',
                    @createdAt, @updatedAt
                )";
            insertCmd.Parameters.AddWithValue("@ruleName", ruleName);
            insertCmd.Parameters.AddWithValue("@ruleType", result.RuleType);
            insertCmd.Parameters.AddWithValue("@pathPattern", pathPattern ?? (object)DBNull.Value);
            insertCmd.Parameters.AddWithValue("@fileNamePattern", fileNamePattern ?? (object)DBNull.Value);
            insertCmd.Parameters.AddWithValue("@extension", extension ?? (object)DBNull.Value);
            insertCmd.Parameters.AddWithValue("@category", result.Category);
            insertCmd.Parameters.AddWithValue("@displayName", result.DisplayName);
            insertCmd.Parameters.AddWithValue("@description", result.Description ?? (object)DBNull.Value);
            insertCmd.Parameters.AddWithValue("@riskLevel", result.RiskLevel);
            insertCmd.Parameters.AddWithValue("@priority", result.DeletionPriority);
            insertCmd.Parameters.AddWithValue("@createdAt", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            insertCmd.Parameters.AddWithValue("@updatedAt", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            await insertCmd.ExecuteNonQueryAsync();
            _logger.LogInformation("插入文件识别规则成功: {RuleName}, 类型: {RuleType}", ruleName, result.RuleType);
        }
    }

    /// <summary>
    /// 添加到白名单
    /// </summary>
    [RelayCommand]
    private async Task AddToWhitelist(CleanItemViewModel? item)
    {
        if (item == null) return;

        try
        {
            // 确认对话框
            var confirmed = await _dialogService.ShowConfirmAsync(
                "添加到白名单",
                $"确定要将以下文件添加到白名单吗？\n\n" +
                $"文件: {item.Name}\n" +
                $"路径: {item.Path}\n\n" +
                "添加后，此文件将不会被扫描和清理。");

            if (!confirmed) return;

            // 创建白名单规则 - 使用原始路径，不需要转义
            var rule = new SDK.Models.WhitelistRule
            {
                RuleName = $"保护文件: {item.Name}",
                RuleType = "Path",
                RulePattern = item.Path, // 直接使用原始路径
                Category = "用户添加",
                Priority = 50,
                IsEnabled = true,
                Description = $"用户手动添加的白名单保护",
                Reason = "用户手动添加",
                IsCaseSensitive = false,
                MatchSubdirectories = true, // 保护子目录
                CreatedAt = DateTime.Now,
                UpdatedAt = DateTime.Now,
                CreatedBy = "User",
                Source = "user"
            };

            await _whitelistService.AddRuleAsync(rule);

            // 从当前列表中移除该项
            foreach (var group in CleanResultGroups)
            {
                var itemToRemove = group.Items.FirstOrDefault(i => i.Path == item.Path);
                if (itemToRemove != null)
                {
                    group.Items.Remove(itemToRemove);
                    group.RefreshStatistics();
                    break;
                }
            }

            UpdateStatistics();

            await _dialogService.ShowSuccessAsync("添加成功", 
                $"文件已添加到白名单。\n\n" +
                $"文件: {item.Name}\n\n" +
                "此文件将不会在后续扫描中出现。");

            _logger.LogInformation("添加文件到白名单: {Path}", item.Path);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "添加到白名单失败: {Path}", item.Path);
            await _dialogService.ShowErrorAsync("添加失败", $"无法添加到白名单: {ex.Message}");
        }
    }

    /// <summary>
    /// 添加扩展名到白名单
    /// </summary>
    [RelayCommand]
    private async Task AddExtensionToWhitelist(CleanItemViewModel? item)
    {
        if (item == null) return;

        var extension = Path.GetExtension(item.Path);
        if (string.IsNullOrEmpty(extension))
        {
            await _dialogService.ShowWarningAsync("无法添加", "该文件没有扩展名");
            return;
        }

        try
        {
            // 确认对话框
            var confirmed = await _dialogService.ShowConfirmAsync(
                "添加扩展名到白名单",
                $"确定要将扩展名 {extension} 添加到白名单吗？\n\n" +
                $"添加后，所有 {extension} 文件将不会被扫描和清理。");

            if (!confirmed) return;

            // 创建白名单规则
            var rule = new SDK.Models.WhitelistRule
            {
                RuleName = $"保护扩展名: {extension}",
                RuleType = "Extension",
                RulePattern = $"*{extension}",
                Category = "用户添加",
                Priority = 60,
                IsEnabled = true,
                Description = $"保护所有 {extension} 文件",
                Reason = "用户手动添加",
                IsCaseSensitive = false,
                MatchSubdirectories = true,
                CreatedAt = DateTime.Now,
                UpdatedAt = DateTime.Now,
                CreatedBy = "User",
                Source = "user"
            };

            await _whitelistService.AddRuleAsync(rule);

            // 从当前列表中移除所有该扩展名的文件
            var removedCount = 0;
            foreach (var group in CleanResultGroups)
            {
                var itemsToRemove = group.Items
                    .Where(i => Path.GetExtension(i.Path).Equals(extension, StringComparison.OrdinalIgnoreCase))
                    .ToList();
                
                foreach (var itemToRemove in itemsToRemove)
                {
                    group.Items.Remove(itemToRemove);
                    removedCount++;
                }
                group.RefreshStatistics();
            }

            UpdateStatistics();

            await _dialogService.ShowSuccessAsync("添加成功", 
                $"扩展名 {extension} 已添加到白名单。\n\n" +
                $"已从当前列表移除 {removedCount} 个文件。\n\n" +
                "这些文件将不会在后续扫描中出现。");

            _logger.LogInformation("添加扩展名到白名单: {Extension}, 移除 {Count} 个文件", extension, removedCount);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "添加扩展名到白名单失败: {Extension}", extension);
            await _dialogService.ShowErrorAsync("添加失败", $"无法添加到白名单: {ex.Message}");
        }
    }

    #endregion
}
