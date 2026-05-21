using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace CleanTools.UI.Converters;

/// <summary>
/// 进度百分比转换为宽度
/// </summary>
public class ProgressToWidthConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is int progress && progress >= 0 && progress <= 100)
        {
            // 假设父容器宽度为 100%，这里返回百分比字符串
            // 实际宽度由 WPF 绑定系统根据父容器计算
            return $"{progress}*";
        }
        return "0*";
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}
