namespace CleanTools.Core.Services.FileType;

/// <summary>
/// 文件类型描述服务接口
/// </summary>
public interface IFileTypeDescriptionService
{
    /// <summary>
    /// 初始化服务（加载缓存）
    /// </summary>
    Task InitializeAsync();

    /// <summary>
    /// 获取文件类型的悬停提示信息
    /// </summary>
    /// <param name="extension">文件扩展名（如 .log）</param>
    /// <returns>提示文本，如果未找到返回默认提示</returns>
    string GetFileTooltip(string extension);

    /// <summary>
    /// 获取文件夹的悬停提示信息
    /// </summary>
    /// <param name="folderName">文件夹名称（如 Cache）</param>
    /// <returns>提示文本，如果未找到返回默认提示</returns>
    string GetFolderTooltip(string folderName);

    /// <summary>
    /// 获取文件类型的详细描述信息
    /// </summary>
    Task<FileTypeDescription?> GetFileDescriptionAsync(string extension);

    /// <summary>
    /// 获取文件夹的详细描述信息
    /// </summary>
    Task<FolderDescription?> GetFolderDescriptionAsync(string folderName);
}

/// <summary>
/// 文件类型描述信息
/// </summary>
public record FileTypeDescription(
    string Extension,
    string TypeName,
    string Description,
    string? RiskLevel,
    string? DeleteSafety,
    string? CommonUse
);

/// <summary>
/// 文件夹描述信息
/// </summary>
public record FolderDescription(
    string FolderName,
    string? Category,
    string Description,
    string? Purpose,
    string? DeleteSafety,
    string? Impact
);
