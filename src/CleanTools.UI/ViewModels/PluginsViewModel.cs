using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CleanTools.UI.Models;
using CleanTools.UI.Services;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.DependencyInjection;
using System.Collections.ObjectModel;
using CleanTools.SDK.Models;

namespace CleanTools.UI.ViewModels;

/// <summary>
/// 插件管理页面 ViewModel
/// </summary>
public partial class PluginsViewModel : ObservableObject
{
    private readonly CleanTools.PluginHost.PluginManager _pluginManager;
    private readonly IDialogService _dialogService;
    private readonly ILogger<PluginsViewModel> _logger;
    private readonly CleanTools.Core.Services.Config.IPluginConfigService _configService;
    private readonly IServiceProvider _serviceProvider;

    [ObservableProperty]
    private bool _isLoading;

    [ObservableProperty]
    private string _searchText = string.Empty;

    [ObservableProperty]
    private string _selectedCategory = "全部";

    [ObservableProperty]
    private string _selectedSource = "内置插件";

    [ObservableProperty]
    private string _selectedFilter = "全部"; // 全部/已启用/已禁用

    [ObservableProperty]
    private int _enabledCount;

    [ObservableProperty]
    private int _totalConfigCount;

    /// <summary>
    /// 是否可以启用全部（存在未启用的插件）
    /// </summary>
    public bool CanEnableAll => _allPlugins.Any(p => !p.IsEnabled);
    
    /// <summary>
    /// 是否可以禁用全部（存在已启用的插件）
    /// </summary>
    public bool CanDisableAll => _allPlugins.Any(p => p.IsEnabled);

    // 所有插件（未筛选）
    private List<PluginCardViewModel> _allPlugins = new();
    
    public ObservableCollection<PluginCardViewModel> Plugins { get; } = new();
    public ObservableCollection<string> Categories { get; } = new();
    public ObservableCollection<string> SourceTypes { get; } = new() { "内置插件", "三方插件" };

    public PluginsViewModel(
        CleanTools.PluginHost.PluginManager pluginManager,
        IDialogService dialogService,
        ILogger<PluginsViewModel> logger,
        CleanTools.Core.Services.Config.IPluginConfigService configService,
        IServiceProvider serviceProvider)
    {
        _pluginManager = pluginManager ?? throw new ArgumentNullException(nameof(pluginManager));
        _dialogService = dialogService;
        _logger = logger;
        _configService = configService;
        _serviceProvider = serviceProvider;

        // 默认加载内置插件
        LoadPlugins("BuiltIn");
    }
    
    /// <summary>
    /// 搜索文本变化时触发筛选
    /// </summary>
    partial void OnSearchTextChanged(string value)
    {
        ApplyFilters();
    }
    
    /// <summary>
    /// 筛选条件变化时触发筛选
    /// </summary>
    partial void OnSelectedFilterChanged(string value)
    {
        ApplyFilters();
    }
    
    /// <summary>
    /// 应用搜索和筛选
    /// </summary>
    private void ApplyFilters()
    {
        var filtered = _allPlugins.AsEnumerable();
        
        // 搜索筛选
        if (!string.IsNullOrWhiteSpace(SearchText))
        {
            var searchLower = SearchText.ToLower();
            filtered = filtered.Where(p => 
                p.Name.ToLower().Contains(searchLower) || 
                p.Description.ToLower().Contains(searchLower));
        }
        
        // 状态筛选
        filtered = SelectedFilter switch
        {
            "已启用" => filtered.Where(p => p.IsEnabled),
            "已禁用" => filtered.Where(p => !p.IsEnabled),
            _ => filtered // 全部
        };
        
        // 更新显示列表
        Plugins.Clear();
        foreach (var plugin in filtered)
        {
            Plugins.Add(plugin);
        }
    }
    
    /// <summary>
    /// 设置筛选条件
    /// </summary>
    [RelayCommand]
    private void SetFilter(string filter)
    {
        SelectedFilter = filter;
    }
    
    /// <summary>
    /// 设置插件来源筛选
    /// </summary>
    public void SetSourceFilter(string? source)
    {
        LoadPlugins(source);
    }

