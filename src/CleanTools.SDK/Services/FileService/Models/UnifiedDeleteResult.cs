namespace CleanTools.SDK.Services.FileService.Models;

/// <summary>
/// 统一删除结果
/// </summary>
public class UnifiedDeleteResult
{
    /// <summary>
    /// 是否成功（所有文件都删除成功）
    /// </summary>
    public bool Success => FailedCount == 0;

    /// <summary>
    /// 总文件数
    /// </summary>
    public int TotalCount { get; set; }

    /// <summary>
    /// 成功删除的文件数
    /// </summary>
    public int SuccessCount { get; set; }

    /// <summary>
    /// 失败的文件数
    /// </summary>
    public int FailedCount { get; set; }

    /// <summary>
    /// 跳过的文件数（白名单等）
    /// </summary>
    public int SkippedCount { get; set; }

    /// <summary>
    /// 释放的空间（字节）
    /// </summary>
    public long FreedSpace { get; set; }

    /// <summary>
    /// 每个文件的删除结果
    /// </summary>
    public List<DeleteItemResult> Results { get; set; } = new();

    /// <summary>
    /// 按错误类型分组的错误
    /// </summary>
    public Dictionary<ErrorCategory, List<string>> ErrorsByCategory { get; set; } = new();

    /// <summary>
    /// 删除开始时间
    /// </summary>
    public DateTime StartTime { get; set; }

    /// <summary>
    /// 删除结束时间
    /// </summary>
    public DateTime EndTime { get; set; }

    /// <summary>
    /// 删除耗时
    /// </summary>
    public TimeSpan Duration => EndTime - StartTime;

    /// <summary>
    /// 使用管理员权限删除的文件数
    /// </summary>
    public int ElevatedDeleteCount { get; set; }

    /// <summary>
    /// 成功率
    /// </summary>
    public double SuccessRate => TotalCount > 0 ? (double)SuccessCount / TotalCount * 100 : 0;

    /// <summary>
    /// 添加错误到分类
    /// </summary>
    public void AddError(ErrorCategory category, string path)
    {
        if (!ErrorsByCategory.ContainsKey(category))
        {
            ErrorsByCategory[category] = new List<string>();
        }
        ErrorsByCategory[category].Add(path);
    }
}

/// <summary>
/// 单个文件删除结果
/// </summary>
public class DeleteItemResult
{
    /// <summary>
    /// 文件路径
    /// </summary>
    public string Path { get; set; } = string.Empty;

    /// <summary>
    /// 是否成功
    /// </summary>
    public bool Success { get; set; }

    /// <summary>
    /// 文件大小
    /// </summary>
    public long Size { get; set; }

    /// <summary>
    /// 错误类型
    /// </summary>
    public ErrorCategory? ErrorCategory { get; set; }

    /// <summary>
    /// 错误消息
    /// </summary>
    public string? ErrorMessage { get; set; }

    /// <summary>
    /// 是否使用管理员权限删除
    /// </summary>
    public bool UsedElevation { get; set; }

    /// <summary>
    /// 重试次数
    /// </summary>
    public int RetryCount { get; set; }
}
