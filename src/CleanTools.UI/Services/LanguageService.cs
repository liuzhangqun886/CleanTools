using System.Windows;
using CleanTools.Core.Services.Config;
using Microsoft.Extensions.Logging;

namespace CleanTools.UI.Services;

/// <summary>
/// 语言服务接口
/// </summary>
public interface ILanguageService
{
    /// <summary>
    /// 当前语言代码
    /// </summary>
    string CurrentLanguage { get; }

    /// <summary>
    /// 支持的语言列表
    /// </summary>
    IReadOnlyList<LanguageInfo> SupportedLanguages { get; }

    /// <summary>
    /// 切换语言
    /// </summary>
    Task SetLanguageAsync(string languageCode);

    /// <summary>
    /// 初始化语言服务
    /// </summary>
    Task InitializeAsync();

    /// <summary>
    /// 语言变更事件
    /// </summary>
    event EventHandler<string>? LanguageChanged;
}

/// <summary>
/// 语言信息
/// </summary>
public record LanguageInfo(string Code, string DisplayName, string NativeName);

/// <summary>
/// 语言服务实现
/// </summary>
public class LanguageService : ILanguageService
{
    private readonly ISettingsService _settingsService;
    private readonly ILogger<LanguageService> _logger;
    private string _currentLanguage = "zh-CN";

    private static readonly List<LanguageInfo> _supportedLanguages = new()
    {
        new LanguageInfo("zh-CN", "Chinese (Simplified)", "简体中文"),
        new LanguageInfo("en-US", "English (US)", "English")
    };

    public string CurrentLanguage => _currentLanguage;
    public IReadOnlyList<LanguageInfo> SupportedLanguages => _supportedLanguages;

    public event EventHandler<string>? LanguageChanged;

    public LanguageService(ISettingsService settingsService, ILogger<LanguageService> logger)
    {
        _settingsService = settingsService;
        _logger = logger;
    }

    public async Task InitializeAsync()
    {
        try
        {
            await _settingsService.InitializeAsync();
            var savedLanguage = await _settingsService.GetAsync("app.language", "zh-CN");

            if (_supportedLanguages.Any(l => l.Code == savedLanguage))
            {
                _currentLanguage = savedLanguage;
            }

            ApplyLanguage(_currentLanguage);
            _logger.LogInformation("语言服务初始化完成，当前语言: {Language}", _currentLanguage);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "语言服务初始化失败");
            ApplyLanguage("zh-CN");
        }
    }

    public async Task SetLanguageAsync(string languageCode)
    {
        if (!_supportedLanguages.Any(l => l.Code == languageCode))
        {
            _logger.LogWarning("不支持的语言代码: {Code}", languageCode);
            return;
        }

        if (_currentLanguage == languageCode)
            return;

        _currentLanguage = languageCode;
        ApplyLanguage(languageCode);

        try
        {
            await _settingsService.SetAsync("app.language", languageCode);
            _logger.LogInformation("语言已切换为: {Language}", languageCode);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "保存语言设置失败");
        }

        LanguageChanged?.Invoke(this, languageCode);
    }

    private void ApplyLanguage(string languageCode)
    {
        var resourceUri = new Uri($"/Resources/Languages/Strings.{languageCode}.xaml", UriKind.Relative);

        try
        {
            var newDict = new ResourceDictionary { Source = resourceUri };
            var app = Application.Current;

            // 查找并移除旧的语言资源字典
            ResourceDictionary? oldDict = null;
            foreach (var dict in app.Resources.MergedDictionaries)
            {
                if (dict.Source?.OriginalString.Contains("/Languages/Strings.") == true)
                {
                    oldDict = dict;
                    break;
                }
            }

            if (oldDict != null)
            {
                app.Resources.MergedDictionaries.Remove(oldDict);
            }

            // 添加新的语言资源字典
            app.Resources.MergedDictionaries.Add(newDict);

            _logger.LogDebug("语言资源已加载: {Uri}", resourceUri);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "加载语言资源失败: {Uri}", resourceUri);
        }
    }
}
