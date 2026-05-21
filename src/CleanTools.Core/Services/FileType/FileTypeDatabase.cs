using CleanTools.Core.Helpers;
using CleanTools.Core.Services.FileType.Models;
using Microsoft.Data.Sqlite;
using System.Data;

namespace CleanTools.Core.Services.FileType;

/// <summary>
/// 文件类型数据库服务
/// </summary>
public class FileTypeDatabase : IDisposable
{
    private readonly string _dbPath;
    private SqliteConnection? _connection;

    public FileTypeDatabase(string? dbPath = null)
    {
        // 使用统一的数据库路径
        _dbPath = dbPath ?? DatabasePathHelper.GetFileTypesDatabasePath();
    }

    /// <summary>
    /// 初始化数据库连接
    /// </summary>
    public async Task InitializeAsync()
    {
        // 确保目录存在
        var dir = System.IO.Path.GetDirectoryName(_dbPath);
        if (dir != null && !System.IO.Directory.Exists(dir))
        {
            System.IO.Directory.CreateDirectory(dir);
        }

        _connection = new SqliteConnection($"Data Source={_dbPath}");
        await _connection.OpenAsync();
    }

    /// <summary>
    /// 根据扩展名获取文件类型信息
    /// </summary>
    public async Task<FileTypeInfo?> GetFileTypeAsync(string extension)
    {
        if (_connection == null || _connection.State != ConnectionState.Open)
            await InitializeAsync();

        extension = extension.ToLowerInvariant();
        if (!extension.StartsWith(".")) extension = "." + extension;
        
        var command = _connection!.CreateCommand();
        command.CommandText = @"
            SELECT 
                Extension, Category, SubCategory, DisplayName, 
                Description, Icon, IconType, RiskLevel, 
                DeletionPriority, IsCommon, IsSystemFile, 
                IsTempFile, IsBackupFile
            FROM FileTypes
            WHERE Extension = $extension
        ";
        command.Parameters.AddWithValue("$extension", extension);

        using var reader = await command.ExecuteReaderAsync();
        if (await reader.ReadAsync())
        {
            return new FileTypeInfo
            {
                Extension = reader.GetString(0),
                Category = reader.GetString(1),
                SubCategory = reader.IsDBNull(2) ? null : reader.GetString(2),
                DisplayName = reader.GetString(3),
                Description = reader.IsDBNull(4) ? null : reader.GetString(4),
                Icon = reader.IsDBNull(5) ? null : reader.GetString(5),
                IconType = reader.IsDBNull(6) ? "emoji" : reader.GetString(6),
                RiskLevel = reader.GetString(7),
                DeletionPriority = reader.GetInt32(8),
                IsCommon = reader.GetBoolean(9),
                IsSystemFile = reader.GetBoolean(10),
                IsTempFile = reader.GetBoolean(11),
                IsBackupFile = reader.GetBoolean(12)
            };
        }

        return null;
    }

    /// <summary>
    /// 获取所有文件类型
    /// </summary>
    public async Task<List<FileTypeInfo>> GetAllFileTypesAsync()
    {
        if (_connection == null || _connection.State != ConnectionState.Open)
            await InitializeAsync();

        var fileTypes = new List<FileTypeInfo>();
        
        var command = _connection!.CreateCommand();
        command.CommandText = @"
            SELECT 
                Extension, Category, SubCategory, DisplayName, 
                Description, Icon, IconType, RiskLevel, 
                DeletionPriority, IsCommon, IsSystemFile, 
                IsTempFile, IsBackupFile
            FROM FileTypes
            ORDER BY Category, DeletionPriority DESC
        ";

        using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            fileTypes.Add(new FileTypeInfo
            {
                Extension = reader.GetString(0),
                Category = reader.GetString(1),
                SubCategory = reader.IsDBNull(2) ? null : reader.GetString(2),
                DisplayName = reader.GetString(3),
                Description = reader.IsDBNull(4) ? null : reader.GetString(4),
                Icon = reader.IsDBNull(5) ? null : reader.GetString(5),
                IconType = reader.IsDBNull(6) ? "emoji" : reader.GetString(6),
                RiskLevel = reader.GetString(7),
                DeletionPriority = reader.GetInt32(8),
                IsCommon = reader.GetBoolean(9),
                IsSystemFile = reader.GetBoolean(10),
                IsTempFile = reader.GetBoolean(11),
                IsBackupFile = reader.GetBoolean(12)
            });
        }

