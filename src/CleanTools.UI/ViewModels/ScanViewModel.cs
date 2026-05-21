using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CleanTools.Core.Services.Config;
using CleanTools.Core.Services.Everything;
using CleanTools.Core.Services.History;
using CleanTools.SDK.Abstractions;
using CleanTools.SDK.Enums;
using CleanTools.SDK.Models;
using CleanTools.UI.Models;
using CleanTools.UI.Services;
using CleanTools.UI.Views.Windows;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Windows.Threading;

namespace CleanTools.UI.ViewModels;

/// <summary>
/// 扫描页面 ViewModel
/// </summary>
public partial class ScanViewModel : ObservableObject, IDisposable
{
    private bool _disposed;
    private readonly CleanTools.PluginHost.PluginManager _pluginManager;
    private readonly IDialogService _dialogService;
    private readonly INavigationService _navigationService;
    private readonly ILogger<ScanViewModel> _logger;
    private readonly IEverythingService _everythingService;
    private readonly EverythingGuideService _everythingGuideService;
    private readonly IDatabaseService _databaseService;
    private readonly IWindowService _windowService;
    private readonly IHistoryService? _historyService;
    private readonly IPluginConfigService _pluginConfigService;
    private readonly ISettingsService? _settingsService;
    private int _maxParallelTasks = 4;
    private CancellationTokenSource? _cancellationTokenSource;
    private readonly DispatcherTimer _statusTimer;
    private Stopwatch? _scanStopwatch;

    [ObservableProperty]
    private bool _isScanning;

    [ObservableProperty]
    private int _progress;

    [ObservableProperty]
    private string _statusText = "准备扫描...";

    [ObservableProperty]
    private string _currentPath = string.Empty;

    [ObservableProperty]
    private int _foundItemsCount;

    [ObservableProperty]
    private long _totalSize;

    [ObservableProperty]
    private ScanMode _selectedScanMode = ScanMode.Deep;

    // Everything 状态
    [ObservableProperty]
    private bool _isEverythingReady;

    [ObservableProperty]
    private string _everythingStatusText = "检查中...";

    // 数据库状态
    [ObservableProperty]
    private bool _isDatabaseReady;

    [ObservableProperty]
    private string _databaseStatusText = "检查中...";

    [ObservableProperty]
    private bool _isDatabaseUpdating;

    // 根据 ADR-001: 插件完全自治，UI层不管理插件特定的开关
    // 已删除 IncludeTempFiles, IncludeBrowserCache 等属性
    // 通过 ModuleCategories 中的插件选择来控制哪些插件参与扫描

    // 新增：清理器分类列表（用于新UI）
    [ObservableProperty]
    private ObservableCollection<CleanerCategoryViewModel> _cleanerCategories = new();

    // 新增：可用的清理模块列表（按分类分组）
    [ObservableProperty]
    private ObservableCollection<ModuleCategoryGroup> _moduleCategories = new();

    public ObservableCollection<ScanResultGroupViewModel> ScanResultGroups { get; } = new();
    
    public ObservableCollection<string> ScanLogs { get; } = new();

    public ScanViewModel(
        CleanTools.PluginHost.PluginManager pluginManager,
        IDialogService dialogService,
        INavigationService navigationService,
        ILogger<ScanViewModel> logger,
        IEverythingService everythingService,
        EverythingGuideService everythingGuideService,
        IDatabaseService databaseService,
        IWindowService windowService,
        IPluginConfigService pluginConfigService,
        IHistoryService? historyService = null,
        ISettingsService? settingsService = null)
    {
        _pluginManager = pluginManager ?? throw new ArgumentNullException(nameof(pluginManager));
        _dialogService = dialogService;
        _navigationService = navigationService;
        _logger = logger;
        _everythingService = everythingService;
        _everythingGuideService = everythingGuideService;
        _databaseService = databaseService;
        _windowService = windowService;
        _pluginConfigService = pluginConfigService;
        _historyService = historyService;
        _settingsService = settingsService;

        // 初始化清理器列表（异步执行，不阻塞构造）
        _ = InitializeCleanersAsync();
        _ = LoadSettingsAsync();
        
        // 初始化状态定时器
        _statusTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(5)
        };
        _statusTimer.Tick += async (s, e) => await UpdateStatusIndicatorsAsync();
        _statusTimer.Start();

