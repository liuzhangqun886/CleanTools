using System.Windows;
using System.Windows.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CleanTools.UI.Models;

/// <summary>
/// 数据库表信息模型
/// </summary>
public partial class DatabaseTableInfo : ObservableObject
{
    /// <summary>
    /// 表名（英文）
    /// </summary>
    [ObservableProperty]
    private string _name = string.Empty;

    /// <summary>
    /// 显示名称（中文）
    /// </summary>
    [ObservableProperty]
    private string _displayName = string.Empty;

    /// <summary>
    /// 描述
    /// </summary>
    [ObservableProperty]
    private string _description = string.Empty;

    /// <summary>
    /// 图标类型（MaterialDesign PackIconKind）
    /// </summary>
    [ObservableProperty]
    private string _iconKind = "Database";
    
    /// <summary>
    /// 图标颜色
    /// </summary>
    [ObservableProperty]
    private string _iconColor = "#2196F3";

    /// <summary>
    /// SVG 图标路径
    /// </summary>
    [ObservableProperty]
    private string _iconPath = "M12,3C7.58,3 4,4.79 4,7C4,9.21 7.58,11 12,11C16.42,11 20,9.21 20,7C20,4.79 16.42,3 12,3M4,9V12C4,14.21 7.58,16 12,16C16.42,16 20,14.21 20,12V9C20,11.21 16.42,13 12,13C7.58,13 4,11.21 4,9M4,14V17C4,19.21 7.58,21 12,21C16.42,21 20,19.21 20,17V14C20,16.21 16.42,18 12,18C7.58,18 4,16.21 4,14Z";

    /// <summary>
    /// 渐变起始颜色
    /// </summary>
    [ObservableProperty]
    private Color _gradientStartColor = Color.FromRgb(59, 130, 246);

    /// <summary>
    /// 渐变结束颜色
    /// </summary>
    [ObservableProperty]
    private Color _gradientEndColor = Color.FromRgb(37, 99, 235);

    /// <summary>
    /// 记录数量
    /// </summary>
    [ObservableProperty]
    private int _recordCount;

    /// <summary>
    /// 使用率百分比
    /// </summary>
    [ObservableProperty]
    private int _usagePercent = 50;

    /// <summary>
    /// 使用率进度条宽度（用于绑定）
    /// </summary>
    public double UsageBarWidth => UsagePercent * 2.0; // 假设最大宽度200

    /// <summary>
    /// 趋势：up, down, stable
    /// </summary>
    [ObservableProperty]
    private string _trend = "stable";

    /// <summary>
    /// 趋势图标路径
    /// </summary>
    public string TrendIconPath => Trend switch
    {
        "up" => "M16,6L18.29,8.29L13.41,13.17L9.41,9.17L2,16.59L3.41,18L9.41,12L13.41,16L19.71,9.71L22,12V6H16Z",
        "down" => "M16,18L18.29,15.71L13.41,10.83L9.41,14.83L2,7.41L3.41,6L9.41,12L13.41,8L19.71,14.29L22,12V18H16Z",
        _ => "M22,12L18,8V11H3V13H18V16L22,12Z"
    };

    /// <summary>
    /// 徽章背景色
    /// </summary>
    public Brush BadgeBackground => new SolidColorBrush(Color.FromArgb(30, GradientStartColor.R, GradientStartColor.G, GradientStartColor.B));

    /// <summary>
    /// 徽章前景色
    /// </summary>
    public Brush BadgeForeground => new SolidColorBrush(GradientStartColor);

    /// <summary>
    /// 优先级（P0最高）
    /// </summary>
    [ObservableProperty]
    private string _priority = "P0";

    /// <summary>
    /// 是否启用
    /// </summary>
    [ObservableProperty]
    private bool _isEnabled = true;

    /// <summary>
    /// 最后更新时间
    /// </summary>
    [ObservableProperty]
    private string _lastUpdate = "刚刚";

    /// <summary>
    /// 管理命令
    /// </summary>
    public IRelayCommand? ManageCommand { get; set; }

    partial void OnUsagePercentChanged(int value)
    {
        OnPropertyChanged(nameof(UsageBarWidth));
    }

    partial void OnTrendChanged(string value)
    {
        OnPropertyChanged(nameof(TrendIconPath));
    }

    partial void OnGradientStartColorChanged(Color value)
    {
        OnPropertyChanged(nameof(BadgeBackground));
        OnPropertyChanged(nameof(BadgeForeground));
    }
}
