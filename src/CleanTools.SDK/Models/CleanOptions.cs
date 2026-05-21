namespace CleanTools.SDK.Models;

/// <summary>
/// 清理选项
/// </summary>
public class CleanOptions
{
    /// <summary>
    /// 移动到回收站（而不是永久删除）
    /// </summary>
    public bool MoveToRecycleBin { get; set; } = true;

    /// <summary>
    /// 创建备份
    /// </summary>
    public bool CreateBackup { get; set; } = false;

    /// <summary>
    /// 需要确认
    /// </summary>
    public bool RequireConfirmation { get; set; } = true;

    /// <summary>
    /// 超时时间（秒）
    /// </summary>
    public int TimeoutSeconds { get; set; } = 300;

    /// <summary>
    /// 失败时继续
    /// </summary>
    public bool ContinueOnError { get; set; } = true;

    /// <summary>
    /// 跳过锁定的文件
    /// </summary>
    public bool SkipLockedFiles { get; set; } = true;
}
