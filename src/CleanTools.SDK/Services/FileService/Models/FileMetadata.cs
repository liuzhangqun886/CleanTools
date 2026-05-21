namespace CleanTools.SDK.Services.FileService.Models;

/// <summary>
/// 文件元数据
/// </summary>
public class FileMetadata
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
    /// 是否存在
    /// </summary>
    public bool Exists { get; set; }

    /// <summary>
    /// 创建时间
    /// </summary>
    public DateTime CreatedTime { get; set; }

    /// <summary>
    /// 最后修改时间
    /// </summary>
    public DateTime LastModified { get; set; }

    /// <summary>
    /// 最后访问时间
    /// </summary>
    public DateTime LastAccessed { get; set; }

    /// <summary>
    /// 文件属性
    /// </summary>
    public FileAttributes Attributes { get; set; }

    /// <summary>
    /// 是否只读
    /// </summary>
    public bool IsReadOnly => Attributes.HasFlag(FileAttributes.ReadOnly);

    /// <summary>
    /// 是否隐藏
    /// </summary>
    public bool IsHidden => Attributes.HasFlag(FileAttributes.Hidden);

    /// <summary>
    /// 是否是系统文件
    /// </summary>
    public bool IsSystem => Attributes.HasFlag(FileAttributes.System);

    /// <summary>
    /// 是否是符号链接/Junction
    /// </summary>
    public bool IsReparsePoint => Attributes.HasFlag(FileAttributes.ReparsePoint);

    /// <summary>
    /// 文件扩展名
    /// </summary>
    public string Extension { get; set; } = string.Empty;

    /// <summary>
    /// 所在驱动器
    /// </summary>
    public string DriveLetter { get; set; } = string.Empty;

    /// <summary>
    /// 驱动器类型
    /// </summary>
    public StorageDriveType DriveType { get; set; }

    /// <summary>
    /// 是否需要管理员权限
    /// </summary>
    public bool RequiresElevation { get; set; }

    /// <summary>
    /// 是否在白名单中
    /// </summary>
    public bool IsWhitelisted { get; set; }

    /// <summary>
    /// 从文件路径创建元数据
    /// </summary>
    public static FileMetadata FromPath(string path)
    {
        var fileInfo = new FileInfo(path);
        var metadata = new FileMetadata
        {
            Path = path,
            Name = fileInfo.Name,
            Extension = fileInfo.Extension,
            Exists = fileInfo.Exists,
            IsDirectory = false
        };

        if (fileInfo.Exists)
        {
            metadata.Size = fileInfo.Length;
            metadata.CreatedTime = fileInfo.CreationTime;
            metadata.LastModified = fileInfo.LastWriteTime;
            metadata.LastAccessed = fileInfo.LastAccessTime;
            metadata.Attributes = fileInfo.Attributes;
            metadata.DriveLetter = System.IO.Path.GetPathRoot(path) ?? string.Empty;
        }

        return metadata;
    }

    /// <summary>
    /// 从目录路径创建元数据
    /// </summary>
    public static FileMetadata FromDirectory(string path)
    {
        var dirInfo = new DirectoryInfo(path);
        var metadata = new FileMetadata
        {
            Path = path,
            Name = dirInfo.Name,
            Extension = string.Empty,
            Exists = dirInfo.Exists,
            IsDirectory = true,
            Size = 0
        };

        if (dirInfo.Exists)
        {
            metadata.CreatedTime = dirInfo.CreationTime;
            metadata.LastModified = dirInfo.LastWriteTime;
            metadata.LastAccessed = dirInfo.LastAccessTime;
            metadata.Attributes = dirInfo.Attributes;
            metadata.DriveLetter = System.IO.Path.GetPathRoot(path) ?? string.Empty;
        }

        return metadata;
    }
}
