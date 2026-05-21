namespace CleanTools.Core.Services.FileType.Models;

/// <summary>
/// 文件类型信息
/// </summary>
public class FileTypeInfo
{
    public string Extension { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string? SubCategory { get; set; }
    public string DisplayName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Icon { get; set; }
    public string IconType { get; set; } = "emoji";
    public string RiskLevel { get; set; } = "Low";
    public int DeletionPriority { get; set; } = 50;
    public bool IsCommon { get; set; }
    public bool IsSystemFile { get; set; }
    public bool IsTempFile { get; set; }
    public bool IsBackupFile { get; set; }
}
