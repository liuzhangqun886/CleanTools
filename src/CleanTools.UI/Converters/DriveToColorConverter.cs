using System;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace CleanTools.UI.Converters;

/// <summary>
/// 根据盘符返回区分用的颜色（用于保持整体干净，只做细节标记）。
/// </summary>
public class DriveToColorConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var root = value as string;
        if (string.IsNullOrWhiteSpace(root))
        {
            return Brushes.Transparent;
        }

        var letter = char.ToUpperInvariant(root[0]);

        return letter switch
        {
            'C' => new SolidColorBrush(Color.FromRgb(13, 71, 161)),   // 深蓝色 - 系统盘
            'D' => new SolidColorBrush(Color.FromRgb(27, 94, 32)),    // 深绿色 - 数据盘
            'E' => new SolidColorBrush(Color.FromRgb(245, 124, 0)),   // 深橙色
            'F' => new SolidColorBrush(Color.FromRgb(106, 27, 154)),  // 深紫色
            'G' => new SolidColorBrush(Color.FromRgb(0, 96, 100)),    // 深青色
            'H' => new SolidColorBrush(Color.FromRgb(183, 28, 28)),   // 深红色
            _   => new SolidColorBrush(Color.FromRgb(66, 66, 66))     // 深灰色
        };
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}
