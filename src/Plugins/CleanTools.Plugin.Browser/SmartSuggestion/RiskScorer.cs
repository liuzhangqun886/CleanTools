using CleanTools.SDK.Models;
using Microsoft.Extensions.Logging;

namespace CleanTools.Plugins.Browser.SmartSuggestion;

/// <summary>
/// 风险评分器实现
/// </summary>
public class RiskScorer : IRiskScorer
{
    private readonly ILogger<RiskScorer>? _logger;

    /// <summary>
    /// 文件类型风险映射
    /// </summary>
    private static readonly Dictionary<string, double> FileTypeRisks = new(StringComparer.OrdinalIgnoreCase)
    {
        // 低风险 (0.1 - 0.2)
        ["cache"] = 0.1,
        ["gpucache"] = 0.1,
        ["code_cache"] = 0.1,
        ["media_cache"] = 0.1,
        ["shader_cache"] = 0.1,
        ["cache2"] = 0.1,
        
        // 中低风险 (0.2 - 0.4)
        ["cookies"] = 0.3,
        ["session"] = 0.35,
        ["extension_cache"] = 0.25,
        ["crash_reports"] = 0.2,
        ["service_worker"] = 0.25,
        
        // 中等风险 (0.4 - 0.6)
        ["history"] = 0.5,
        ["download_history"] = 0.45,
        ["form_data"] = 0.55,
        ["indexeddb"] = 0.5,
        ["websql"] = 0.5,
        ["localstorage"] = 0.45,
        
        // 高风险 (0.7 - 1.0)
        ["passwords"] = 0.9,
        ["autofill"] = 0.85,
        ["bookmarks"] = 0.95,
        ["extensions"] = 0.8,
        ["login_data"] = 0.95
    };

    /// <summary>
    /// 风险原因描述
    /// </summary>
    private static readonly Dictionary<string, string> RiskReasons = new(StringComparer.OrdinalIgnoreCase)
    {
        ["cache"] = "缓存文件，清理后浏览器会自动重建",
        ["cookies"] = "Cookie 数据，清理后需要重新登录网站",
        ["history"] = "浏览历史记录，清理后无法恢复",
        ["passwords"] = "保存的密码，清理后需要重新输入",
        ["bookmarks"] = "书签数据，清理后无法恢复",
        ["session"] = "会话数据，清理后需要重新打开标签页",
        ["form_data"] = "表单自动填充数据，清理后需要重新输入",
        ["download_history"] = "下载记录，清理后无法查看下载历史",
        ["extension_cache"] = "扩展缓存，清理后扩展会自动重建",
        ["crash_reports"] = "崩溃报告，清理不影响正常使用"
    };

    public RiskScorer(ILogger<RiskScorer>? logger = null)
    {
        _logger = logger;
    }

    public RiskScore CalculateRiskScore(CleanItem item)
    {
        var factors = new RiskFactors
        {
            FileType = GetFileTypeRisk(ExtractItemType(item)),
            FileAge = GetFileAgeRisk(GetLastModified(item)),
            FileSize = GetFileSizeRisk(item.Size),
            AccessFrequency = 0.3 // 默认中等访问频率
        };

        var score = factors.CalculateWeightedScore();
        
        // 确保分数在有效范围内
        score = Math.Clamp(score, 0.0, 1.0);

        var itemType = ExtractItemType(item);
        var reason = GetRiskReason(itemType, score);

        _logger?.LogDebug("计算风险评分: {Item} = {Score:F2} ({Level})", 
            item.Name, score, score < 0.3 ? "Low" : score < 0.7 ? "Medium" : "High");

        return new RiskScore
        {
            Value = score,
            Reason = reason,
            Factors = factors
        };
    }

    public double GetFileTypeRisk(string itemType)
    {
        if (string.IsNullOrEmpty(itemType))
            return 0.3; // 默认中等风险

        // 尝试精确匹配
        if (FileTypeRisks.TryGetValue(itemType, out var risk))
            return risk;

        // 尝试部分匹配
        foreach (var (key, value) in FileTypeRisks)
        {
            if (itemType.Contains(key, StringComparison.OrdinalIgnoreCase))
                return value;
        }

        return 0.3; // 默认中等风险
    }

    public double GetFileAgeRisk(DateTime lastModified)
    {
        var age = DateTime.Now - lastModified;

        return age.TotalDays switch
        {
            > 90 => 0.1,   // 超过90天，非常低风险
            > 30 => 0.2,   // 30-90天，低风险
            > 7 => 0.4,    // 7-30天，中低风险
            > 1 => 0.6,    // 1-7天，中等风险
            _ => 0.8       // 1天内，较高风险（可能正在使用）
        };
    }

    public double GetFileSizeRisk(long sizeInBytes)
    {
        const long MB = 1024 * 1024;

        return sizeInBytes switch
        {
            > 100 * MB => 0.1,  // 大于100MB，低风险（清理价值高）
            > 10 * MB => 0.2,   // 10-100MB，低风险
            > 1 * MB => 0.3,    // 1-10MB，中低风险
            > 100 * 1024 => 0.4, // 100KB-1MB，中等风险
            _ => 0.5            // 小于100KB，中等风险（可能是配置文件）
        };
    }

    /// <summary>
    /// 从清理项中提取类型标识
    /// </summary>
    private string ExtractItemType(CleanItem item)
    {
        // 从 Category 中提取类型
        var category = item.Category?.ToLowerInvariant() ?? "";
        
        foreach (var key in FileTypeRisks.Keys)
        {
            if (category.Contains(key, StringComparison.OrdinalIgnoreCase))
                return key;
        }

        // 从文件路径中提取
        var path = item.Path?.ToLowerInvariant() ?? "";
        foreach (var key in FileTypeRisks.Keys)
        {
            if (path.Contains(key, StringComparison.OrdinalIgnoreCase))
                return key;
        }

        return "unknown";
    }

    /// <summary>
    /// 获取文件最后修改时间
    /// </summary>
    private DateTime GetLastModified(CleanItem item)
    {
        try
        {
            if (!string.IsNullOrEmpty(item.Path) && File.Exists(item.Path))
            {
                return File.GetLastWriteTime(item.Path);
            }
        }
        catch
        {
            // 忽略文件访问错误
        }

        return DateTime.Now.AddDays(-7); // 默认7天前
    }

    /// <summary>
    /// 获取风险原因描述
    /// </summary>
    private string GetRiskReason(string itemType, double score)
    {
        if (RiskReasons.TryGetValue(itemType, out var reason))
            return reason;

        return score switch
        {
            < 0.3 => "低风险项，可安全清理",
            < 0.7 => "中等风险，清理前请确认",
            _ => "高风险项，可能影响用户数据"
        };
    }
}
