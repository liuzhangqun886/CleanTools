using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CleanTools.SDK.Abstractions;
using CleanTools.UI.Models;
using CleanTools.UI.Services;
using CleanTools.UI.Views.Pages;
using MaterialDesignThemes.Wpf;
using Microsoft.Extensions.Logging;
using CleanTools.UI;

namespace CleanTools.UI.ViewModels;

/// <summary>
/// 主窗口 ViewModel
/// </summary>
public partial class MainViewModel : ObservableObject
{
    private readonly INavigationService _navigationService;
    private readonly IThemeService _themeService;
    private readonly IDatabaseService _databaseService;
    private readonly ILogger<MainViewModel> _logger;

    [ObservableProperty]
    private string _title = "CleanTools";

    [ObservableProperty]
    private string _statusText = "就绪";

    [ObservableProperty]
    private bool _isDarkTheme;

    [ObservableProperty]
    private string _selectedMenuItem = "扫描";

    /// <summary>
    /// 数据库状态文本
    /// </summary>
    [ObservableProperty]
    private string _databaseStatusText = "数据库就绪";

    /// <summary>
    /// 数据库状态颜色（绿色=就绪，红色=异常，黄色=加载中）
    /// </summary>
    [ObservableProperty]
    private string _databaseStatusColor = "#4CAF50";

    /// <summary>
    /// 导航项集合
    /// </summary>
    public ObservableCollection<NavigationItem> NavigationItems { get; } = new();

    public MainViewModel(
        INavigationService navigationService,
        IThemeService themeService,
        IDatabaseService databaseService,
        ILogger<MainViewModel> logger)
    {
        _navigationService = navigationService;
        _themeService = themeService;
        _databaseService = databaseService;
        _logger = logger;

        // 初始化导航项
        InitializeNavigationItems();
    }

    /// <summary>
    /// 初始化导航项
    /// </summary>
    private void InitializeNavigationItems()
    {
        NavigationItems.Add(new NavigationItem
        {
            Id = "scan",
            Title = "扫描清理",
            Icon = PackIconKind.Broom,
            PageType = typeof(ScanPage)
        });

        NavigationItems.Add(new NavigationItem
        {
            Id = "plugins-builtin",
            Title = "内置插件",
            Icon = PackIconKind.Puzzle,
            PageType = typeof(PluginsPage),
            Parameter = "BuiltIn"
        });

        NavigationItems.Add(new NavigationItem
        {
            Id = "plugins-thirdparty",
            Title = "三方插件",
            Icon = PackIconKind.PackageVariant,
            PageType = typeof(ThirdPartyPluginsPage),
            Parameter = "ThirdParty"
        });

        NavigationItems.Add(new NavigationItem
        {
            Id = "disk-analyzer",
            Title = "磁盘分析",
            Icon = PackIconKind.ChartDonut,
            PageType = typeof(DiskAnalyzerPage)
        });

        NavigationItems.Add(new NavigationItem
        {
            Id = "database",
            Title = "数据管理",
            Icon = PackIconKind.Database,
            PageType = typeof(DatabaseManagementPage)
        });

        NavigationItems.Add(new NavigationItem
        {
            Id = "settings",
            Title = "软件设置",
            Icon = PackIconKind.Cog,
            PageType = typeof(SettingsPage)
        });

        NavigationItems.Add(new NavigationItem
        {
            Id = "help",
            Title = "软件帮助",
            Icon = PackIconKind.BookOpenPageVariant,
            PageType = typeof(HelpPage),
            IsBottomItem = true
        });

        NavigationItems.Add(new NavigationItem
        {
            Id = "about",
            Title = "关于我们",
            Icon = PackIconKind.AccountCircleOutline,
            PageType = typeof(AboutPage),
            IsBottomItem = true
        });
    }

    /// <summary>
    /// 初始化导航（在 MainWindow 加载后调用）
    /// </summary>
    public void InitializeNavigation()
    {
        // 默认导航到扫描页面
        NavigateToScanCommand.Execute(null);
    }

    /// <summary>
    /// 导航到扫描页面
    /// </summary>
    [RelayCommand]
    private void NavigateToScan()
    {
        _navigationService.NavigateTo(typeof(Views.Pages.ScanPage));
        SelectedMenuItem = "扫描";
        _logger.LogInformation("导航到扫描页面");
    }

