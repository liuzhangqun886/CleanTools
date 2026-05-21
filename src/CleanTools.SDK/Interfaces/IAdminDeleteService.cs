namespace CleanTools.SDK.Interfaces;

/// <summary>
/// 管理员删除服务接口 - 用于执行需要管理员权限的删除操作
/// </summary>
public interface IAdminDeleteService
{
    /// <summary>
    /// 检查管理员服务是否可用
    /// </summary>
    Task<bool> IsAvailableAsync();

    /// <summary>
    /// 删除文件或目录（使用管理员权限）
    /// </summary>
    /// <param name="paths">要删除的路径列表</param>
    /// <param name="moveToRecycleBin">是否移动到回收站</param>
    /// <returns>删除结果</returns>
    Task<AdminDeleteResult> DeleteAsync(IEnumerable<string> paths, bool moveToRecycleBin = true);

    /// <summary>
    /// 删除单个文件或目录（使用管理员权限）
    /// </summary>
    /// <param name="path">要删除的路径</param>
    /// <param name="moveToRecycleBin">是否移动到回收站</param>
    /// <returns>是否成功</returns>
    Task<bool> DeleteSingleAsync(string path, bool moveToRecycleBin = true);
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
