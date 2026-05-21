using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace CleanTools.UI.Converters;

/// <summary>
/// 空值到可见性转换器 - null 或空字符串返回 Collapsed，否则返回 Visible
/// </summary>
public class NullToVisibilityConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value == null)
            return Visibility.Collapsed;
            
        if (value is string str && string.IsNullOrEmpty(str))
            return Visibility.Collapsed;
            
        return Visibility.Visible;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}
