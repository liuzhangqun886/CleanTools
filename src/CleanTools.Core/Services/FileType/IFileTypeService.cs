using CleanTools.Core.Services.FileType.Models;

namespace CleanTools.Core.Services.FileType;

/// <summary>
/// 文件类型服务接口
/// </summary>
public interface IFileTypeService
{
    /// <summary>
    /// 初始化服务
    /// </summary>
    Task InitializeAsync();

    /// <summary>
    /// 获取文件类型信息
    /// </summary>
    Task<FileTypeInfo?> GetFileTypeAsync(string extension);

    /// <summary>
    /// 获取所有文件类型
    /// </summary>
    Task<List<FileTypeInfo>> GetAllFileTypesAsync();

    /// <summary>
    /// 按分类获取文件类型
    /// </summary>
    Task<List<FileTypeInfo>> GetFileTypesByCategoryAsync(string category);

    /// <summary>
    /// 获取所有分类
    /// </summary>
    Task<List<CategoryInfo>> GetAllCategoriesAsync();

    /// <summary>
    /// 获取分类统计
    /// </summary>
    Task<Dictionary<string, int>> GetCategoryStatisticsAsync();

    /// <summary>
    /// 计算文件的推荐删除分数（0-100）
    /// </summary>
    Task<int> CalculateDeletionScoreAsync(string filePath, long fileSize, DateTime lastAccessTime);
}
