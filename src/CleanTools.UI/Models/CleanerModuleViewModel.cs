using System;
using System.Windows.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CleanTools.SDK.Models;

namespace CleanTools.UI.Models;

/// <summary>
/// 清理模块视图模型（基于插件系统）
/// </summary>
public partial class CleanerModuleViewModel : ObservableObject
{
    // 预定义的卡片颜色（柔和的颜色）
    private static readonly string[] CardColors = new[]
    {
        "#3B82F6", // 蓝色
        "#22C55E", // 绿色
        "#F59E0B", // 橙色
        "#EF4444", // 红色
        "#8B5CF6", // 紫色
        "#EC4899", // 粉色
        "#06B6D4", // 青色
        "#10B981", // 翠绿
    };
    
    private static int _colorIndex = 0;
    
    public string ModuleId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string Icon { get; set; } = string.Empty;
    
    /// <summary>
    /// 卡片主颜色
    /// </summary>
    public SolidColorBrush CardColorBrush { get; set; }
    
    /// <summary>
    /// 卡片背景颜色（带透明度）
    /// </summary>
    public SolidColorBrush CardBackgroundBrush { get; set; }
    
    /// <summary>
    /// 卡片边框颜色（带透明度）
    /// </summary>
    public SolidColorBrush CardBorderBrush { get; set; }

    [ObservableProperty]
    private bool _isSelected;

    public PluginInfo PluginInfo { get; set; }

    public CleanerModuleViewModel(PluginInfo pluginInfo, bool isSelected = true)
    {
        PluginInfo = pluginInfo ?? throw new ArgumentNullException(nameof(pluginInfo));
        ModuleId = pluginInfo.Id;
        Name = pluginInfo.Name;
        Description = pluginInfo.Description;
        Category = pluginInfo.Category;
        Icon = pluginInfo.Icon;
        _isSelected = isSelected;
        
        // 分配颜色（循环使用）
        var colorHex = CardColors[_colorIndex % CardColors.Length];
        var color = (Color)ColorConverter.ConvertFromString(colorHex);
        
        CardColorBrush = new SolidColorBrush(color);
        CardBackgroundBrush = new SolidColorBrush(Color.FromArgb(24, color.R, color.G, color.B)); // 约10%透明度
        CardBorderBrush = new SolidColorBrush(Color.FromArgb(80, color.R, color.G, color.B)); // 约30%透明度
        
        _colorIndex++;
    }
}
