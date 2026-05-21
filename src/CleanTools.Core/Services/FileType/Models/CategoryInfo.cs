namespace CleanTools.Core.Services.FileType.Models;

/// <summary>
/// 分类信息
/// </summary>
public class CategoryInfo
{
    public string Name { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string? Icon { get; set; }
    public string? Description { get; set; }
    public int SortOrder { get; set; }
}
