using CleanTools.SDK.Models;

namespace CleanTools.Plugins.Browser.Analytics;

/// <summary>
/// 重复文件组
/// </summary>
public class DuplicateGroup
{
    /// <summary>
    /// 文件哈希值
    /// </summary>
    public string Hash { get; set; } = string.Empty;

    /// <summary>
    /// 重复的清理项列表
    /// </summary>
    public List<CleanItem> Items { get; set; } = new();

    /// <summary>
    /// 单个文件大小
    /// </summary>
    public long FileSize { get; set; }

    /// <summary>
    /// 浪费的空间 = (文件数 - 1) * 文件大小
    /// </summary>
    public long WastedSpace => Items.Count > 1 ? (Items.Count - 1) * FileSize : 0;

    /// <summary>
    /// 重复文件数量
    /// </summary>
    public int DuplicateCount => Items.Count;

    /// <summary>
    /// 是否有重复
    /// </summary>
    public bool HasDuplicates => Items.Count > 1;
}
