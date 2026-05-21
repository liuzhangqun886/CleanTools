using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace CleanTools.UI.Converters;

/// <summary>
/// 布尔值到可见性反向转换器
/// </summary>
public class BoolToVisibilityInverseConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is not bool boolValue)
            return Visibility.Collapsed;

        // 反转逻辑: true => Collapsed, false => Visible
        return boolValue ? Visibility.Collapsed : Visibility.Visible;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is not Visibility visibility)
            return false;

        // 反转逻辑: Visible => false, Collapsed => true
        return visibility != Visibility.Visible;
    }
}