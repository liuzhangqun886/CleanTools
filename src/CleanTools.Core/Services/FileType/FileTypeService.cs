using CleanTools.Core.Services.FileType.Models;
using Microsoft.Extensions.Logging;

namespace CleanTools.Core.Services.FileType;

/// <summary>
/// 文件类型服务实现
/// </summary>
public class FileTypeService : IFileTypeService
{
    private readonly FileTypeDatabase _database;
    private readonly ILogger<FileTypeService> _logger;
    private bool _initialized;

    public FileTypeService(
        FileTypeDatabase database,
        ILogger<FileTypeService> logger)
    {
        _database = database;
        _logger = logger;
    }

    public async Task InitializeAsync()
    {
        if (_initialized)
            return;

        try
        {
            await _database.InitializeAsync();
            _initialized = true;
            _logger.LogInformation("文件类型服务已初始化");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "初始化文件类型服务失败");
            throw;
        }
    }

    public Task<FileTypeInfo?> GetFileTypeAsync(string extension)
    {
        EnsureInitialized();
        return _database.GetFileTypeAsync(extension);
    }

    public Task<List<FileTypeInfo>> GetAllFileTypesAsync()
    {
        EnsureInitialized();
        return _database.GetAllFileTypesAsync();
    }

    public Task<List<FileTypeInfo>> GetFileTypesByCategoryAsync(string category)
    {
        EnsureInitialized();
        return _database.GetFileTypesByCategoryAsync(category);
    }

    public Task<List<CategoryInfo>> GetAllCategoriesAsync()
    {
        EnsureInitialized();
        return _database.GetAllCategoriesAsync();
    }

    public Task<Dictionary<string, int>> GetCategoryStatisticsAsync()
    {
        EnsureInitialized();
        return _database.GetCategoryStatisticsAsync();
    }

    /// <summary>
    /// 计算文件的推荐删除分数
    /// </summary>
    public async Task<int> CalculateDeletionScoreAsync(
        string filePath,
        long fileSize,
        DateTime lastAccessTime)
    {
        try
        {
            var extension = Path.GetExtension(filePath);
            var fileType = await GetFileTypeAsync(extension);

            // 基础分数：文件类型的删除优先级
            var baseScore = fileType?.DeletionPriority ?? 50;

            // 时间因素：超过1年未访问 +20分
            var daysSinceAccess = (DateTime.Now - lastAccessTime).TotalDays;
            var timeScore = daysSinceAccess switch
            {
                > 365 => 20,
                > 180 => 15,
                > 90 => 10,
                > 30 => 5,
                _ => 0
            };

            // 大小因素：超大文件 +10分
            var sizeScore = fileSize switch
            {
                > 5L * 1024 * 1024 * 1024 => 10,  // > 5GB
                > 1L * 1024 * 1024 * 1024 => 5,   // > 1GB
                _ => 0
            };

            // 特殊标记加分
            var flagScore = 0;
            if (fileType != null)
            {
                if (fileType.IsTempFile) flagScore += 30;
                if (fileType.IsBackupFile) flagScore += 20;
            }

            // 总分（最高100）
            var totalScore = Math.Min(100, baseScore + timeScore + sizeScore + flagScore);

            return totalScore;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "计算删除分数失败: {FilePath}", filePath);
            return 50; // 默认分数
        }
    }

    private void EnsureInitialized()
    {
        if (!_initialized)
        {
            throw new InvalidOperationException("文件类型服务未初始化，请先调用 InitializeAsync()");
        }
    }
}