        // 立即更新一次状态
        _ = UpdateStatusIndicatorsAsync();
    }

    /// <summary>
    /// 更新状态指示器
    /// </summary>
    private async Task UpdateStatusIndicatorsAsync()
    {
        // 更新 Everything 状态
        var (needsAction, message, action) = _everythingGuideService.CheckAndGuide();
        if (!needsAction)
        {
            IsEverythingReady = true;
            EverythingStatusText = "初始化成功";
        }
        else
        {
            IsEverythingReady = false;
            EverythingStatusText = action switch
            {
                EverythingGuideAction.Install => "未安装",
                EverythingGuideAction.Start => "未运行",
                EverythingGuideAction.Wait => "加载中...",
                _ => "异常"
            };
        }

        // 更新 Database 状态
        try
        {
            var isReady = await _databaseService.IsReadyAsync();
            IsDatabaseReady = isReady;
            DatabaseStatusText = isReady ? "初始化成功" : "未连接";
        }
        catch
        {
            IsDatabaseReady = false;
            DatabaseStatusText = "检查失败";
        }
    }

    /// <summary>
    /// Everything 状态点击命令
    /// </summary>
    [RelayCommand]
    private async Task EverythingStatusClickAsync()
    {
        if (!IsEverythingReady)
        {
            var (needsAction, message, action) = _everythingGuideService.CheckAndGuide();
            if (needsAction)
            {
                await _dialogService.ShowMessageAsync("Everything 状态", message);
            }
        }
    }

    /// <summary>
    /// 数据库状态点击命令 - 触发更新
    /// </summary>
    [RelayCommand]
    private async Task DatabaseStatusClickAsync()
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

    private async Task LoadSettingsAsync()
    {
        if (_settingsService == null) return;
        try
        {
            _maxParallelTasks = await _settingsService.GetAsync("clean.maxParallelTasks", 4);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "加载扫描设置失败");
        }
    }

    /// <summary>
    /// 初始化清理器列表
    /// </summary>
    private async Task InitializeCleanersAsync()
    {
        try
        {
            _logger.LogInformation("========== 开始初始化清理器列表 ==========");
            
            // 获取所有插件
            var pluginInfos = _pluginManager.GetAllPluginInfos().ToList();
            _logger.LogInformation("✓ 获取到 {Count} 个插件", pluginInfos.Count);
            
            if (pluginInfos.Count == 0)
            {
                _logger.LogWarning("❌ 没有找到任何插件");
                ModuleCategories = new ObservableCollection<ModuleCategoryGroup>();
                CleanerCategories = new ObservableCollection<CleanerCategoryViewModel>();
                return;
            }
            
            // 从数据库读取每个插件的启用状态
            foreach (var pluginInfo in pluginInfos)
            {
                try
                {
                    var isEnabled = await _pluginConfigService.GetPluginEnabledAsync(pluginInfo.Id);
                    pluginInfo.IsEnabled = isEnabled;
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "读取插件 {Name} 启用状态失败", pluginInfo.Name);
                }
            }
            
            // 只显示已启用的插件
            var enabledPlugins = pluginInfos.Where(p => p.IsEnabled).ToList();
            _logger.LogInformation("共 {Total} 个插件，其中 {Enabled} 个已启用（从数据库读取）", pluginInfos.Count, enabledPlugins.Count);
            
            if (!enabledPlugins.Any())
            {
                _logger.LogWarning("没有已启用的插件");
                ModuleCategories = new ObservableCollection<ModuleCategoryGroup>();
                CleanerCategories = new ObservableCollection<CleanerCategoryViewModel>();
                return;
            }
            
            // 按分类分组
            _logger.LogInformation("开始按分类分组...");
            var categories = enabledPlugins
                .GroupBy(p => p.Category)
                .OrderBy(g => g.Key)
                .Select(g => 
                {
                    _logger.LogInformation("分类: {Category}, 插件数: {Count}", g.Key, g.Count());
                    var modules = g.Select(p => 
                    {
                        // 深度扫描类别默认不勾选，其他类别默认勾选
                        var isSelected = g.Key != "深度扫描";
                        _logger.LogInformation("  - 插件: {Name} (ID: {Id}), 选中: {Selected}", p.Name, p.Id, isSelected);
                        return new CleanerModuleViewModel(p, isSelected);
                    }).ToList();
                    
                    return new ModuleCategoryGroup
                    {
                        CategoryName = g.Key,
                        Icon = GetCategoryIcon(g.Key),
                        Modules = new ObservableCollection<CleanerModuleViewModel>(modules),
                        IsExpanded = true
                    };
                }).ToList();

            _logger.LogInformation("✓ 创建了 {Count} 个分类组", categories.Count);
            ModuleCategories = new ObservableCollection<ModuleCategoryGroup>(categories);
            _logger.LogInformation("✓ ModuleCategories 已设置，包含 {Count} 个分类", ModuleCategories.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ 初始化清理器列表失败");
            _logger.LogError("异常类型: {Type}", ex.GetType().FullName);
            _logger.LogError("异常消息: {Message}", ex.Message);
            _logger.LogError("堆栈跟踪: {StackTrace}", ex.StackTrace);
            
            if (ex.InnerException != null)
            {
                _logger.LogError("内部异常: {InnerMessage}", ex.InnerException.Message);
            }
            
            // 初始化为空集合，避免 UI 崩溃
            ModuleCategories = new ObservableCollection<ModuleCategoryGroup>();
            CleanerCategories = new ObservableCollection<CleanerCategoryViewModel>();
        }
    }

    /// <summary>
    /// 获取分类图标（使用 Emoji）
    /// </summary>
    private static string GetCategoryIcon(string category)
    {
        return category switch
        {
            "系统清理" => "🗑️",         // 垃圾桶
            "浏览器清理" => "🌐",       // 地球
            "深度扫描" => "🔍",         // 放大镜
            "软件清理" => "📦",         // 包裹
            "自定义清理" => "📁",       // 文件夹
            _ => "📋"                   // 剪贴板
        };
    }

    /// <summary>
    /// 开始扫描
    /// </summary>
    [RelayCommand(CanExecute = nameof(CanStartScan))]
    private async Task StartScanAsync()
    {
        // 检查 Everything 是否运行，如果未运行则显示加载窗口
        if (!_everythingService.IsRunning())
        {
            _logger.LogInformation("Everything 未运行，显示加载窗口...");

            // 显示模态加载窗口
            var loadingDialog = new EverythingLoadingDialog(_everythingGuideService);
            var result = loadingDialog.ShowDialog();

            if (result != true)
            {
                _logger.LogWarning("扫描被阻止: Everything 启动失败或超时");
                await UpdateStatusIndicatorsAsync();
                return;
            }

            // 更新状态
            IsEverythingReady = true;
            EverythingStatusText = "初始化成功";
            _logger.LogInformation("Everything 已就绪");
        }

        _logger.LogInformation("=== ScanViewModel: 开始扫描流程");
        
        // 扫描前重新加载数据库配置，确保使用最新的配置
        try
        {
            _logger.LogInformation("扫描前刷新数据库配置...");
            await _databaseService.InitializeAsync();
            _logger.LogInformation("数据库配置已刷新");
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "刷新数据库配置失败，将使用缓存配置继续扫描");
        }
        
        IsScanning = true;
        ScanResultGroups.Clear();
        ScanLogs.Clear();
        FoundItemsCount = 0;
        TotalSize = 0;
        Progress = 0;
        
        // 开始计时
        _scanStopwatch = Stopwatch.StartNew();
        var scanId = Guid.NewGuid().ToString("N")[..8];

        _logger.LogInformation("=== ScanViewModel: UI 状态已重置");

        // 创建取消令牌
        _cancellationTokenSource = new CancellationTokenSource();

        try
        {
            _logger.LogInformation("=== ScanViewModel: 开始扫描，模式: {Mode}", SelectedScanMode);
            AddScanLog("开始扫描系统垃圾文件...");

            // 创建扫描选项（新方式：模块驱动）
            var selectedModuleIds = ModuleCategories
                .SelectMany(g => g.Modules)
                .Where(m => m.IsSelected)
                .Select(m => m.ModuleId)
                .ToList();
                
            // 确保包含所有模块，特别是深度扫描模块，以保证分组可见性
            var allModuleIds = ModuleCategories
                .SelectMany(g => g.Modules)
                .Select(m => m.ModuleId)
                .ToList();

            // 根据 ADR-001: 只包含通用参数
            var options = new ScanOptions
            {
                ScanMode = SelectedScanMode,
                SelectedModuleIds = selectedModuleIds
                // MinFileSize, MaxFileSize 等通用过滤参数可以在这里添加
            };

            _logger.LogInformation("选中的模块: {Modules}", string.Join(", ", selectedModuleIds));

            // 创建进度报告
            var progress = new Progress<ScanProgress>(p =>
            {
                Progress = p.Percentage;
                StatusText = p.Status;
                
                // 添加到日志
                if (!string.IsNullOrEmpty(p.CurrentPath))
                {
                    CurrentPath = p.CurrentPath;
                    AddScanLog($"正在扫描: {p.CurrentPath}");
                }
            });

            // 执行扫描 - 插件系统
            var results = new Dictionary<string, PluginScanResult>();
            
            {
                _logger.LogInformation("=== ScanViewModel: 开始扫描插件");
                
                // 从数据库读取最新的插件启用状态
                var allPlugins = _pluginManager.GetAllPluginInfos().ToList();
                var enabledPlugins = new List<PluginInfo>();
                
                foreach (var pluginInfo in allPlugins)
                {
                    try
                    {
                        var isEnabled = await _pluginConfigService.GetPluginEnabledAsync(pluginInfo.Id);
                        pluginInfo.IsEnabled = isEnabled; // 同步更新内存中的状态
                        if (isEnabled)
                        {
                            enabledPlugins.Add(pluginInfo);
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "读取插件 {Name} 启用状态失败，使用默认值", pluginInfo.Name);
                        if (pluginInfo.IsEnabled)
                        {
                            enabledPlugins.Add(pluginInfo);
                        }
                    }
                }
                
                _logger.LogInformation("=== ScanViewModel: 找到 {Count} 个已启用的插件（从数据库读取）", enabledPlugins.Count);
                
                foreach (var pluginInfo in enabledPlugins)
                {
                    try
                    {
                        _logger.LogInformation("扫描插件: {Name} (ID: {Id})", pluginInfo.Name, pluginInfo.Id);
                        AddScanLog($"扫描插件: {pluginInfo.Name}");
                        
                        var plugin = _pluginManager.GetPlugin(pluginInfo.Id);
                        if (plugin != null)
                        {
                            var pluginResult = await plugin.ScanAsync(options, progress, _cancellationTokenSource.Token);
                            _logger.LogInformation("插件 {Name} 扫描完成: Success={Success}, GroupCount={GroupCount}, ItemCount={ItemCount}",
                                pluginInfo.Name, pluginResult.Success, pluginResult.Groups.Count, pluginResult.TotalItems);
                            
                            // 将插件结果添加到结果字典中
                            if (pluginResult.Success && pluginResult.Groups.Any())
                            {
                                results[pluginInfo.Id] = pluginResult;
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "扫描插件失败: {Name}", pluginInfo.Name);
                        AddScanLog($"插件 [{pluginInfo.Name}] 扫描失败: {ex.Message}");
                    }
                }
            }

            // 处理结果 - 按模块分类分组
            AddScanLog("正在处理扫描结果...");
            
            foreach (var (pluginId, pluginResult) in results.ToList())
            {
                _logger.LogInformation("插件 {PluginId}: Success={Success}, GroupCount={GroupCount}, TotalItems={TotalItems}", 
                    pluginId, pluginResult.Success, pluginResult.Groups.Count, pluginResult.TotalItems);
                
                if (pluginResult.Groups.Any())
                {
                    AddScanLog($"插件 [{pluginResult.DisplayName}] 找到 {pluginResult.TotalItems} 项");
                    
                    // 找到该插件所属的分类
                    var categoryName = GetCategoryNameForModule(pluginId) ?? "其他";

                    // 为每个插件的分组创建ViewModel，传递插件图标
                    foreach (var group in pluginResult.Groups)
                    {
                        var groupViewModel = new ScanResultGroupViewModel(group, categoryName, pluginResult.Icon);
                        ScanResultGroups.Add(groupViewModel);
                        
                        FoundItemsCount += group.Items.Count;
                        TotalSize += group.Size;
                        
                        _logger.LogInformation("添加分组: {GroupName}, Items={ItemCount}, Size={Size}", 
                            group.Name, group.Items.Count, group.Size);
                    }
                }
                else if (!pluginResult.Success)
                {
                    AddScanLog($"插件 [{pluginResult.DisplayName}] 扫描失败: {pluginResult.ErrorMessage}");
                    _logger.LogWarning("插件 {PluginId} 扫描失败: {Error}", pluginId, pluginResult.ErrorMessage);
                }
                else
                {
                    AddScanLog($"插件 [{pluginResult.DisplayName}] 未找到任何项目");
                }
            }
            
            // 不需要移除空分组，因为我们希望展示所有配置的分类，保持与扫描选项一致的层级结构
            // 扫描完成后自动跳转到清理页面
            
            _scanStopwatch?.Stop();
            StatusText = $"扫描完成！找到 {FoundItemsCount} 项，共 {FormatSize(TotalSize)}";
            AddScanLog($"✅ 扫描完成！找到 {FoundItemsCount} 项，共 {TotalSize} 字节");
            _logger.LogInformation("扫描完成，找到 {Count} 项", FoundItemsCount);

            // 生成插件摘要
            var pluginSummary = GeneratePluginSummary(results);
            
            // 保存扫描历史
            await SaveScanHistoryAsync(scanId, "Completed", null, results.Count, pluginSummary);

            // 扫描完成后自动跳转到清理页面
            if (FoundItemsCount > 0)
            {
                AddScanLog("正在跳转到清理页面...");
                await Task.Delay(800); // 短暂延迟，让用户看到完成消息
                GoToClean();
            }
            else
            {
                await _dialogService.ShowMessageAsync("扫描完成", "未找到可清理的项目");
            }
        }
        catch (OperationCanceledException)
        {
            _scanStopwatch?.Stop();
            _logger.LogInformation("扫描被用户取消");
            StatusText = "扫描已取消";
            AddScanLog("扫描已取消");
            
            // 保存取消的扫描历史
            await SaveScanHistoryAsync(scanId, "Cancelled", null, 0, null);
        }
        catch (IOException ex)
        {
            _logger.LogError(ex, "扫描失败: IO错误");
            StatusText = "扫描失败: IO错误";
            AddScanLog($"扫描失败: {ex.Message}");
            await _dialogService.ShowErrorAsync("扫描失败", ex.Message);
        }
        catch (UnauthorizedAccessException ex)
        {
            _logger.LogError(ex, "扫描失败: 权限错误");
            StatusText = "扫描失败: 权限错误";
            AddScanLog($"扫描失败: {ex.Message}");
            await _dialogService.ShowErrorAsync("扫描失败", ex.Message);
        }
        catch (Exception ex)
        {
            _scanStopwatch?.Stop();
            // 作为最后手段，捕获其他未预期的异常
            _logger.LogError(ex, "扫描失败: 未预期的错误");
            StatusText = "扫描失败: 未预期的错误";
            AddScanLog($"扫描失败: {ex.Message}");
            await _dialogService.ShowErrorAsync("扫描失败", ex.Message);
            
            // 保存失败的扫描历史
            await SaveScanHistoryAsync(scanId, "Failed", ex.Message, 0, null);
        }
        finally
        {
            IsScanning = false;
            _cancellationTokenSource?.Dispose();
            _cancellationTokenSource = null;
        }
    }

    /// <summary>
    /// 保存扫描历史记录
    /// </summary>
    private async Task SaveScanHistoryAsync(string scanId, string status, string? errorMessage, int pluginCount, string? pluginSummary)
    {
        if (_historyService == null) return;
        
        try
        {
            var record = new ScanHistoryRecord
            {
                ScanId = scanId,
                ScanDate = DateTime.Now,
                DurationMs = (int)(_scanStopwatch?.ElapsedMilliseconds ?? 0),
                TotalItemsFound = FoundItemsCount,
                TotalSizeFound = TotalSize,
                PluginCount = pluginCount,
                ScanType = "Normal", // 统一扫描类型，自定义扫描会单独标记
                Status = status,
                ErrorMessage = errorMessage,
                PluginSummary = pluginSummary
            };
            
            await _historyService.SaveScanHistoryAsync(record);
            _logger.LogInformation("扫描历史已保存: {ScanId}", scanId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "保存扫描历史失败");
        }
    }

    /// <summary>
    /// 生成插件扫描摘要
    /// </summary>
    private string GeneratePluginSummary(Dictionary<string, PluginScanResult> results)
    {
        var summaries = new List<string>();
        
        foreach (var (pluginId, result) in results)
        {
            if (result.Success && result.TotalItems > 0)
            {
                var name = result.DisplayName ?? pluginId;
                var size = FormatSize(result.TotalSize);
                summaries.Add($"{name}({result.TotalItems}项,{size})");
            }
        }
        
        return summaries.Any() ? string.Join(", ", summaries) : "无";
    }

    private bool CanStartScan() => !IsScanning;

    /// <summary>
    /// 停止扫描
    /// </summary>
    [RelayCommand(CanExecute = nameof(CanStopScan))]
    private void StopScan()
    {
        _logger.LogInformation("用户请求停止扫描");
        _cancellationTokenSource?.Cancel();
    }

    private bool CanStopScan() => IsScanning;

    /// <summary>
    /// 全选/取消全选（旧UI用）
    /// </summary>
    [RelayCommand]
    private void ToggleSelectAll()
    {
        var allSelected = ScanResultGroups.All(g => g.IsSelected == true);
        foreach (var group in ScanResultGroups)
        {
            group.IsSelected = !allSelected;
        }
    }

    /// <summary>
    /// 切换全选模块（智能切换）
    /// </summary>
    [RelayCommand]
    private void ToggleSelectAllModules()
    {
        var allSelected = ModuleCategories
            .SelectMany(c => c.Modules)
            .All(m => m.IsSelected);

        foreach (var category in ModuleCategories)
        {
            foreach (var module in category.Modules)
            {
                module.IsSelected = !allSelected;
            }
        }
    }

    /// <summary>
    /// 切换分类展开/折叠
    /// </summary>
    [RelayCommand]
    private void ToggleExpand(ModuleCategoryGroup category)
    {
        if (category != null)
        {
            category.IsExpanded = !category.IsExpanded;
        }
    }

    /// <summary>
    /// 全选清理器（新UI用）
    /// </summary>
    [RelayCommand]
    private void SelectAllCleaners()
    {
        foreach (var category in CleanerCategories)
        {
            foreach (var cleaner in category.Cleaners)
            {
                cleaner.IsEnabled = true;
            }
            category.UpdateStatistics();
        }
    }

    /// <summary>
    /// 全不选清理器（新UI用）
    /// </summary>
    [RelayCommand]
    private void DeselectAllCleaners()
    {
        foreach (var category in CleanerCategories)
        {
            foreach (var cleaner in category.Cleaners)
            {
                cleaner.IsEnabled = false;
            }
            category.UpdateStatistics();
        }
    }

    /// <summary>
    /// 前往清理页面
    /// </summary>
    [RelayCommand(CanExecute = nameof(CanGoToClean))]
    private void GoToClean()
    {
        // 导航到清理页面，并传递扫描结果
        _navigationService.NavigateTo(typeof(Views.Pages.CleanPage), ScanResultGroups);
    }

    private bool CanGoToClean() => ScanResultGroups.Any(g => g.Items.Any());

    /// <summary>
    /// 添加扫描日志
    /// </summary>
    private void AddScanLog(string message)
    {
        var timestamp = DateTime.Now.ToString("HH:mm:ss");
        var logMessage = $"[{timestamp}] {message}";
        
        // 在 UI 线程上添加
        System.Windows.Application.Current.Dispatcher.Invoke(() =>
        {
            ScanLogs.Add(logMessage);
            
            // 限制日志数量，保留最新的 100 条
            while (ScanLogs.Count > 100)
            {
                ScanLogs.RemoveAt(0);
            }
        });
    }

    /// <summary>
    /// 根据模块 ID 获取其所属的分类名称
    /// </summary>
    private string? GetCategoryNameForModule(string moduleId)
    {
        // 遍历所有分类，找到包含该模块的分类
        foreach (var category in ModuleCategories)
        {
            if (category.Modules.Any(m => m.ModuleId == moduleId))
            {
                return category.CategoryName;
            }
        }
        
        // 如果在旧模块中没找到，尝试从插件系统获取
        if (_pluginManager != null)
        {
            var pluginInfo = _pluginManager.GetAllPluginInfos().FirstOrDefault(p => p.Id == moduleId);
            if (pluginInfo != null)
            {
                return pluginInfo.Category;
            }
        }
        
        return null;
    }

    /// <summary>
    /// 根据模块 ID 获取模块名称
    /// </summary>
    private string? GetModuleNameById(string moduleId)
    {
        // 遍历所有分类，找到该模块
        foreach (var category in ModuleCategories)
        {
            var module = category.Modules.FirstOrDefault(m => m.ModuleId == moduleId);
            if (module != null)
            {
                return module.Name;
            }
        }
        
        // 如果在旧模块中没找到，尝试从插件系统获取
        if (_pluginManager != null)
        {
            var pluginInfo = _pluginManager.GetAllPluginInfos().FirstOrDefault(p => p.Id == moduleId);
            if (pluginInfo != null)
            {
                return pluginInfo.Name;
            }
        }
        
        return null;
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
    /// 释放资源
    /// </summary>
    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    /// <summary>
    /// 释放资源
    /// </summary>
    protected virtual void Dispose(bool disposing)
    {
        if (_disposed) return;

        if (disposing)
        {
            // 停止并释放计时器
            _statusTimer?.Stop();

            // 取消正在进行的操作
            _cancellationTokenSource?.Cancel();
            _cancellationTokenSource?.Dispose();
            _cancellationTokenSource = null;
        }

        _disposed = true;
    }

    /// <summary>
    /// 打开自定义扫描配置对话框
    /// </summary>
    [RelayCommand]
    private async Task ConfigureCustomScanAsync()
    {
        _logger.LogInformation("打开自定义扫描配置对话框");

        try
        {
            var result = await _windowService.ShowDialogAsync<CustomScanConfigDialog, CustomScanConfigViewModel>();

            if (result == true)
            {
                _logger.LogInformation("自定义扫描配置已更新，重新初始化清理器列表");
                
                // 重新初始化清理器列表以包含自定义扫描
                _ = InitializeCleanersAsync();
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "打开自定义扫描配置失败");
            await _dialogService.ShowMessageAsync("错误", $"打开配置失败: {ex.Message}");
        }
    }

}