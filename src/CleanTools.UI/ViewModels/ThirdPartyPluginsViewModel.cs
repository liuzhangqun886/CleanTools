using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CleanTools.UI.Models;
using CleanTools.UI.Services;
using Microsoft.Extensions.Logging;
using System.Collections.ObjectModel;

namespace CleanTools.UI.ViewModels;

/// <summary>
/// 三方插件页面 ViewModel
/// </summary>
public partial class ThirdPartyPluginsViewModel : ObservableObject
{
    private readonly CleanTools.PluginHost.PluginManager _pluginManager;
    private readonly IDialogService _dialogService;
    private readonly ILogger<ThirdPartyPluginsViewModel> _logger;
    private readonly CleanTools.Core.Services.Config.IPluginConfigService _configService;
    private readonly IPluginInstallService _installService;
    private readonly IPluginTrashService _trashService;

    // 全部插件列表（用于搜索过滤）
    private List<ThirdPartyPluginCardViewModel> _allPlugins = new();

    [ObservableProperty]
    private bool _isLoading;

    [ObservableProperty]
    private string _searchText = string.Empty;

    [ObservableProperty]
    private int _totalCount;

    [ObservableProperty]
    private int _enabledCount;

    [ObservableProperty]
    private bool _isEmpty = true;

    /// <summary>
    /// 是否可以启用全部（存在未启用的插件）
    /// </summary>
    public bool CanEnableAll => Plugins.Any(p => !p.IsEnabled);

    /// <summary>
    /// 是否可以禁用全部（存在已启用的插件）
    /// </summary>
    public bool CanDisableAll => Plugins.Any(p => p.IsEnabled);

    /// <summary>
    /// 回收站中的插件数量
    /// </summary>
    public int TrashCount => _trashService.GetTrashCount();

    public ObservableCollection<ThirdPartyPluginCardViewModel> Plugins { get; } = new();

    public ThirdPartyPluginsViewModel(
        CleanTools.PluginHost.PluginManager pluginManager,
        IDialogService dialogService,
        ILogger<ThirdPartyPluginsViewModel> logger,
        CleanTools.Core.Services.Config.IPluginConfigService configService,
        IPluginInstallService installService,
        IPluginTrashService trashService)
    {
        _pluginManager = pluginManager ?? throw new ArgumentNullException(nameof(pluginManager));
        _dialogService = dialogService;
        _logger = logger;
        _configService = configService;
        _installService = installService;
        _trashService = trashService;

        _ = LoadPluginsAsync();
    }

    /// <summary>
    /// 搜索文本变化时触发过滤
    /// </summary>
    partial void OnSearchTextChanged(string value)
    {
        ApplyFilter();
    }

    /// <summary>
    /// 应用搜索过滤
    /// </summary>
    private void ApplyFilter()
    {
        var filtered = _allPlugins.AsEnumerable();

        // 搜索过滤
        if (!string.IsNullOrWhiteSpace(SearchText))
        {
            var search = SearchText.Trim();
            filtered = filtered.Where(p =>
                p.Name.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                p.Author.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                p.Description.Contains(search, StringComparison.OrdinalIgnoreCase));
        }

        // 更新显示列表
        Plugins.Clear();
        foreach (var p in filtered)
        {
            Plugins.Add(p);
        }

        UpdateCounts();
    }

    /// <summary>
    /// 更新统计数据
    /// </summary>
    private void UpdateCounts()
    {
        TotalCount = _allPlugins.Count;
        EnabledCount = _allPlugins.Count(p => p.IsEnabled);
        IsEmpty = Plugins.Count == 0;
        OnPropertyChanged(nameof(CanEnableAll));
        OnPropertyChanged(nameof(CanDisableAll));
    }

