using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CleanTools.UI.Models;

/// <summary>
/// 历史记录分组模型
/// </summary>
public partial class HistoryRecordGroup : ObservableObject
{
    /// <summary>
    /// 分组ID
    /// </summary>
    [ObservableProperty]
    private string _id = string.Empty;

    /// <summary>
    /// 分组标题
    /// </summary>
    [ObservableProperty]
    private string _title = string.Empty;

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
    /// 是否展开
    /// </summary>
    [ObservableProperty]
    private bool _isExpanded;

    /// <summary>
    /// 记录列表
    /// </summary>
    [ObservableProperty]
    private ObservableCollection<HistoryRecordItem> _records = new();

    /// <summary>
    /// 记录数量
    /// </summary>
    public int RecordCount => Records.Count;

    /// <summary>
    /// 清空记录并通知UI更新
    /// </summary>
    public void ClearRecords()
    {
        Records.Clear();
        OnPropertyChanged(nameof(RecordCount));
        OnPropertyChanged(nameof(LatestDate));
    }

    /// <summary>
    /// 最近日期
    /// </summary>
    public string LatestDate => Records.Count > 0 ? Records[0].Time.Split(' ')[0] : "-";

    /// <summary>
    /// 展开/折叠图标路径
    /// </summary>
    public string ExpandIconPath => IsExpanded 
        ? "M7.41,8.58L12,13.17L16.59,8.58L18,10L12,16L6,10L7.41,8.58Z"  // ChevronDown
        : "M8.59,16.58L13.17,12L8.59,7.41L10,6L16,12L10,18L8.59,16.58Z"; // ChevronRight

    /// <summary>
    /// 徽章背景色
    /// </summary>
    public Brush BadgeBackground => new SolidColorBrush(Color.FromArgb(30, GradientStartColor.R, GradientStartColor.G, GradientStartColor.B));

    /// <summary>
    /// 徽章前景色
    /// </summary>
    public Brush BadgeForeground => new SolidColorBrush(GradientStartColor);

    /// <summary>
    /// 切换展开命令
    /// </summary>
    [RelayCommand]
    private void ToggleExpand()
    {
        IsExpanded = !IsExpanded;
    }

    partial void OnIsExpandedChanged(bool value)
    {
        OnPropertyChanged(nameof(ExpandIconPath));
    }

    partial void OnRecordsChanged(ObservableCollection<HistoryRecordItem> value)
    {
        OnPropertyChanged(nameof(RecordCount));
        OnPropertyChanged(nameof(LatestDate));
    }

    partial void OnGradientStartColorChanged(Color value)
    {
        OnPropertyChanged(nameof(BadgeBackground));
        OnPropertyChanged(nameof(BadgeForeground));
    }
}

/// <summary>
/// 历史记录项模型
/// </summary>
public partial class HistoryRecordItem : ObservableObject
{
    /// <summary>
    /// 时间
    /// </summary>
    [ObservableProperty]
    private string _time = string.Empty;

    /// <summary>
    /// 操作
    /// </summary>
    [ObservableProperty]
    private string _action = string.Empty;

    /// <summary>
    /// 详情
    /// </summary>
    [ObservableProperty]
    private string _details = string.Empty;

    /// <summary>
    /// 状态：success, warning, error
    /// </summary>
    [ObservableProperty]
    private string _status = "success";

    /// <summary>
    /// 状态文本
    /// </summary>
    public string StatusText => Status switch
    {
        "success" => "成功",
        "warning" => "警告",
        "error" => "失败",
        _ => "未知"
    };

    /// <summary>
    /// 状态背景色
    /// </summary>
    public Brush StatusBackground => Status switch
    {
        "success" => new SolidColorBrush(Color.FromArgb(30, 34, 197, 94)),
        "warning" => new SolidColorBrush(Color.FromArgb(30, 234, 179, 8)),
        "error" => new SolidColorBrush(Color.FromArgb(30, 239, 68, 68)),
        _ => new SolidColorBrush(Color.FromArgb(30, 156, 163, 175))
    };

    /// <summary>
    /// 状态前景色
    /// </summary>
    public Brush StatusForeground => Status switch
    {
        "success" => new SolidColorBrush(Color.FromRgb(22, 163, 74)),
        "warning" => new SolidColorBrush(Color.FromRgb(202, 138, 4)),
        "error" => new SolidColorBrush(Color.FromRgb(220, 38, 38)),
        _ => new SolidColorBrush(Color.FromRgb(107, 114, 128))
    };

    /// <summary>
    /// 状态边框色
    /// </summary>
    public Brush StatusBorder => Status switch
    {
        "success" => new SolidColorBrush(Color.FromArgb(80, 34, 197, 94)),
        "warning" => new SolidColorBrush(Color.FromArgb(80, 234, 179, 8)),
        "error" => new SolidColorBrush(Color.FromArgb(80, 239, 68, 68)),
        _ => new SolidColorBrush(Color.FromArgb(80, 156, 163, 175))
    };

    partial void OnStatusChanged(string value)
    {
        OnPropertyChanged(nameof(StatusText));
        OnPropertyChanged(nameof(StatusBackground));
        OnPropertyChanged(nameof(StatusForeground));
        OnPropertyChanged(nameof(StatusBorder));
    }
}
