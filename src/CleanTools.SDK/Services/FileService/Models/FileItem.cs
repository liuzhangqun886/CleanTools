namespace CleanTools.SDK.Services.FileService.Models;

/// <summary>
/// 文件项（用于扫描和删除操作）
/// </summary>
public class FileItem
{
    /// <summary>
    /// 文件完整路径
    /// </summary>
    public string Path { get; set; } = string.Empty;

    /// <summary>
    /// 文件名
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// 文件大小（字节）
    /// </summary>
    public long Size { get; set; }

    /// <summary>
    /// 是否是目录
    /// </summary>
    public bool IsDirectory { get; set; }

    /// <summary>
    /// 最后修改时间
    /// </summary>
    public DateTime LastModified { get; set; }

    /// <summary>
    /// 创建时间
    /// </summary>
    public DateTime CreatedTime { get; set; }

    /// <summary>
    /// 文件扩展名
    /// </summary>
    public string Extension { get; set; } = string.Empty;

    /// <summary>
    /// 分类（如 TempFiles, CacheFiles 等）
    /// </summary>
    public string Category { get; set; } = string.Empty;

    /// <summary>
    /// 是否需要管理员权限删除
    /// </summary>
    public bool RequiresElevation { get; set; }

    /// <summary>
    /// 是否在白名单中
    /// </summary>
    public bool IsWhitelisted { get; set; }

    /// <summary>
    /// 来源插件 ID
    /// </summary>
    public string PluginId { get; set; } = string.Empty;

    /// <summary>
    /// 扩展数据
    /// </summary>
    public Dictionary<string, object>? ExtendedData { get; set; }

    /// <summary>
    /// 从文件路径创建 FileItem
    /// </summary>
    public static FileItem FromPath(string path)
    {
        var fileInfo = new FileInfo(path);
        return new FileItem
        {
            Path = path,
            Name = fileInfo.Name,
            Size = fileInfo.Exists ? fileInfo.Length : 0,
            IsDirectory = false,
            LastModified = fileInfo.Exists ? fileInfo.LastWriteTime : DateTime.MinValue,
            CreatedTime = fileInfo.Exists ? fileInfo.CreationTime : DateTime.MinValue,
            Extension = fileInfo.Extension
        };
    }

    /// <summary>
    /// 从目录路径创建 FileItem
    /// </summary>
    public static FileItem FromDirectory(string path)
    {
        var dirInfo = new DirectoryInfo(path);
        return new FileItem
        {
            Path = path,
            Name = dirInfo.Name,
            Size = 0,
            IsDirectory = true,
            LastModified = dirInfo.Exists ? dirInfo.LastWriteTime : DateTime.MinValue,
            CreatedTime = dirInfo.Exists ? dirInfo.CreationTime : DateTime.MinValue,
            Extension = string.Empty
        };
    }
}