    /// <summary>
    /// 加载三方插件
    /// </summary>
    private async Task LoadPluginsAsync()
    {
        try
        {
            IsLoading = true;
            _allPlugins.Clear();
            Plugins.Clear();

            var allPluginInfos = _pluginManager.GetAllPluginInfos();

            // 从 manifest 获取插件来源
            foreach (var pluginInfo in allPluginInfos)
            {
                var manifest = _pluginManager.GetPluginManifest(pluginInfo.Id);
                if (manifest != null)
                {
                    pluginInfo.Source = manifest.Source switch
                    {
                        SDK.Models.ModuleSource.BuiltIn => SDK.Enums.PluginSource.BuiltIn,
                        SDK.Models.ModuleSource.Official => SDK.Enums.PluginSource.Official,
                        SDK.Models.ModuleSource.Community => SDK.Enums.PluginSource.Community,
                        _ => SDK.Enums.PluginSource.Community
                    };
                }
            }

            // 筛选三方插件（Official 和 Community）
            var thirdPartyPlugins = allPluginInfos
                .Where(p => p.Source == SDK.Enums.PluginSource.Official ||
                           p.Source == SDK.Enums.PluginSource.Community)
                .ToList();

            _logger.LogInformation("获取到 {Count} 个三方插件", thirdPartyPlugins.Count);

            int colorIndex = 0;
            foreach (var pluginInfo in thirdPartyPlugins)
            {
                // 从数据库读取启用状态
                try
                {
                    var enabled = await _configService.GetPluginEnabledAsync(pluginInfo.Id);
                    pluginInfo.IsEnabled = enabled;
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "读取插件状态失败: {Name}", pluginInfo.Name);
                }

                // 从数据库加载用户保存的CleanItems配置并合并到插件实例
                var pluginInstance = _pluginManager.GetAllPlugins()
                    .FirstOrDefault(p => p.Info.Id == pluginInfo.Id);
                if (pluginInstance != null)
                {
                    var cleanItems = pluginInstance.GetCleanItems();
                    if (cleanItems != null && cleanItems.Count > 0)
                    {
                        try
                        {
                            var savedConfig = await _configService.GetCleanItemsConfigAsync(pluginInfo.Id);
                            if (savedConfig != null)
                            {
                                MergeCleanItemsConfig(cleanItems, savedConfig);
                                _logger.LogDebug("  [{Name}] 已从数据库加载CleanItems配置", pluginInfo.Name);
                            }
                        }
                        catch (Exception ex)
                        {
                            _logger.LogWarning(ex, "  [{Name}] 加载CleanItems配置失败", pluginInfo.Name);
                        }
                    }
                }

                var cardViewModel = new ThirdPartyPluginCardViewModel(
                    pluginInfo,
                    TogglePluginEnabledAsync,
                    ConfigurePluginAsync,
                    UninstallPluginAsync)
                {
                    ColorIndex = colorIndex++ % 7
                };

                _allPlugins.Add(cardViewModel);
            }

            // 应用当前搜索过滤
            ApplyFilter();

            _logger.LogInformation("加载了 {Count} 个三方插件", _allPlugins.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "加载三方插件失败");
        }
        finally
        {
            IsLoading = false;
        }
    }

    /// <summary>
    /// 切换插件启用状态
    /// </summary>
    private async Task TogglePluginEnabledAsync(SDK.Models.PluginInfo plugin)
    {
        try
        {
            var currentEnabled = await _configService.GetPluginEnabledAsync(plugin.Id);
            var newEnabled = !currentEnabled;

            await _configService.SetPluginEnabledAsync(plugin.Id, newEnabled);
            plugin.IsEnabled = newEnabled;

            // 只更新对应卡片的状态
            var card = Plugins.FirstOrDefault(p => p.Id == plugin.Id);
            if (card != null)
            {
                card.IsEnabled = newEnabled;
            }

            // 同步更新 _allPlugins 中的状态
            var allCard = _allPlugins.FirstOrDefault(p => p.Id == plugin.Id);
            if (allCard != null)
            {
                allCard.IsEnabled = newEnabled;
            }

            _logger.LogInformation("插件 {Name} 状态已切换为 {Enabled}", plugin.Name, newEnabled);

            // 更新统计
            UpdateCounts();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "切换插件状态失败");
            await _dialogService.ShowErrorAsync("错误", $"切换插件状态失败: {ex.Message}");
        }
    }

    /// <summary>
    /// 配置插件
    /// </summary>
    private async Task ConfigurePluginAsync(SDK.Models.PluginInfo plugin)
    {
        try
        {
            _logger.LogInformation("配置三方插件: {Name}", plugin.Name);

            var pluginInstance = _pluginManager.GetAllPlugins()
                .FirstOrDefault(p => p.Info.Id == plugin.Id);

            if (pluginInstance == null)
            {
                await _dialogService.ShowErrorAsync("错误", "未找到插件实例");
                return;
            }

            var cleanItems = pluginInstance.GetCleanItems();

            if (cleanItems == null || cleanItems.Count == 0)
            {
                await _dialogService.ShowMessageAsync("插件配置", $"插件 {plugin.Name} 暂无可配置项");
                return;
            }

            var savedConfig = await _configService.GetCleanItemsConfigAsync(plugin.Id);
            if (savedConfig != null)
            {
                MergeCleanItemsConfig(cleanItems, savedConfig);
            }

            var dialog = new Views.Dialogs.TreeConfigDialog(plugin.Name, cleanItems)
            {
                Owner = System.Windows.Application.Current.MainWindow
            };

            if (dialog.ShowDialog() == true && dialog.IsSaved)
            {
                await _configService.SaveCleanItemsConfigAsync(plugin.Id, dialog.ModifiedItems);
                _logger.LogInformation("三方插件配置已保存: {Name}", plugin.Name);
                await _dialogService.ShowMessageAsync("成功", "配置已保存");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "配置三方插件失败");
            await _dialogService.ShowErrorAsync("错误", $"配置失败: {ex.Message}");
        }
    }

    /// <summary>
    /// 卸载插件
    /// </summary>
    private async Task UninstallPluginAsync(SDK.Models.PluginInfo plugin)
    {
        try
        {
            // 只允许卸载社区插件和官方插件
            if (plugin.Source != SDK.Enums.PluginSource.Community &&
                plugin.Source != SDK.Enums.PluginSource.Official)
            {
                await _dialogService.ShowErrorAsync("无法卸载", "只能卸载第三方插件，内置插件无法卸载。");
                return;
            }

            var confirmed = await _dialogService.ShowConfirmAsync(
                "确认卸载",
                $"确定要卸载插件 '{plugin.Name}' 吗？\n\n插件将被移动到回收站，您可以随时恢复。");

            if (!confirmed) return;

            _logger.LogInformation("开始卸载三方插件到回收站: {Name} ({Id}), 路径: {Path}", plugin.Name, plugin.Id, plugin.InstallPath);

            // 优先使用插件自带的安装路径，如果没有则尝试查找
            var pluginPath = !string.IsNullOrWhiteSpace(plugin.InstallPath)
                ? plugin.InstallPath
                : _installService.GetPluginInstallPath(plugin.Id);

            if (string.IsNullOrWhiteSpace(pluginPath))
            {
                await _dialogService.ShowErrorAsync("卸载失败", "无法找到插件安装路径");
                return;
            }

            // 使用回收站服务
            var sourceStr = plugin.Source == SDK.Enums.PluginSource.Official ? "官方" : "社区";
            var success = await _trashService.MoveToTrashAsync(
                plugin.Id,
                pluginPath,
                plugin.Name,
                plugin.Version?.ToString() ?? "1.0.0",
                sourceStr,
                plugin.Author,
                plugin.Description);

            if (success)
            {
                await _dialogService.ShowMessageAsync("卸载成功", $"插件 {plugin.Name} 已移动到回收站。\n\n您可以在回收站中随时恢复。");

                // 从列表中移除该插件
                var cardToRemove = Plugins.FirstOrDefault(p => p.Id == plugin.Id);
                if (cardToRemove != null)
                {
                    Plugins.Remove(cardToRemove);
                }

                var allCardToRemove = _allPlugins.FirstOrDefault(p => p.Id == plugin.Id);
                if (allCardToRemove != null)
                {
                    _allPlugins.Remove(allCardToRemove);
                }

                // 更新统计
                UpdateCounts();
                OnPropertyChanged(nameof(TrashCount));
            }
            else
            {
                await _dialogService.ShowErrorAsync("卸载失败", "无法将插件移动到回收站，文件可能正在使用中。");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "卸载三方插件失败");
            await _dialogService.ShowErrorAsync("错误", $"卸载失败: {ex.Message}");
        }
    }

    /// <summary>
    /// 打开回收站对话框
    /// </summary>
    [RelayCommand]
    private async Task OpenTrashAsync()
    {
        try
        {
            // 记录打开前的回收站数量
            var countBefore = _trashService.GetTrashCount();

            var dialog = new Views.Windows.PluginTrashDialog(_trashService, _dialogService)
            {
                Owner = System.Windows.Application.Current.MainWindow
            };
            dialog.ShowDialog();

            // 刷新回收站计数
            OnPropertyChanged(nameof(TrashCount));

            // 如果回收站数量减少了（说明有插件被恢复或删除），刷新插件列表
            var countAfter = _trashService.GetTrashCount();
            if (countAfter < countBefore)
            {
                // 有插件被恢复，重新加载插件列表以显示恢复的插件
                await LoadPluginsAsync();
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "打开回收站失败");
            await _dialogService.ShowErrorAsync("错误", $"打开回收站失败: {ex.Message}");
        }
    }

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
    /// 一键启用所有插件
    /// </summary>
    public async Task EnableAllPlugins()
    {
        try
        {
            _logger.LogInformation("开始启用所有三方插件");
            var count = 0;
            foreach (var plugin in Plugins.Where(p => !p.IsEnabled).ToList())
            {
                await _configService.SetPluginEnabledAsync(plugin.Id, true);
                plugin.IsEnabled = true;

                // 同步 _allPlugins
                var allPlugin = _allPlugins.FirstOrDefault(p => p.Id == plugin.Id);
                if (allPlugin != null) allPlugin.IsEnabled = true;

                count++;
            }

            UpdateCounts();

            if (count > 0)
            {
                await _dialogService.ShowMessageAsync("成功", $"已启用 {count} 个插件");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "启用全部失败");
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
            _logger.LogInformation("开始禁用所有三方插件");
            var count = 0;
            foreach (var plugin in Plugins.Where(p => p.IsEnabled).ToList())
            {
                await _configService.SetPluginEnabledAsync(plugin.Id, false);
                plugin.IsEnabled = false;

                // 同步 _allPlugins
                var allPlugin = _allPlugins.FirstOrDefault(p => p.Id == plugin.Id);
                if (allPlugin != null) allPlugin.IsEnabled = false;

                count++;
            }

            UpdateCounts();

            if (count > 0)
            {
                await _dialogService.ShowMessageAsync("成功", $"已禁用 {count} 个插件");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "禁用全部失败");
            await _dialogService.ShowErrorAsync("错误", $"禁用失败: {ex.Message}");
        }
    }

    [RelayCommand]
    private async Task InstallPluginAsync()
    {
        try
        {
            _logger.LogInformation("打开安装插件对话框");

            Views.Windows.InstallPluginDialog dialog;
            try
            {
                dialog = new Views.Windows.InstallPluginDialog
                {
                    Owner = System.Windows.Application.Current.MainWindow
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "创建安装对话框失败");
                await _dialogService.ShowErrorAsync("错误", $"无法打开安装对话框: {ex.Message}");
                return;
            }

            if (dialog.ShowDialog() == true)
            {
                PluginInstallResult result;

                if (dialog.IsOnlineInstall)
                {
                    // 在线安装
                    var url = dialog.PluginUrl;
                    if (string.IsNullOrWhiteSpace(url))
                    {
                        await _dialogService.ShowErrorAsync("错误", "请输入有效的下载链接");
                        return;
                    }

                    _logger.LogInformation("开始从URL安装插件: {Url}", url);

                    // 显示进度对话框
                    var progressDialog = new Views.Windows.PluginInstallProgressDialog
                    {
                        Owner = System.Windows.Application.Current.MainWindow
                    };

                    var progress = new Progress<PluginInstallProgress>(p =>
                    {
                        progressDialog.UpdateProgress(p.Stage, p.Percentage, p.Message);
                    });

                    // 启动安装任务
                    var installTask = _installService.InstallFromUrlAsync(url, progress, progressDialog.CancellationToken);

                    // 显示进度对话框（非模态方式启动任务）
                    _ = Task.Run(async () =>
                    {
                        result = await installTask;
                        await System.Windows.Application.Current.Dispatcher.InvokeAsync(() =>
                        {
                            progressDialog.Close();
                            _ = ShowInstallResultAsync(result);
                        });
                    });

                    progressDialog.ShowDialog();
                }
                else
                {
                    // 本地安装
                    var filePath = dialog.PluginFilePath;
                    if (string.IsNullOrWhiteSpace(filePath))
                    {
                        await _dialogService.ShowErrorAsync("错误", "请选择有效的插件文件");
                        return;
                    }

                    _logger.LogInformation("开始从本地文件安装插件: {Path}", filePath);

                    // 显示进度对话框
                    var progressDialog = new Views.Windows.PluginInstallProgressDialog
                    {
                        Owner = System.Windows.Application.Current.MainWindow
                    };

                    var progress = new Progress<PluginInstallProgress>(p =>
                    {
                        progressDialog.UpdateProgress(p.Stage, p.Percentage, p.Message);
                    });

                    // 启动安装任务
                    var installTask = _installService.InstallFromFileAsync(filePath, progress, progressDialog.CancellationToken);

                    _ = Task.Run(async () =>
                    {
                        result = await installTask;
                        await System.Windows.Application.Current.Dispatcher.InvokeAsync(() =>
                        {
                            progressDialog.Close();
                            _ = ShowInstallResultAsync(result);
                        });
                    });

                    progressDialog.ShowDialog();
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "安装插件失败");
            await _dialogService.ShowErrorAsync("错误", $"安装插件失败: {ex.Message}");
        }
    }

    private async Task ShowInstallResultAsync(PluginInstallResult result)
    {
        if (result.Success)
        {
            await _dialogService.ShowMessageAsync("安装成功", result.Message ?? "插件安装成功！");
            // 刷新插件列表
            await LoadPluginsAsync();
        }
        else
        {
            await _dialogService.ShowErrorAsync("安装失败", result.Message ?? "插件安装失败");
        }
    }

    /// <summary>
    /// 打开插件目录
    /// </summary>
    [RelayCommand]
    private void OpenPluginsFolder()
    {
        try
        {
            var pluginsDir = _installService.GetCommunityPluginsDirectory();
            if (!System.IO.Directory.Exists(pluginsDir))
            {
                System.IO.Directory.CreateDirectory(pluginsDir);
            }
            System.Diagnostics.Process.Start("explorer.exe", pluginsDir);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "打开插件目录失败");
        }
    }
}
