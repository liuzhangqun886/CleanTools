using CleanTools.SDK.Enums;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace CleanTools.UI.Converters;

/// <summary>
/// 风险级别到背景颜色转换器（用于徽章背景）
/// 使用项目统一的颜色方案，带透明度：
/// - 安全/低风险: #10B98115 (绿色 15% 透明度)
/// - 注意/中风险: #F59E0B15 (橙色 15% 透明度)
/// - 危险/高风险: #EF444415 (红色 15% 透明度)
/// - 极高风险: #B91C1C15 (深红色 15% 透明度)
/// </summary>
public class RiskLevelToBackgroundConverter : IValueConverter
{
    // 静态颜色定义，避免重复创建
    private static readonly SolidColorBrush LowRiskBgBrush = new(Color.FromArgb(0x15, 0x10, 0xB9, 0x81));
    private static readonly SolidColorBrush MediumRiskBgBrush = new(Color.FromArgb(0x15, 0xF5, 0x9E, 0x0B));
    private static readonly SolidColorBrush HighRiskBgBrush = new(Color.FromArgb(0x15, 0xEF, 0x44, 0x44));
    private static readonly SolidColorBrush CriticalRiskBgBrush = new(Color.FromArgb(0x15, 0xB9, 0x1C, 0x1C));

    static RiskLevelToBackgroundConverter()
    {
        // 冻结画刷以提高性能
        LowRiskBgBrush.Freeze();
        MediumRiskBgBrush.Freeze();
        HighRiskBgBrush.Freeze();
        CriticalRiskBgBrush.Freeze();
    }

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is not RiskLevel riskLevel)
            return Brushes.Transparent;

        return riskLevel switch
        {
            RiskLevel.Low => LowRiskBgBrush,
            RiskLevel.Medium => MediumRiskBgBrush,
            RiskLevel.High => HighRiskBgBrush,
            RiskLevel.Critical => CriticalRiskBgBrush,
            _ => Brushes.Transparent
        };
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}
