using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CleanTools.Core.Services.Config;
using CleanTools.UI.Services;
using Microsoft.Extensions.Logging;

namespace CleanTools.UI.ViewModels;

/// <summary>
/// 设置页面 ViewModel
/// </summary>
public partial class SettingsViewModel : ObservableObject
{
    private readonly ISettingsService _settingsService;
    private readonly IThemeService _themeService;
    private readonly ILanguageService _languageService;
    private readonly IDialogService _dialogService;
    private readonly ILogger<SettingsViewModel> _logger;
    private bool _isLoading;

    [ObservableProperty]
    private bool _isDarkTheme;

    [ObservableProperty]
    private bool _autoStart;

    [ObservableProperty]
    private bool _showNotifications = true;

    [ObservableProperty]
    private bool _autoClean;

    [ObservableProperty]
    private bool _userExperience = true;

    [ObservableProperty]
    private bool _betaUpdate;

    [ObservableProperty]
    private bool _minimizeToTray;

    [ObservableProperty]
    private bool _checkUpdatesOnStartup = true;

    [ObservableProperty]
    private bool _moveToRecycleBinByDefault = true;

    [ObservableProperty]
    private bool _confirmBeforeClean = true;

    [ObservableProperty]
    private int _maxParallelTasks = 4;

    [ObservableProperty]
    private string _version = "1.0.0";

    [ObservableProperty]
    private string _selectedLanguage = "zh-CN";

    [ObservableProperty]
    private IReadOnlyList<LanguageInfo> _availableLanguages = Array.Empty<LanguageInfo>();

    public SettingsViewModel(
        ISettingsService settingsService,
        IThemeService themeService,
        ILanguageService languageService,
        IDialogService dialogService,
        ILogger<SettingsViewModel> logger)
    {
        _settingsService = settingsService;
        _themeService = themeService;
        _languageService = languageService;
        _dialogService = dialogService;
        _logger = logger;

        AvailableLanguages = _languageService.SupportedLanguages;

        // 异步加载设置
        _ = LoadSettingsAsync();
    }

    private async Task LoadSettingsAsync()
    {
        _isLoading = true;
        try
        {
            await _settingsService.InitializeAsync();

            IsDarkTheme = await _settingsService.GetAsync("theme.dark", true);
            AutoStart = await _settingsService.GetAsync("app.autoStart", false);
            MinimizeToTray = await _settingsService.GetAsync("app.minimizeToTray", true);
            CheckUpdatesOnStartup = await _settingsService.GetAsync("app.checkUpdatesOnStartup", true);
            MoveToRecycleBinByDefault = await _settingsService.GetAsync("clean.moveToRecycleBin", true);
            ConfirmBeforeClean = await _settingsService.GetAsync("clean.confirmBeforeClean", true);
            MaxParallelTasks = await _settingsService.GetAsync("clean.maxParallelTasks", 4);
            ShowNotifications = await _settingsService.GetAsync("notification.enabled", true);
            SelectedLanguage = _languageService.CurrentLanguage;

            // 同步主题状态
            _themeService.SetTheme(IsDarkTheme);

            _logger.LogInformation("设置已加载");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "加载设置失败");
        }
        finally
        {
            _isLoading = false;
        }
    }

    /// <summary>
    /// 切换主题
    /// </summary>
    partial void OnIsDarkThemeChanged(bool value)
    {
        _themeService.SetTheme(value);
        if (!_isLoading)
        {
            _ = SaveSettingAsync("theme.dark", value);
        }
        _logger.LogInformation("主题已切换: {Theme}", value ? "暗色" : "亮色");
    }

    partial void OnAutoStartChanged(bool value)
    {
        if (!_isLoading) _ = SaveSettingAsync("app.autoStart", value);
    }

    partial void OnMinimizeToTrayChanged(bool value)
    {
        if (!_isLoading) _ = SaveSettingAsync("app.minimizeToTray", value);
    }

    partial void OnCheckUpdatesOnStartupChanged(bool value)
    {
        if (!_isLoading) _ = SaveSettingAsync("app.checkUpdatesOnStartup", value);
    }

    partial void OnMoveToRecycleBinByDefaultChanged(bool value)
    {
        if (!_isLoading) _ = SaveSettingAsync("clean.moveToRecycleBin", value);
    }

    partial void OnConfirmBeforeCleanChanged(bool value)
    {
        if (!_isLoading) _ = SaveSettingAsync("clean.confirmBeforeClean", value);
    }

    partial void OnMaxParallelTasksChanged(int value)
    {
        if (!_isLoading) _ = SaveSettingAsync("clean.maxParallelTasks", value);
    }

    partial void OnShowNotificationsChanged(bool value)
    {
        if (!_isLoading) _ = SaveSettingAsync("notification.enabled", value);
    }

    partial void OnSelectedLanguageChanged(string value)
    {
        if (!_isLoading && value != _languageService.CurrentLanguage)
        {
            _ = _languageService.SetLanguageAsync(value);
            _logger.LogInformation("语言已切换: {Language}", value);
        }
    }

    private async Task SaveSettingAsync<T>(string key, T value)
    {
        try
        {
            await _settingsService.SetAsync(key, value);
            _logger.LogDebug("设置已保存: {Key} = {Value}", key, value);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "保存设置失败: {Key}", key);
        }
    }

    /// <summary>
    /// 设置亮色主题
    /// </summary>
    [RelayCommand]
    private void SetLightTheme()
    {
        IsDarkTheme = false;
    }

    /// <summary>
    /// 设置暗色主题
    /// </summary>
    [RelayCommand]
    private void SetDarkTheme()
    {
        IsDarkTheme = true;
    }

    /// <summary>
    /// 设置中文
    /// </summary>
    [RelayCommand]
    private void SetChineseLanguage()
    {
        SelectedLanguage = "zh-CN";
    }

    /// <summary>
    /// 设置英文
    /// </summary>
    [RelayCommand]
    private void SetEnglishLanguage()
    {
        SelectedLanguage = "en-US";
    }

    /// <summary>
    /// 保存设置
    /// </summary>
    [RelayCommand]
    private async Task SaveSettingsAsync()
    {
        try
        {
            await _dialogService.ShowMessageAsync("设置", "所有设置已自动保存");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "保存设置失败");
            await _dialogService.ShowErrorAsync("错误", "保存设置失败");
        }
    }

    /// <summary>
    /// 重置设置
    /// </summary>
    [RelayCommand]
    private async Task ResetSettingsAsync()
    {
        var confirmed = await _dialogService.ShowConfirmAsync(
            "重置设置",
            "确定要重置所有设置为默认值吗？");

        if (!confirmed)
            return;

        try
        {
            await _settingsService.ResetAllAsync();

            // 重新加载设置
            await LoadSettingsAsync();

            // 重置语言为中文
            await _languageService.SetLanguageAsync("zh-CN");

            _logger.LogInformation("设置已重置");
            await _dialogService.ShowMessageAsync("设置", "设置已重置为默认值");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "重置设置失败");
            await _dialogService.ShowErrorAsync("错误", "重置设置失败");
        }
    }

    /// <summary>
    /// 关于
    /// </summary>
    [RelayCommand]
    private async Task ShowAboutAsync()
    {
        await _dialogService.ShowMessageAsync(
            "关于 CleanTools",
            $"CleanTools - 系统清理工具\n\n" +
            $"版本: {Version}\n" +
            $"作者: CleanTools Team\n\n" +
            $"一个基于插件架构的 Windows 系统清理工具。");
    }
}