    /// <summary>
    /// 导航到清理页面
    /// </summary>
    [RelayCommand]
    private void NavigateToClean()
    {
        _navigationService.NavigateTo(typeof(CleanPage));
        SelectedMenuItem = "清理";
        _logger.LogInformation("导航到清理页面");
    }

    /// <summary>
    /// 导航到插件页面
    /// </summary>
    [RelayCommand]
    private void NavigateToPlugins(string? source = null)
    {
        _navigationService.NavigateTo(typeof(PluginsPage), source ?? string.Empty);
        SelectedMenuItem = source == "ThirdParty" ? "三方插件" : "内置插件";
        _logger.LogInformation("导航到插件页面（{Source}）", source ?? "全部");
    }

    /// <summary>
    /// 导航到三方插件页面
    /// </summary>
    [RelayCommand]
    private void NavigateToThirdPartyPlugins()
    {
        _navigationService.NavigateTo(typeof(ThirdPartyPluginsPage));
        SelectedMenuItem = "三方插件";
        _logger.LogInformation("导航到三方插件页面");
    }

    /// <summary>
    /// 导航到磁盘分析页面
    /// </summary>
    [RelayCommand]
    private void NavigateToDiskAnalyzer()
    {
        _logger.LogInformation("[MainViewModel] NavigateToDiskAnalyzer Command 被调用");
        DebugHelper.Log("[MainViewModel] NavigateToDiskAnalyzer 执行");
        _navigationService.NavigateTo(typeof(Views.Pages.DiskAnalyzerPage));
        SelectedMenuItem = "磁盘分析";
        _logger.LogInformation("导航到磁盘分析页面");
    }

    /// <summary>
    /// 导航到数据管理页面
    /// </summary>
    [RelayCommand]
    private void NavigateToDatabase()
    {
        _navigationService.NavigateTo(typeof(DatabaseManagementPage));
        SelectedMenuItem = "数据管理";
        _logger.LogInformation("导航到数据管理页面");
    }

    /// <summary>
    /// 导航到设置页面
    /// </summary>
    [RelayCommand]
    private void NavigateToSettings()
    {
        _navigationService.NavigateTo(typeof(SettingsPage));
        SelectedMenuItem = "设置";
        _logger.LogInformation("导航到设置页面");
    }

    /// <summary>
    /// 导航到帮助页面
    /// </summary>
    [RelayCommand]
    private void NavigateToHelp()
    {
        _navigationService.NavigateTo(typeof(HelpPage));
        SelectedMenuItem = "帮助";
        _logger.LogInformation("导航到帮助页面");
    }

    /// <summary>
    /// 导航到关于页面
    /// </summary>
    [RelayCommand]
    private void NavigateToAbout()
    {
        _navigationService.NavigateTo(typeof(AboutPage));
        SelectedMenuItem = "关于";
        _logger.LogInformation("导航到关于页面");
    }

    /// <summary>
    /// 切换主题
    /// </summary>
    [RelayCommand]
    private void ToggleTheme()
    {
        IsDarkTheme = !IsDarkTheme;
        _themeService.SetTheme(IsDarkTheme);
        _logger.LogInformation("切换主题: {Theme}", IsDarkTheme ? "暗色" : "亮色");
    }

    /// <summary>
    /// 更新状态文本
    /// </summary>
    public void UpdateStatus(string status)
    {
        StatusText = status;
    }

    /// <summary>
    /// 重新加载数据库
    /// </summary>
    [RelayCommand]
    private async Task ReloadDatabaseAsync()
    {
        try
        {
            DatabaseStatusText = "更新中...";
            DatabaseStatusColor = "#FF9800"; // 橙色：加载中
            _logger.LogInformation("开始重新加载数据库");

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
            if (!isReady)
            {
                throw new Exception("数据库未就绪");
            }

            // 让用户能看到加载过程
            await Task.Delay(500);

            DatabaseStatusText = "数据库就绪";
            DatabaseStatusColor = "#4CAF50"; // 绿色：就绪
            _logger.LogInformation("数据库加载完成");
        }
        catch (Exception ex)
        {
            DatabaseStatusText = "数据库异常";
            DatabaseStatusColor = "#F44336"; // 红色：异常
            _logger.LogError(ex, "数据库加载失败");
        }
    }

    /// <summary>
    /// 设置数据库状态
    /// </summary>
    public void SetDatabaseStatus(string status, string color)
    {
        DatabaseStatusText = status;
        DatabaseStatusColor = color;
    }
}
