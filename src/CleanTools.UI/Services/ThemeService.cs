using MaterialDesignThemes.Wpf;
using MaterialDesignColors.ColorManipulation;

namespace CleanTools.UI.Services;

/// <summary>
/// 主题服务 - 负责主题切换
/// </summary>
public class ThemeService : IThemeService
{
    private readonly PaletteHelper _paletteHelper;

    public ThemeService()
    {
        _paletteHelper = new PaletteHelper();
    }

    /// <summary>
    /// 设置主题（亮色/暗色）
    /// </summary>
    public void SetTheme(bool isDark)
    {
        var theme = _paletteHelper.GetTheme();
        theme.SetBaseTheme(isDark ? BaseTheme.Dark : BaseTheme.Light);
        _paletteHelper.SetTheme(theme);
    }

    /// <summary>
    /// 设置主色调
    /// </summary>
    public void SetPrimaryColor(System.Windows.Media.Color color)
    {
        var theme = _paletteHelper.GetTheme();
        theme.SetPrimaryColor(color);
        _paletteHelper.SetTheme(theme);
    }

    /// <summary>
    /// 设置强调色
    /// </summary>
    public void SetAccentColor(System.Windows.Media.Color color)
    {
        var theme = _paletteHelper.GetTheme();
        theme.SetSecondaryColor(color);
        _paletteHelper.SetTheme(theme);
    }

    /// <summary>
    /// 获取当前是否为暗色主题
    /// </summary>
    public bool IsDarkTheme()
    {
        var theme = _paletteHelper.GetTheme();
        return theme.GetBaseTheme() == BaseTheme.Dark;
    }
}

/// <summary>
/// 主题服务接口
/// </summary>
public interface IThemeService
{
    void SetTheme(bool isDark);
    void SetPrimaryColor(System.Windows.Media.Color color);
    void SetAccentColor(System.Windows.Media.Color color);
    bool IsDarkTheme();
}
