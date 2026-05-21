using CleanTools.SDK.Models;

namespace CleanTools.Plugins.DuplicateFinder.Analytics;

/// <summary>
/// 重复文件组（内容完全相同的文件集合）
/// </summary>
public class DuplicateGroup
{
    public string Hash { get; set; } = string.Empty;
    public List<CleanItem> Items { get; set; } = new();
    public long FileSize { get; set; }

    /// <summary>浪费的空间 = (文件数 - 1) * 文件大小</summary>
    public long WastedSpace => Items.Count > 1 ? (Items.Count - 1) * FileSize : 0;

    public int DuplicateCount => Items.Count;
    public bool HasDuplicates => Items.Count > 1;
}
