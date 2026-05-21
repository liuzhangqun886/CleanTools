using System;
using System.IO;
using System.Text.Json;
using System.Windows;

namespace CleanTools.UI.Services;

/// <summary>
/// 主题模式枚举
/// </summary>
public enum ThemeMode
{
    Light,
    Dark
}

/// <summary>
/// 主题变更事件参数
/// </summary>
public class ThemeChangedEventArgs : EventArgs
{
    public ThemeMode NewTheme { get; set; }
    public ThemeMode OldTheme { get; set; }
}

/// <summary>
/// 主题管理器 - 单例模式
/// 负责管理亮色/暗色主题切换、保存和恢复主题偏好
/// </summary>
public class ThemeManager : IThemeManager
{
    private static ThemeManager? _instance;
    private static readonly object _lock = new();
    private const string ConfigFileName = "theme-config.json";
    private readonly string _configFilePath;

    /// <summary>
    /// 获取 ThemeManager 单例实例
    /// </summary>
    public static ThemeManager Instance
    {
        get
        {
            if (_instance == null)
            {
                lock (_lock)
                {
                    _instance ??= new ThemeManager();
                }
            }
            return _instance;
        }
    }

    /// <summary>
    /// 当前主题模式
    /// </summary>
    public ThemeMode CurrentTheme { get; private set; }

    /// <summary>
    /// 主题变更事件
    /// </summary>
    public event EventHandler<ThemeChangedEventArgs>? ThemeChanged;

    private ThemeManager()
    {
        // 配置文件路径：AppData/Local/CleanTools/theme-config.json
        var appDataPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "CleanTools"
        );
        
        if (!Directory.Exists(appDataPath))
        {
            Directory.CreateDirectory(appDataPath);
        }

        _configFilePath = Path.Combine(appDataPath, ConfigFileName);
        CurrentTheme = ThemeMode.Light; // 默认亮色主题
    }

    /// <summary>
    /// 设置主题
    /// </summary>
    /// <param name="theme">要设置的主题模式</param>
    public void SetTheme(ThemeMode theme)
    {
        if (CurrentTheme == theme)
        {
            return; // 主题相同，无需切换
        }

        var oldTheme = CurrentTheme;
        CurrentTheme = theme;

        // 应用主题到应用程序资源
        ApplyThemeToApplication(theme);

        // 触发主题变更事件
        ThemeChanged?.Invoke(this, new ThemeChangedEventArgs
        {
            OldTheme = oldTheme,
            NewTheme = theme
        });
    }

    /// <summary>
    /// 切换主题（在亮色和暗色之间切换）
    /// </summary>
    public void ToggleTheme()
    {
        var newTheme = CurrentTheme == ThemeMode.Light ? ThemeMode.Dark : ThemeMode.Light;
        SetTheme(newTheme);
    }

    /// <summary>
    /// 从配置文件加载主题偏好
    /// </summary>
    public void LoadThemePreference()
    {
        try
        {
            if (File.Exists(_configFilePath))
            {
                var json = File.ReadAllText(_configFilePath);
                var config = JsonSerializer.Deserialize<ThemeConfig>(json);
                
                if (config != null)
                {
                    SetTheme(config.Theme);
                }
            }
        }
        catch (Exception ex)
        {
            // 加载失败时使用默认主题
            System.Diagnostics.Debug.WriteLine($"Failed to load theme preference: {ex.Message}");
        }
    }

    /// <summary>
    /// 保存主题偏好到配置文件
    /// </summary>
    public void SaveThemePreference()
    {
        try
        {
            var config = new ThemeConfig { Theme = CurrentTheme };
            var json = JsonSerializer.Serialize(config, new JsonSerializerOptions
            {
                WriteIndented = true
            });
            
            File.WriteAllText(_configFilePath, json);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Failed to save theme preference: {ex.Message}");
        }
    }

    /// <summary>
    /// 应用主题到应用程序资源字典
    /// </summary>
    private void ApplyThemeToApplication(ThemeMode theme)
    {
        try
        {
            var app = Application.Current;
            if (app == null) return;

            // 移除旧的主题资源字典
            var oldThemeDict = app.Resources.MergedDictionaries
                .FirstOrDefault(d => d.Source?.OriginalString.Contains("Theme.xaml") == true);
            
            if (oldThemeDict != null)
            {
                app.Resources.MergedDictionaries.Remove(oldThemeDict);
            }

            // 加载新的主题资源字典
            var themeUri = theme == ThemeMode.Light
                ? new Uri("Resources/Themes/LightTheme.xaml", UriKind.Relative)
                : new Uri("Resources/Themes/DarkTheme.xaml", UriKind.Relative);

            var newThemeDict = new ResourceDictionary { Source = themeUri };
            app.Resources.MergedDictionaries.Add(newThemeDict);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Failed to apply theme: {ex.Message}");
        }
    }
}

/// <summary>
/// 主题管理器接口
/// </summary>
public interface IThemeManager
{
    ThemeMode CurrentTheme { get; }
    event EventHandler<ThemeChangedEventArgs>? ThemeChanged;
    
    void SetTheme(ThemeMode theme);
    void ToggleTheme();
    void LoadThemePreference();
    void SaveThemePreference();
}

/// <summary>
/// 主题配置类（用于序列化）
/// </summary>
internal class ThemeConfig
{
    public ThemeMode Theme { get; set; }
}
