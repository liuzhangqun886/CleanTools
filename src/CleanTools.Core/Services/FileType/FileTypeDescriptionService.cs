using CleanTools.Core.Helpers;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging;
using System.IO;

namespace CleanTools.Core.Services.FileType;

/// <summary>
/// 文件类型描述服务实现
/// </summary>
public class FileTypeDescriptionService : IFileTypeDescriptionService
{
    private readonly ILogger<FileTypeDescriptionService> _logger;
    private readonly string _dbPath;
    private readonly Dictionary<string, string> _fileTooltipCache = new();
    private readonly Dictionary<string, string> _folderTooltipCache = new();

    public FileTypeDescriptionService(ILogger<FileTypeDescriptionService> logger)
    {
        _logger = logger;
        _dbPath = DatabasePathHelper.GetFileTypesDatabasePath();
    }

    public async Task InitializeAsync()
    {
        try
        {
            if (!System.IO.File.Exists(_dbPath))
            {
                _logger.LogWarning("数据库文件不存在: {DbPath}", _dbPath);
                return;
            }

            await LoadFileTooltipCacheAsync();
            await LoadFolderTooltipCacheAsync();
            
            _logger.LogInformation("文件类型描述服务初始化完成，已加载 {FileCount} 个文件类型描述，{FolderCount} 个文件夹描述",
                _fileTooltipCache.Count, _folderTooltipCache.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "初始化文件类型描述服务失败");
        }
    }

    public string GetFileTooltip(string extension)
    {
        if (string.IsNullOrWhiteSpace(extension))
            return "未知文件类型";

        extension = extension.ToLowerInvariant();
        if (!extension.StartsWith("."))
            extension = "." + extension;

        if (_fileTooltipCache.TryGetValue(extension, out var tooltip))
            return tooltip;

        return "该文件类型暂无详细说明";
    }

    public string GetFolderTooltip(string folderName)
    {
        if (string.IsNullOrWhiteSpace(folderName))
            return "未知文件夹";

        if (_folderTooltipCache.TryGetValue(folderName, out var tooltip))
            return tooltip;

        return "该文件夹暂无详细说明";
    }

    public async Task<FileTypeDescription?> GetFileDescriptionAsync(string extension)
    {
        if (string.IsNullOrWhiteSpace(extension))
            return null;

        extension = extension.ToLowerInvariant();
        if (!extension.StartsWith("."))
            extension = "." + extension;

        try
        {
            await using var connection = new SqliteConnection($"Data Source={_dbPath}");
            await connection.OpenAsync();

            await using var command = connection.CreateCommand();
            command.CommandText = @"
                SELECT Extension, TypeName, Description, RiskLevel, DeleteSafety, CommonUse
                FROM FileTypeDescriptions
                WHERE Extension = @extension";
            command.Parameters.AddWithValue("@extension", extension);

            await using var reader = await command.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                return new FileTypeDescription(
                    reader.GetString(0),
                    reader.GetString(1),
                    reader.GetString(2),
                    reader.IsDBNull(3) ? null : reader.GetString(3),
                    reader.IsDBNull(4) ? null : reader.GetString(4),
                    reader.IsDBNull(5) ? null : reader.GetString(5)
                );
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "查询文件类型描述失败: {Extension}", extension);
        }

        return null;
    }

    public async Task<FolderDescription?> GetFolderDescriptionAsync(string folderName)
    {
        if (string.IsNullOrWhiteSpace(folderName))
            return null;

        try
        {
            await using var connection = new SqliteConnection($"Data Source={_dbPath}");
            await connection.OpenAsync();

            await using var command = connection.CreateCommand();
            command.CommandText = @"
                SELECT FolderName, Category, Description, Purpose, DeleteSafety, Impact
                FROM FolderDescriptions
                WHERE FolderName = @folderName";
            command.Parameters.AddWithValue("@folderName", folderName);

            await using var reader = await command.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                return new FolderDescription(
                    reader.GetString(0),
                    reader.IsDBNull(1) ? null : reader.GetString(1),
                    reader.GetString(2),
                    reader.IsDBNull(3) ? null : reader.GetString(3),
                    reader.IsDBNull(4) ? null : reader.GetString(4),
                    reader.IsDBNull(5) ? null : reader.GetString(5)
                );
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "查询文件夹描述失败: {FolderName}", folderName);
        }

        return null;
    }

    private async Task LoadFileTooltipCacheAsync()
    {
        try
        {
            await using var connection = new SqliteConnection($"Data Source={_dbPath}");
            await connection.OpenAsync();

            await using var command = connection.CreateCommand();
            command.CommandText = "SELECT Extension, TypeName, Description, DeleteSafety FROM FileTypeDescriptions";

            await using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                var extension = reader.GetString(0);
                var typeName = reader.GetString(1);
                var description = reader.GetString(2);
                var deleteSafety = reader.IsDBNull(3) ? "" : reader.GetString(3);

                var tooltip = FormatFileTooltip(typeName, description, deleteSafety);
                _fileTooltipCache[extension] = tooltip;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "加载文件类型描述缓存失败");
        }
    }

    private async Task LoadFolderTooltipCacheAsync()
    {
        try
        {
            await using var connection = new SqliteConnection($"Data Source={_dbPath}");
            await connection.OpenAsync();

            await using var command = connection.CreateCommand();
            command.CommandText = "SELECT FolderName, Description, DeleteSafety, Impact FROM FolderDescriptions";

            await using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                var folderName = reader.GetString(0);
                var description = reader.GetString(1);
                var deleteSafety = reader.IsDBNull(2) ? "" : reader.GetString(2);
                var impact = reader.IsDBNull(3) ? "" : reader.GetString(3);

                var tooltip = FormatFolderTooltip(description, deleteSafety, impact);
                _folderTooltipCache[folderName] = tooltip;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "加载文件夹描述缓存失败");
        }
    }

    private static string FormatFileTooltip(string typeName, string description, string deleteSafety)
    {
        var lines = new List<string>
        {
            $"{typeName}",
            $"",
            $"{description}"
        };

        if (!string.IsNullOrWhiteSpace(deleteSafety))
        {
            lines.Add("");
            lines.Add($"删除安全性: {deleteSafety}");
        }

        return string.Join(Environment.NewLine, lines);
    }

    private static string FormatFolderTooltip(string description, string deleteSafety, string impact)
    {
        var lines = new List<string>
        {
            description
        };

        if (!string.IsNullOrWhiteSpace(impact))
        {
            lines.Add("");
            lines.Add($"影响: {impact}");
        }

        if (!string.IsNullOrWhiteSpace(deleteSafety))
        {
            lines.Add($"删除安全性: {deleteSafety}");
        }

        return string.Join(Environment.NewLine, lines);
    }
}
