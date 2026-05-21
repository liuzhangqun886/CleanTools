namespace CleanTools.UI.Models;

/// <summary>
/// 自定义扫描配置数据（用于JSON序列化）
/// </summary>
public class CustomScanConfigData
{
    public string ConfigName { get; set; } = "自定义扫描";
    public List<string> ScanPaths { get; set; } = new();
    public List<string> FilePatterns { get; set; } = new();
    public bool IncludeSubdirectories { get; set; } = true;
    public int? MinFileAgeDays { get; set; }
    public int? MaxFileAgeDays { get; set; }
    public double? MinFileSizeMB { get; set; }
    public double? MaxFileSizeMB { get; set; }
    public bool IsConfigured => ScanPaths.Any();
}