    /// <summary>
    /// 加载插件
    /// </summary>
    /// <param name="sourceFilter">插件来源筛选（BuiltIn/ThirdParty/null表示全部）</param>
    private async void LoadPlugins(string? sourceFilter = null)
    {
        try
        {
            Plugins.Clear();
            _allPlugins.Clear();
            Categories.Clear();

            // 加载插件信息（插件已在App启动时加载）
            var allPluginInfos = _pluginManager.GetAllPluginInfos();
            
            // 从 manifest 获取插件来源并设置到 PluginInfo
            foreach (var pluginInfo in allPluginInfos)
            {
                var manifest = _pluginManager.GetPluginManifest(pluginInfo.Id);
                if (manifest != null)
                {
                    // 从 manifest 的 ModuleSource 转换为 PluginSource
                    pluginInfo.Source = manifest.Source switch
                    {
                        SDK.Models.ModuleSource.BuiltIn => SDK.Enums.PluginSource.BuiltIn,
                        SDK.Models.ModuleSource.Official => SDK.Enums.PluginSource.Official,
                        SDK.Models.ModuleSource.Community => SDK.Enums.PluginSource.Community,
                        _ => SDK.Enums.PluginSource.Community
                    };
                }
            }

            // 根据来源筛选
            var pluginInfos = sourceFilter switch
            {
                "BuiltIn" => allPluginInfos.Where(p => p.Source == SDK.Enums.PluginSource.BuiltIn),
                "ThirdParty" => allPluginInfos.Where(p => p.Source != SDK.Enums.PluginSource.BuiltIn),
                "Official" => allPluginInfos.Where(p => p.Source == SDK.Enums.PluginSource.Official),
                "Community" => allPluginInfos.Where(p => p.Source == SDK.Enums.PluginSource.Community),
                _ => allPluginInfos
            };
            
            _logger.LogInformation("获取到 {Count} 个插件（筛选：{Filter}）", pluginInfos.Count(), sourceFilter ?? "全部");
            
            foreach (var pluginInfo in pluginInfos)
            {
                
                // 从数据库读取插件的启用状态（覆盖默认值）
                var originalEnabled = pluginInfo.IsEnabled;
                try
                {
                    var enabled = await _configService.GetPluginEnabledAsync(pluginInfo.Id);
                    pluginInfo.IsEnabled = enabled;
                    _logger.LogInformation("  [{Name}] 数据库状态: {Enabled}, 原始状态: {Original}", 
                        pluginInfo.Name, enabled, originalEnabled);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "  [{Name}] 读取数据库状态失败，使用默认值: {Default}", 
                        pluginInfo.Name, pluginInfo.IsEnabled);
                }
                
                var cardViewModel = new PluginCardViewModel(
                    pluginInfo, 
                    TogglePluginEnabled, 
                    ConfigurePlugin,
                    UninstallPlugin);
                
                // 设置颜色索引（根据插件在列表中的位置）
                cardViewModel.ColorIndex = Plugins.Count % 7;
                
                // 获取插件实例的统计信息
                var pluginInstance = _pluginManager.GetAllPlugins()
                    .FirstOrDefault(p => p.Info.Id == pluginInfo.Id);
                if (pluginInstance != null)
                {
                    var cleanItems = pluginInstance.GetCleanItems();
                    if (cleanItems != null)
                    {
                        // 从数据库加载用户保存的CleanItems配置并合并到插件实例
                        try
                        {
                            var savedConfig = await _configService.GetCleanItemsConfigAsync(pluginInfo.Id);
                            if (savedConfig != null)
                            {
                                MergeCleanItemsConfig(cleanItems, savedConfig);
                                _logger.LogInformation("  [{Name}] 已从数据库加载CleanItems配置", pluginInfo.Name);
                            }
                        }
                        catch (Exception ex)
                        {
                            _logger.LogWarning(ex, "  [{Name}] 加载CleanItems配置失败", pluginInfo.Name);
                        }
                        
                        var categoryCount = cleanItems.Count;
                        var configCount = cleanItems.Sum(c => 1 + (c.SubItems?.Count ?? 0));
                        cardViewModel.SetStats(categoryCount, configCount);
                    }
                }
                
                _allPlugins.Add(cardViewModel);
                Plugins.Add(cardViewModel);
                
                _logger.LogInformation("  [{Name}] 卡片创建完成，IsEnabled={Enabled}", 
                    pluginInfo.Name, cardViewModel.IsEnabled);
            }

            // 加载分类
            Categories.Add("全部");
            var categories = pluginInfos.Select(p => p.Category).Distinct().OrderBy(c => c);
            foreach (var category in categories)
            {
                Categories.Add(category);
            }

            // 更新统计数据和按钮状态
            TotalConfigCount = _pluginManager.GetAllPlugins()
                .Sum(p => p.GetCleanItems()?.Sum(c => 1 + (c.SubItems?.Count ?? 0)) ?? 0);
            UpdateButtonStates();

            _logger.LogInformation("加载了 {Count} 个插件", Plugins.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "加载插件失败");
        }
    }

    /// <summary>
    /// 切换插件启用/禁用状态
    /// </summary>
    private async void TogglePluginEnabled(PluginInfo plugin)
    {
        try
        {
            // 获取当前状态
            var currentEnabled = await _configService.GetPluginEnabledAsync(plugin.Id);
            var newEnabled = !currentEnabled;
            var action = newEnabled ? "启用" : "禁用";
            
            _logger.LogInformation("切换插件状态: {Name}, ID: {Id}, {OldState} -> {NewState}", 
                plugin.Name, plugin.Id, currentEnabled, newEnabled);
            
            // 保存新状态到数据库
            await _configService.SetPluginEnabledAsync(plugin.Id, newEnabled);
            
            // 更新插件Info的IsEnabled属性
            plugin.IsEnabled = newEnabled;
            
            _logger.LogInformation("✅ 插件{Action}成功: {Name}", action, plugin.Name);
            
            // 重新加载插件列表（保持当前筛选）
            LoadPlugins(SelectedSource == "内置插件" ? "BuiltIn" : SelectedSource == "三方插件" ? "ThirdParty" : null);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "切换插件状态失败: {Name}", plugin.Name);
            await _dialogService.ShowErrorAsync("错误", $"切换插件状态失败: {ex.Message}");
        }
    }

    /// <summary>
    /// 卸载插件
    /// </summary>
    private async void UninstallPlugin(PluginInfo plugin)
    {
        try
        {
            // 内置插件不允许卸载
            if (plugin.Source == CleanTools.SDK.Enums.PluginSource.BuiltIn)
            {
                await _dialogService.ShowMessageAsync("提示", "内置插件不允许卸载，只能禁用");
                return;
            }
            
            // 确认对话框
            var confirmed = await _dialogService.ShowConfirmAsync(
                "确认卸载",
                $"确定要卸载插件 '{plugin.Name}' 吗？\n\n卸载后需要重启应用才能生效。");
            
            if (!confirmed)
            {
                _logger.LogInformation("用户取消卸载插件: {Name}", plugin.Name);
                return;
            }
            
            _logger.LogInformation("开始卸载插件: {Name}, ID: {Id}", plugin.Name, plugin.Id);

            // 卸载功能暂未实现
            await _dialogService.ShowMessageAsync("功能暂未实现", "第三方插件卸载功能暂未实现，请手动删除插件目录后重启应用。");

            _logger.LogWarning("插件卸载功能暂未实现: {Name}", plugin.Name);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "卸载插件失败: {Name}", plugin.Name);
            await _dialogService.ShowErrorAsync("错误", $"卸载插件失败: {ex.Message}");
        }
    }

    /// <summary>
    /// 配置插件
    /// </summary>
    private async void ConfigurePlugin(PluginInfo plugin)
    {
        try
        {
            _logger.LogInformation("配置插件: {Name}", plugin.Name);
            
            // 自定义扫描插件使用专用配置窗口
            if (plugin.Id == "com.cleantools.builtin.customdirectory")
            {
                await OpenCustomScanConfigDialog();
                return;
            }
            
            // 回收站插件使用专用配置窗口
            if (plugin.Id == "com.cleantools.builtin.recyclebin")
            {
                await OpenRecycleBinConfigDialog();
                return;
            }
            
            // 获取插件实例
            var pluginInstance = _pluginManager.GetAllPlugins()
                .FirstOrDefault(p => p.Info.Id == plugin.Id);
            
            if (pluginInstance == null)
            {
                _logger.LogWarning("未找到插件实例: {Id}", plugin.Id);
                await _dialogService.ShowErrorAsync("错误", "未找到插件实例");
                return;
            }
            
            // 获取清理项定义
            var cleanItems = pluginInstance.GetCleanItems();
            
            if (cleanItems == null || cleanItems.Count == 0)
            {
                // 如果没有清理项，显示基本配置信息
                var enabled = await _configService.GetPluginEnabledAsync(plugin.Id);
                var scanMode = await _configService.GetPluginScanModeAsync(plugin.Id);
                var usageCount = await _configService.GetPluginUsageCountAsync(plugin.Id);
                
                var configInfo = $"插件: {plugin.Name}\n\n" +
                               $"ID: {plugin.Id}\n" +
                               $"分类: {plugin.Category}\n" +
                               $"启用状态: {(enabled ? "启用" : "禁用")}\n" +
                               $"扫描模式: {scanMode?.ToString() ?? "未设置"}\n" +
                               $"使用次数: {usageCount}\n\n" +
                               $"此插件暂无可配置项";
                
                await _dialogService.ShowMessageAsync("插件配置", configInfo);
                return;
            }
            
            // 从数据库加载用户保存的配置
            var savedConfig = await _configService.GetCleanItemsConfigAsync(plugin.Id);
            
            // 如果有保存的配置，合并到当前清理项
            if (savedConfig != null)
            {
                MergeCleanItemsConfig(cleanItems, savedConfig);
            }
            
            // 显示树形配置对话框
            var dialog = new Views.Dialogs.TreeConfigDialog(plugin.Name, cleanItems)
            {
                Owner = System.Windows.Application.Current.MainWindow
            };
            
            if (dialog.ShowDialog() == true && dialog.IsSaved)
            {
                // 保存用户的修改到数据库
                var modifiedItems = dialog.ModifiedItems;
                await _configService.SaveCleanItemsConfigAsync(plugin.Id, modifiedItems);
                
                // 立即更新插件实例的CleanItems（实时生效，无需重启）
                var pluginCleanItems = pluginInstance.GetCleanItems();
                if (pluginCleanItems != null && pluginCleanItems.Any())
                {
                    MergeCleanItemsConfig(pluginCleanItems, modifiedItems);
                    _logger.LogInformation("已实时更新插件配置: {Name}", plugin.Name);
                }
                
                _logger.LogInformation("插件配置已保存: {Name}", plugin.Name);
                await _dialogService.ShowMessageAsync("成功", "配置已保存并实时生效");
            }
            
            // 记录配置查看
            await _configService.UpdatePluginUsageAsync(plugin.Id);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "配置插件失败");
            await _dialogService.ShowErrorAsync("错误", $"配置失败: {ex.Message}");
        }
    }
    
    /// <summary>
    /// 合并清理项配置
    /// </summary>
    private void MergeCleanItemsConfig(
        List<SDK.Models.CleanItemDefinition> current,
        List<SDK.Models.CleanItemDefinition> saved)
    {
        foreach (var currentItem in current)
        {
            var savedItem = saved.FirstOrDefault(s => s.Id == currentItem.Id);
            if (savedItem != null)
            {
                currentItem.Enabled = savedItem.Enabled;
                
                foreach (var currentSubItem in currentItem.SubItems)
                {
                    var savedSubItem = savedItem.SubItems.FirstOrDefault(s => s.Id == currentSubItem.Id);
                    if (savedSubItem != null)
                    {
                        currentSubItem.Enabled = savedSubItem.Enabled;
                    }
                }
            }
        }
    }

    /// <summary>
    /// 加载插件列表
    /// </summary>
    [RelayCommand]
    private async Task LoadPluginsAsync()
    {
        IsLoading = true;

        try
        {
            await Task.Run(() => LoadPlugins());
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "加载插件失败");
        }
        finally
        {
            IsLoading = false;
        }
    }


    /// <summary>
    /// 安装第三方插件
    /// </summary>
    [RelayCommand]
    private async Task InstallPluginAsync()
    {
        try
        {
            _logger.LogInformation("打开安装插件对话框");

            // 安装功能暂未实现，提供手动安装指引
            await _dialogService.ShowMessageAsync(
                "安装第三方插件",
                "自动安装功能暂未实现\n\n手动安装步骤：\n1. 下载 .zip 插件包\n2. 解压到 plugins/Community/ 目录\n3. 确保包含 plugin.json 清单文件\n4. 重启应用加载插件");

            _logger.LogWarning("插件安装功能暂未实现");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "打开安装对话框失败");
            await _dialogService.ShowErrorAsync("错误", $"打开安装对话框失败: {ex.Message}");
        }
    }

    /// <summary>
    /// 一键启用所有插件
    /// </summary>
    public async Task EnableAllPlugins()
    {
        try
        {
            _logger.LogInformation("开始启用所有插件");
            
            var count = 0;
            foreach (var plugin in _allPlugins)
            {
                if (!plugin.IsEnabled)
                {
                    await _configService.SetPluginEnabledAsync(plugin.Id, true);
                    plugin.IsEnabled = true;
                    count++;
                }
            }
            
            // 更新统计和按钮状态
            UpdateButtonStates();
            
            _logger.LogInformation("已启用 {Count} 个插件", count);
            
            if (count > 0)
            {
                await _dialogService.ShowMessageAsync("成功", $"已启用 {count} 个插件");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "一键启用失败");
            await _dialogService.ShowErrorAsync("错误", $"启用失败: {ex.Message}");
        }
    }

    /// <summary>
    /// 一键禁用所有插件
    /// </summary>
    public async Task DisableAllPlugins()
    {
        try
        {
            _logger.LogInformation("开始禁用所有插件");
            
            var count = 0;
            foreach (var plugin in _allPlugins)
            {
                if (plugin.IsEnabled)
                {
                    await _configService.SetPluginEnabledAsync(plugin.Id, false);
                    plugin.IsEnabled = false;
                    count++;
                }
            }
            
            // 更新统计和按钮状态
            UpdateButtonStates();
            
            _logger.LogInformation("已禁用 {Count} 个插件", count);
            
            if (count > 0)
            {
                await _dialogService.ShowMessageAsync("成功", $"已禁用 {count} 个插件");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "一键禁用失败");
            await _dialogService.ShowErrorAsync("错误", $"禁用失败: {ex.Message}");
        }
    }
    
    /// <summary>
    /// 更新按钮状态
    /// </summary>
    private void UpdateButtonStates()
    {
        EnabledCount = _allPlugins.Count(p => p.IsEnabled);
        OnPropertyChanged(nameof(CanEnableAll));
        OnPropertyChanged(nameof(CanDisableAll));
    }
    
    /// <summary>
    /// 打开自定义扫描配置对话框
    /// </summary>
    private async Task OpenCustomScanConfigDialog()
    {
        try
        {
            _logger.LogInformation("打开自定义扫描配置对话框");
            
            var viewModel = _serviceProvider.GetRequiredService<CustomScanConfigViewModel>();
            var dialog = new Views.Windows.CustomScanConfigDialog(viewModel)
            {
                Owner = System.Windows.Application.Current.MainWindow
            };
            
            dialog.ShowDialog();
            
            // 记录配置查看
            await _configService.UpdatePluginUsageAsync("com.cleantools.builtin.customdirectory");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "打开自定义扫描配置对话框失败");
            await _dialogService.ShowErrorAsync("错误", $"打开配置对话框失败: {ex.Message}");
        }
    }
    
    /// <summary>
    /// 打开回收站配置对话框
    /// </summary>
    private async Task OpenRecycleBinConfigDialog()
    {
        try
        {
            _logger.LogInformation("打开回收站配置对话框");
            
            var viewModel = _serviceProvider.GetRequiredService<RecycleBinConfigViewModel>();
            var dialog = new Views.Windows.RecycleBinConfigDialog(viewModel)
            {
                Owner = System.Windows.Application.Current.MainWindow
            };
            
            dialog.ShowDialog();
            
            // 记录配置查看
            await _configService.UpdatePluginUsageAsync("com.cleantools.builtin.recyclebin");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "打开回收站配置对话框失败");
            await _dialogService.ShowErrorAsync("错误", $"打开配置对话框失败: {ex.Message}");
        }
    }
}
