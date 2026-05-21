namespace CleanTools.SDK.Models;

/// <summary>
/// 删除选项
/// </summary>
public class DeleteOptions
{
    /// <summary>
    /// 是否移到回收站（默认 true）
    /// </summary>
    public bool MoveToRecycleBin { get; set; } = true;

    /// <summary>
    /// 是否跳过锁定的文件（默认 true）
    /// </summary>
    public bool SkipLockedFiles { get; set; } = true;

    /// <summary>
    /// 是否跳过只读文件（默认 false）
    /// </summary>
    public bool SkipReadOnlyFiles { get; set; } = false;

    /// <summary>
    /// 是否跳过隐藏文件（默认 false）
    /// </summary>
    public bool SkipHiddenFiles { get; set; } = false;

    /// <summary>
    /// 最大并行度（默认为 CPU 核心数 * 2）
    /// </summary>
    public int MaxParallelism { get; set; } = Environment.ProcessorCount * 2;

    /// <summary>
    /// 批处理大小（默认 500）
    /// </summary>
    public int BatchSize { get; set; } = 500;

    /// <summary>
    /// 是否显示确认对话框（默认 false）
    /// </summary>
    public bool ShowConfirmation { get; set; } = false;

    /// <summary>
    /// 是否在删除前备份（默认 false）
    /// </summary>
    public bool BackupBeforeDelete { get; set; } = false;

    /// <summary>
    /// 备份目录
    /// </summary>
    public string? BackupDirectory { get; set; }
}
