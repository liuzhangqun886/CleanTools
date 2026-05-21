using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace CleanTools.UI.Converters;

/// <summary>
/// 字符串转颜色转换器 - 将十六进制颜色字符串转换为 Brush
/// </summary>
public class StringToColorConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is not string colorString)
            return new SolidColorBrush(Colors.Gray);

        try
        {
            var color = (Color)ColorConverter.ConvertFromString(colorString);
            return new SolidColorBrush(color);
        }
        catch
        {
            return new SolidColorBrush(Colors.Gray);
        }
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}
