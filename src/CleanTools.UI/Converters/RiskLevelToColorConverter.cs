using CleanTools.SDK.Enums;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace CleanTools.UI.Converters;

/// <summary>
/// 风险级别到颜色转换器
/// 使用项目统一的颜色方案：
/// - 安全/低风险: #10B981 (绿色)
/// - 注意/中风险: #F59E0B (橙色)
/// - 危险/高风险: #EF4444 (红色)
/// - 极高风险: #B91C1C (深红色)
/// </summary>
public class RiskLevelToColorConverter : IValueConverter
{
    // 静态颜色定义，避免重复创建
    private static readonly SolidColorBrush LowRiskBrush = new(Color.FromRgb(0x10, 0xB9, 0x81));      // #10B981 绿色
    private static readonly SolidColorBrush MediumRiskBrush = new(Color.FromRgb(0xF5, 0x9E, 0x0B));   // #F59E0B 橙色
    private static readonly SolidColorBrush HighRiskBrush = new(Color.FromRgb(0xEF, 0x44, 0x44));     // #EF4444 红色
    private static readonly SolidColorBrush CriticalRiskBrush = new(Color.FromRgb(0xB9, 0x1C, 0x1C)); // #B91C1C 深红色

    static RiskLevelToColorConverter()
    {
        // 冻结画刷以提高性能
        LowRiskBrush.Freeze();
        MediumRiskBrush.Freeze();
        HighRiskBrush.Freeze();
        CriticalRiskBrush.Freeze();
    }

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is not RiskLevel riskLevel)
            return Brushes.Gray;

        return riskLevel switch
        {
            RiskLevel.Low => LowRiskBrush,
            RiskLevel.Medium => MediumRiskBrush,
            RiskLevel.High => HighRiskBrush,
            RiskLevel.Critical => CriticalRiskBrush,
            _ => Brushes.Gray
        };
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}
