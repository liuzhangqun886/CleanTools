namespace CleanTools.UI.Services;

/// <summary>
/// 管理员服务接口 - 用于执行需要管理员权限的操作
/// </summary>
public interface IAdminService
{
    /// <summary>
    /// 检查管理员服务是否可用
    /// </summary>
    Task<bool> IsAvailableAsync();

    /// <summary>
    /// 启动管理员服务（如果未运行）
    /// </summary>
    Task<bool> StartServiceAsync();

    /// <summary>
    /// 停止管理员服务
    /// </summary>
    Task StopServiceAsync();

    /// <summary>
    /// 删除文件或目录
    /// </summary>
    /// <param name="paths">要删除的路径列表</param>
    /// <param name="moveToRecycleBin">是否移动到回收站</param>
    /// <param name="progress">进度回调</param>
    /// <returns>删除结果</returns>
    Task<AdminDeleteResult> DeleteAsync(
        IEnumerable<string> paths,
        bool moveToRecycleBin = true,
        IProgress<AdminDeleteProgress>? progress = null);
}

/// <summary>
/// 管理员删除结果
/// </summary>
public class AdminDeleteResult
{
    public bool Success { get; set; }
    public int DeletedCount { get; set; }
    public int FailedCount { get; set; }
    public long FreedSpace { get; set; }
    public List<AdminDeleteItemResult> Results { get; set; } = new();
    public string? ErrorMessage { get; set; }
}

/// <summary>
/// 单个项目删除结果
/// </summary>
public class AdminDeleteItemResult
{
    public string Path { get; set; } = string.Empty;
    public bool Success { get; set; }
    public long Size { get; set; }
    public string? ErrorMessage { get; set; }
}

/// <summary>
/// 删除进度
/// </summary>
public class AdminDeleteProgress
{
    public int ProcessedCount { get; set; }
    public int TotalCount { get; set; }
    public string CurrentPath { get; set; } = string.Empty;
    public long FreedSpace { get; set; }
}
