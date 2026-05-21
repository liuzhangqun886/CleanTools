namespace CleanTools.SDK.Abstractions;

/// <summary>
/// 文件操作服务接口
/// </summary>
public interface IFileService
{
    /// <summary>
    /// 安全删除文件
    /// </summary>
    /// <param name="path">文件路径</param>
    /// <param name="moveToRecycleBin">是否移动到回收站</param>
    /// <returns>是否成功</returns>
    Task<bool> DeleteFileAsync(string path, bool moveToRecycleBin = true);

    /// <summary>
    /// 批量删除文件
    /// </summary>
    /// <param name="paths">文件路径列表</param>
    /// <param name="moveToRecycleBin">是否移动到回收站</param>
    /// <returns>删除结果（成功数量，失败路径）</returns>
    Task<(int SuccessCount, List<string> FailedPaths)> DeleteFilesAsync(
        IEnumerable<string> paths,
        bool moveToRecycleBin = true);

    /// <summary>
    /// 删除文件夹
    /// </summary>
    /// <param name="path">文件夹路径</param>
    /// <param name="recursive">是否递归删除</param>
    /// <returns>是否成功</returns>
    Task<bool> DeleteDirectoryAsync(string path, bool recursive = true);

    /// <summary>
    /// 计算文件夹大小
    /// </summary>
    /// <param name="path">文件夹路径</param>
    /// <param name="includeSubfolders">是否包含子文件夹</param>
    /// <returns>大小（字节）</returns>
    Task<long> GetFolderSizeAsync(string path, bool includeSubfolders = true);

    /// <summary>
    /// 计算文件 MD5
    /// </summary>
    /// <param name="path">文件路径</param>
    /// <returns>MD5 哈希值</returns>
    Task<string> GetFileMD5Async(string path);

    /// <summary>
    /// 检查路径是否安全（不在白名单保护范围内）
    /// </summary>
    /// <param name="path">路径</param>
    /// <returns>是否安全</returns>
    bool IsSafePath(string path);

    /// <summary>
    /// 创建备份
    /// </summary>
    /// <param name="path">要备份的路径</param>
    /// <returns>备份路径</returns>
    Task<string> CreateBackupAsync(string path);

    /// <summary>
    /// 格式化文件大小
    /// </summary>
    /// <param name="bytes">字节数</param>
    /// <returns>格式化后的字符串（如 "1.5 GB"）</returns>
    string FormatSize(long bytes);

    /// <summary>
    /// 检查文件是否存在
    /// </summary>
    /// <param name="path">文件路径</param>
    /// <returns>是否存在</returns>
    bool FileExists(string path);

    /// <summary>
    /// 检查目录是否存在
    /// </summary>
    /// <param name="path">目录路径</param>
    /// <returns>是否存在</returns>
    bool DirectoryExists(string path);
}
