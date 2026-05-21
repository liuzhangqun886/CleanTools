using System;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace CleanTools.UI.Converters;

/// <summary>
/// 将颜色索引转换为渐变画刷
/// </summary>
public class ColorIndexToGradientConverter : IValueConverter
{
    // 亮色模式的渐变色（饱和度高）
    private static readonly (Color Start, Color End)[] LightGradientColors = new[]
    {
        (Color.FromRgb(0x3B, 0x82, 0xF6), Color.FromRgb(0x25, 0x63, 0xEB)), // 蓝色
        (Color.FromRgb(0x22, 0xC5, 0x5E), Color.FromRgb(0x16, 0xA3, 0x4A)), // 绿色
        (Color.FromRgb(0xF9, 0x73, 0x16), Color.FromRgb(0xEA, 0x58, 0x0C)), // 橙色
        (Color.FromRgb(0xEF, 0x44, 0x44), Color.FromRgb(0xDC, 0x26, 0x26)), // 红色
        (Color.FromRgb(0xA8, 0x55, 0xF7), Color.FromRgb(0x93, 0x33, 0xEA)), // 紫色
        (Color.FromRgb(0x06, 0xB6, 0xD4), Color.FromRgb(0x08, 0x91, 0xB2)), // 青色
        (Color.FromRgb(0xEC, 0x48, 0x99), Color.FromRgb(0xDB, 0x27, 0x77)), // 粉色
    };
    
    // 暗色模式的渐变色（饱和度低，更柔和）
    private static readonly (Color Start, Color End)[] DarkGradientColors = new[]
    {
        (Color.FromRgb(0x25, 0x63, 0xEB), Color.FromRgb(0x1E, 0x40, 0xAF)), // 深蓝色
        (Color.FromRgb(0x16, 0xA3, 0x4A), Color.FromRgb(0x15, 0x80, 0x3D)), // 深绿色
        (Color.FromRgb(0xEA, 0x58, 0x0C), Color.FromRgb(0xC2, 0x41, 0x0C)), // 深橙色
        (Color.FromRgb(0xDC, 0x26, 0x26), Color.FromRgb(0x99, 0x1B, 0x1B)), // 深红色
        (Color.FromRgb(0x93, 0x33, 0xEA), Color.FromRgb(0x6B, 0x21, 0xA8)), // 深紫色
        (Color.FromRgb(0x08, 0x91, 0xB2), Color.FromRgb(0x15, 0x5E, 0x75)), // 深青色
        (Color.FromRgb(0xDB, 0x27, 0x77), Color.FromRgb(0x9F, 0x12, 0x39)), // 深粉色
    };

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is int index)
        {
            // 检测当前主题（通过检查 PrimaryBackgroundBrush 的颜色来判断）
            var isDarkTheme = false;
            try
            {
                if (System.Windows.Application.Current?.Resources["PrimaryBackgroundBrush"] is SolidColorBrush bgBrush)
                {
                    // 如果背景色的亮度低于 128，认为是暗色主题
                    var color = bgBrush.Color;
                    var brightness = (color.R + color.G + color.B) / 3;
                    isDarkTheme = brightness < 128;
                }
            }
            catch
            {
                // 如果检测失败，默认使用亮色主题
            }
            
            var colors = isDarkTheme ? DarkGradientColors : LightGradientColors;
            var colorPair = colors[index % colors.Length];
            var brush = new LinearGradientBrush
            {
                StartPoint = new System.Windows.Point(0, 0),
                EndPoint = new System.Windows.Point(1, 1)
            };
            brush.GradientStops.Add(new GradientStop(colorPair.Start, 0));
            brush.GradientStops.Add(new GradientStop(colorPair.End, 1));
            return brush;
        }
        return Brushes.Gray;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}

/// <summary>
/// 将颜色索引转换为颜色（用于阴影等）
/// </summary>
public class ColorIndexToColorConverter : IValueConverter
{
    private static readonly Color[] LightColors = new[]
    {
        Color.FromRgb(0x3B, 0x82, 0xF6), // 蓝色
        Color.FromRgb(0x22, 0xC5, 0x5E), // 绿色
        Color.FromRgb(0xF9, 0x73, 0x16), // 橙色
        Color.FromRgb(0xEF, 0x44, 0x44), // 红色
        Color.FromRgb(0xA8, 0x55, 0xF7), // 紫色
        Color.FromRgb(0x06, 0xB6, 0xD4), // 青色
        Color.FromRgb(0xEC, 0x48, 0x99), // 粉色
    };
    
    private static readonly Color[] DarkColors = new[]
    {
        Color.FromRgb(0x25, 0x63, 0xEB), // 深蓝色
        Color.FromRgb(0x16, 0xA3, 0x4A), // 深绿色
        Color.FromRgb(0xEA, 0x58, 0x0C), // 深橙色
        Color.FromRgb(0xDC, 0x26, 0x26), // 深红色
        Color.FromRgb(0x93, 0x33, 0xEA), // 深紫色
        Color.FromRgb(0x08, 0x91, 0xB2), // 深青色
        Color.FromRgb(0xDB, 0x27, 0x77), // 深粉色
    };

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is int index)
        {
            // 检测当前主题
            var isDarkTheme = false;
            try
            {
                if (System.Windows.Application.Current?.Resources["PrimaryBackgroundBrush"] is SolidColorBrush bgBrush)
                {
                    var color = bgBrush.Color;
                    var brightness = (color.R + color.G + color.B) / 3;
                    isDarkTheme = brightness < 128;
                }
            }
            catch
            {
                // 默认使用亮色主题
            }
            
            var colors = isDarkTheme ? DarkColors : LightColors;
            return colors[index % colors.Length];
        }
        return System.Windows.Media.Colors.Gray;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}
