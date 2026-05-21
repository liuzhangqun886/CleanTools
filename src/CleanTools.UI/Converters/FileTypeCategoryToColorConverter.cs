using System;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace CleanTools.UI.Converters;

/// <summary>
/// 根据文件类型分类（来自文件类型数据库）返回颜色。
/// </summary>
public class FileTypeCategoryToColorConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not string category || string.IsNullOrWhiteSpace(category))
        {
            return Brushes.Gray;
        }

        category = category.Trim();
        
        // 文件夹标识
        if (category == "文件夹")
        {
            return new SolidColorBrush(Color.FromRgb(96, 125, 139)); // 蓝灰色
        }
        
        // 数据库无数据标识
        if (category == "NoDB")
        {
            return new SolidColorBrush(Color.FromRgb(255, 152, 0)); // 醒目橙色
        }
        
        var lower = category.ToLowerInvariant();

        // 使用 Contains 兼容"文档/办公文档"等各种命名
        if (category.Contains("文档", StringComparison.OrdinalIgnoreCase))
        {
            return new SolidColorBrush(Color.FromRgb(25, 118, 210)); // 深蓝色
        }

        if (category.Contains("图片", StringComparison.OrdinalIgnoreCase))
        {
            return new SolidColorBrush(Color.FromRgb(255, 111, 0)); // 深橙色
        }

        if (category.Contains("视频", StringComparison.OrdinalIgnoreCase))
        {
            return new SolidColorBrush(Color.FromRgb(142, 36, 170)); // 深紫色
        }

        if (category.Contains("音乐", StringComparison.OrdinalIgnoreCase) ||
            category.Contains("音频", StringComparison.OrdinalIgnoreCase))
        {
            return new SolidColorBrush(Color.FromRgb(0, 137, 123)); // 深青绿色
        }

        if (category.Contains("应用", StringComparison.OrdinalIgnoreCase) ||
            category.Contains("程序", StringComparison.OrdinalIgnoreCase) ||
            category.Contains("安装", StringComparison.OrdinalIgnoreCase))
        {
            return new SolidColorBrush(Color.FromRgb(48, 63, 159)); // 深靛青
        }

        if (category.Contains("日志", StringComparison.OrdinalIgnoreCase))
        {
            return new SolidColorBrush(Color.FromRgb(161, 136, 127)); // 深棕色
        }

        if (category.Contains("缓存", StringComparison.OrdinalIgnoreCase) ||
            category.Contains("临时", StringComparison.OrdinalIgnoreCase) ||
            lower.Contains("temp"))
        {
            return new SolidColorBrush(Color.FromRgb(97, 97, 97)); // 深灰色
        }

        if (category.Contains("虚拟", StringComparison.OrdinalIgnoreCase))
        {
            return new SolidColorBrush(Color.FromRgb(194, 24, 91)); // 深粉色
        }

        if (category.Contains("备份", StringComparison.OrdinalIgnoreCase))
        {
            return new SolidColorBrush(Color.FromRgb(0, 151, 167)); // 深青色
        }

        if (category.Contains("其他", StringComparison.OrdinalIgnoreCase))
        {
            return new SolidColorBrush(Color.FromRgb(117, 117, 117)); // 深灰
        }

        // 默认深灰色，更明显
        return new SolidColorBrush(Color.FromRgb(117, 117, 117));
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}
