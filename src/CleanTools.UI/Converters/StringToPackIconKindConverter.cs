using System;
using System.Globalization;
using System.Windows.Data;
using MaterialDesignThemes.Wpf;

namespace CleanTools.UI.Converters
{
    /// <summary>
    /// 将字符串转换为 PackIconKind 的转换器
    /// </summary>
    public class StringToPackIconKindConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is string iconName && Enum.TryParse<PackIconKind>(iconName, out var kind))
            {
                return kind;
            }
            return PackIconKind.Help; // 默认图标
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is PackIconKind kind)
            {
                return kind.ToString();
            }
            return string.Empty;
        }
    }
}
