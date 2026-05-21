using System.Globalization;
using System.Windows.Data;

namespace CleanTools.UI.Converters;

/// <summary>
/// 文件大小转换器 - 将字节数转换为可读的大小格式
/// </summary>
public class SizeConverter : IValueConverter
{
    private static readonly string[] SizeUnits = { "B", "KB", "MB", "GB", "TB" };

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is not long size)
            return "0 B";

        if (size == 0)
            return "0 B";

        var unitIndex = 0;
        var sizeValue = (double)size;

        while (sizeValue >= 1024 && unitIndex < SizeUnits.Length - 1)
        {
            sizeValue /= 1024;
            unitIndex++;
        }

        return $"{sizeValue:F2} {SizeUnits[unitIndex]}";
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}
