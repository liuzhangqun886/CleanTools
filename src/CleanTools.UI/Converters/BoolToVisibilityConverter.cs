using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace CleanTools.UI.Converters;

/// <summary>
/// 布尔值到可见性转换器
/// </summary>
public class BoolToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is not bool boolValue)
            return Visibility.Collapsed;

        // 如果参数是 "Inverse"，则反转逻辑
        var inverse = parameter?.ToString() == "Inverse";

        if (inverse)
            boolValue = !boolValue;

        return boolValue ? Visibility.Visible : Visibility.Collapsed;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is not Visibility visibility)
            return false;

        var inverse = parameter?.ToString() == "Inverse";
        var result = visibility == Visibility.Visible;

        return inverse ? !result : result;
    }
}