        return fileTypes;
    }

    /// <summary>
    /// 按分类获取文件类型
    /// </summary>
    public async Task<List<FileTypeInfo>> GetFileTypesByCategoryAsync(string category)
    {
        if (_connection == null || _connection.State != ConnectionState.Open)
            await InitializeAsync();

        var fileTypes = new List<FileTypeInfo>();
        
        var command = _connection!.CreateCommand();
        command.CommandText = @"
            SELECT 
                Extension, Category, SubCategory, DisplayName, 
                Description, Icon, IconType, RiskLevel, 
                DeletionPriority, IsCommon, IsSystemFile, 
                IsTempFile, IsBackupFile
            FROM FileTypes
            WHERE Category = $category
            ORDER BY DeletionPriority DESC
        ";
        command.Parameters.AddWithValue("$category", category);

        using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            fileTypes.Add(new FileTypeInfo
            {
                Extension = reader.GetString(0),
                Category = reader.GetString(1),
                SubCategory = reader.IsDBNull(2) ? null : reader.GetString(2),
                DisplayName = reader.GetString(3),
                Description = reader.IsDBNull(4) ? null : reader.GetString(4),
                Icon = reader.IsDBNull(5) ? null : reader.GetString(5),
                IconType = reader.IsDBNull(6) ? "emoji" : reader.GetString(6),
                RiskLevel = reader.GetString(7),
                DeletionPriority = reader.GetInt32(8),
                IsCommon = reader.GetBoolean(9),
                IsSystemFile = reader.GetBoolean(10),
                IsTempFile = reader.GetBoolean(11),
                IsBackupFile = reader.GetBoolean(12)
            });
        }

        return fileTypes;
    }

    /// <summary>
    /// 获取所有分类
    /// </summary>
    public async Task<List<CategoryInfo>> GetAllCategoriesAsync()
    {
        if (_connection == null || _connection.State != ConnectionState.Open)
            await InitializeAsync();

        var categories = new List<CategoryInfo>();
        
        var command = _connection!.CreateCommand();
        command.CommandText = @"
            SELECT Name, DisplayName, Icon, Description, SortOrder
            FROM Categories
            ORDER BY SortOrder
        ";

        using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            categories.Add(new CategoryInfo
            {
                Name = reader.GetString(0),
                DisplayName = reader.GetString(1),
                Icon = reader.IsDBNull(2) ? null : reader.GetString(2),
                Description = reader.IsDBNull(3) ? null : reader.GetString(3),
                SortOrder = reader.GetInt32(4)
            });
        }

        return categories;
    }

    /// <summary>
    /// 获取分类统计
    /// </summary>
    public async Task<Dictionary<string, int>> GetCategoryStatisticsAsync()
    {
        if (_connection == null || _connection.State != ConnectionState.Open)
            await InitializeAsync();

        var stats = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        var command = _connection!.CreateCommand();
        command.CommandText = @"
            SELECT Category, COUNT(*)
            FROM FileTypes
            GROUP BY Category
        ";

        using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            var category = reader.IsDBNull(0) ? string.Empty : reader.GetString(0);
            var count = reader.GetInt32(1);
            stats[category] = count;
        }

        return stats;
    }

    /// <summary>
    /// 添加用户自定义文件类型
    /// </summary>
    public async Task AddUserFileTypeAsync(FileTypeInfo fileType, string userId)
    {
        if (_connection == null || _connection.State != ConnectionState.Open)
            await InitializeAsync();

        var command = _connection!.CreateCommand();
        command.CommandText = @"
            INSERT INTO UserFileTypes 
            (Extension, Category, DisplayName, Description, Icon, DeletionPriority, UserId)
            VALUES ($ext, $cat, $name, $desc, $icon, $priority, $user)
        ";
        command.Parameters.AddWithValue("$ext", fileType.Extension);
        command.Parameters.AddWithValue("$cat", fileType.Category);
        command.Parameters.AddWithValue("$name", fileType.DisplayName);
        command.Parameters.AddWithValue("$desc", fileType.Description ?? "");
        command.Parameters.AddWithValue("$icon", fileType.Icon ?? "");
        command.Parameters.AddWithValue("$priority", fileType.DeletionPriority);
        command.Parameters.AddWithValue("$user", userId);

        await command.ExecuteNonQueryAsync();
    }

    public void Dispose()
    {
        _connection?.Dispose();
        GC.SuppressFinalize(this);
    }
}
