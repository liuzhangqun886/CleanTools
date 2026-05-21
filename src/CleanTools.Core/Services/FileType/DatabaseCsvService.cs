using CleanTools.Core.Helpers;
using CsvHelper;
using CsvHelper.Configuration;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging;
using System.Globalization;

namespace CleanTools.Core.Services.FileType;

/// <summary>
/// CSV文件类型
/// </summary>
public enum CsvFileType
{
    Unknown,
    FileTypeDescriptions,
    FolderDescriptions
}

/// <summary>
/// 数据库CSV导入导出服务
/// </summary>
public class DatabaseCsvService
{
    private readonly ILogger<DatabaseCsvService> _logger;
    private readonly string _dbPath;

    public DatabaseCsvService(ILogger<DatabaseCsvService> logger)
    {
        _logger = logger;
        _dbPath = DatabasePathHelper.GetFileTypesDatabasePath();
    }

    /// <summary>
    /// 导出文件类型描述到CSV
    /// </summary>
    public async Task<bool> ExportFileTypeDescriptionsAsync(string outputPath)
    {
        try
        {
            var records = new List<FileTypeDescriptionCsv>();

            await using var connection = new SqliteConnection($"Data Source={_dbPath}");
            await connection.OpenAsync();

            await using var command = connection.CreateCommand();
            command.CommandText = @"
                SELECT Extension, TypeName, Description, RiskLevel, DeleteSafety, CommonUse
                FROM FileTypeDescriptions
                ORDER BY Extension";

            await using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                records.Add(new FileTypeDescriptionCsv
                {
                    Extension = reader.GetString(0),
                    TypeName = reader.GetString(1),
                    Description = reader.GetString(2),
                    RiskLevel = reader.IsDBNull(3) ? "" : reader.GetString(3),
                    DeleteSafety = reader.IsDBNull(4) ? "" : reader.GetString(4),
                    CommonUse = reader.IsDBNull(5) ? "" : reader.GetString(5)
                });
            }

            var config = new CsvConfiguration(CultureInfo.InvariantCulture)
            {
                HasHeaderRecord = true,
            };

            await using var writer = new StreamWriter(outputPath, false, System.Text.Encoding.UTF8);
            await using var csv = new CsvWriter(writer, config);
            await csv.WriteRecordsAsync(records);

            _logger.LogInformation("成功导出 {Count} 条文件类型描述到 {Path}", records.Count, outputPath);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "导出文件类型描述失败");
            return false;
        }
    }

    /// <summary>
    /// 导出文件夹描述到CSV
    /// </summary>
    public async Task<bool> ExportFolderDescriptionsAsync(string outputPath)
    {
        try
        {
            var records = new List<FolderDescriptionCsv>();

            await using var connection = new SqliteConnection($"Data Source={_dbPath}");
            await connection.OpenAsync();

            await using var command = connection.CreateCommand();
            command.CommandText = @"
                SELECT FolderName, Category, Description, Purpose, DeleteSafety, Impact
                FROM FolderDescriptions
                ORDER BY FolderName";

            await using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                records.Add(new FolderDescriptionCsv
                {
                    FolderName = reader.GetString(0),
                    Category = reader.IsDBNull(1) ? "" : reader.GetString(1),
                    Description = reader.GetString(2),
                    Purpose = reader.IsDBNull(3) ? "" : reader.GetString(3),
                    DeleteSafety = reader.IsDBNull(4) ? "" : reader.GetString(4),
                    Impact = reader.IsDBNull(5) ? "" : reader.GetString(5)
                });
            }

            var config = new CsvConfiguration(CultureInfo.InvariantCulture)
            {
                HasHeaderRecord = true,
            };

            await using var writer = new StreamWriter(outputPath, false, System.Text.Encoding.UTF8);
            await using var csv = new CsvWriter(writer, config);
            await csv.WriteRecordsAsync(records);

            _logger.LogInformation("成功导出 {Count} 条文件夹描述到 {Path}", records.Count, outputPath);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "导出文件夹描述失败");
            return false;
        }
    }

    /// <summary>
    /// 从CSV导入文件类型描述
    /// </summary>
    public async Task<(bool Success, int Count, string Message)> ImportFileTypeDescriptionsAsync(
        string inputPath, 
        bool replaceExisting = false)
    {
        try
        {
            // 检测CSV文件类型
            var detectedType = DetectCsvFileType(inputPath);
            if (detectedType == CsvFileType.FolderDescriptions)
            {
                return (false, 0, "TYPE_MISMATCH:FOLDER");
            }
            else if (detectedType == CsvFileType.Unknown)
            {
                return (false, 0, "无法识别CSV文件格式，请检查文件内容");
            }

            var config = new CsvConfiguration(CultureInfo.InvariantCulture)
            {
                HasHeaderRecord = true,
            };

            using var reader = new StreamReader(inputPath, System.Text.Encoding.UTF8);
            using var csv = new CsvReader(reader, config);
            var records = csv.GetRecords<FileTypeDescriptionCsv>().ToList();

            if (records.Count == 0)
            {
                return (false, 0, "CSV文件为空或格式错误");
            }

            int count = 0;
            await using var connection = new SqliteConnection($"Data Source={_dbPath}");
            await connection.OpenAsync();

            await using var transaction = await connection.BeginTransactionAsync();
            try
            {
                foreach (var record in records)
                {
                    if (string.IsNullOrWhiteSpace(record.Extension) || 
                        string.IsNullOrWhiteSpace(record.TypeName) || 
                        string.IsNullOrWhiteSpace(record.Description))
                    {
                        _logger.LogWarning("跳过无效记录: {Extension}", record.Extension);
                        continue;
                    }

                    await using var command = connection.CreateCommand();
                    command.Transaction = transaction as SqliteTransaction;

                    if (replaceExisting)
                    {
                        command.CommandText = @"
                            INSERT OR REPLACE INTO FileTypeDescriptions 
                            (Extension, TypeName, Description, RiskLevel, DeleteSafety, CommonUse, UpdatedAt)
                            VALUES (@ext, @name, @desc, @risk, @safety, @use, datetime('now'))";
                    }
                    else
                    {
                        command.CommandText = @"
                            INSERT OR IGNORE INTO FileTypeDescriptions 
                            (Extension, TypeName, Description, RiskLevel, DeleteSafety, CommonUse)
                            VALUES (@ext, @name, @desc, @risk, @safety, @use)";
                    }

                    command.Parameters.AddWithValue("@ext", record.Extension);
                    command.Parameters.AddWithValue("@name", record.TypeName);
                    command.Parameters.AddWithValue("@desc", record.Description);
                    command.Parameters.AddWithValue("@risk", record.RiskLevel ?? "");
                    command.Parameters.AddWithValue("@safety", record.DeleteSafety ?? "");
                    command.Parameters.AddWithValue("@use", record.CommonUse ?? "");

                    int affected = await command.ExecuteNonQueryAsync();
                    if (affected > 0) count++;
                }

                await transaction.CommitAsync();
                _logger.LogInformation("成功导入 {Count} 条文件类型描述", count);
                return (true, count, $"成功导入 {count} 条记录");
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "导入文件类型描述失败");
            return (false, 0, $"导入失败: {ex.Message}");
        }
    }

    /// <summary>
    /// 从CSV导入文件夹描述
    /// </summary>
    public async Task<(bool Success, int Count, string Message)> ImportFolderDescriptionsAsync(
        string inputPath, 
        bool replaceExisting = false)
    {
        try
        {
            // 检测CSV文件类型
            var detectedType = DetectCsvFileType(inputPath);
            if (detectedType == CsvFileType.FileTypeDescriptions)
            {
                return (false, 0, "TYPE_MISMATCH:FILETYPE");
            }
            else if (detectedType == CsvFileType.Unknown)
            {
                return (false, 0, "无法识别CSV文件格式，请检查文件内容");
            }

            var config = new CsvConfiguration(CultureInfo.InvariantCulture)
            {
                HasHeaderRecord = true,
            };

            using var reader = new StreamReader(inputPath, System.Text.Encoding.UTF8);
            using var csv = new CsvReader(reader, config);
            var records = csv.GetRecords<FolderDescriptionCsv>().ToList();

            if (records.Count == 0)
            {
                return (false, 0, "CSV文件为空或格式错误");
            }

            int count = 0;
            await using var connection = new SqliteConnection($"Data Source={_dbPath}");
            await connection.OpenAsync();

            await using var transaction = await connection.BeginTransactionAsync();
            try
            {
                foreach (var record in records)
                {
                    if (string.IsNullOrWhiteSpace(record.FolderName) || 
                        string.IsNullOrWhiteSpace(record.Description))
                    {
                        _logger.LogWarning("跳过无效记录: {Folder}", record.FolderName);
                        continue;
                    }

                    await using var command = connection.CreateCommand();
                    command.Transaction = transaction as SqliteTransaction;

                    if (replaceExisting)
                    {
                        command.CommandText = @"
                            INSERT OR REPLACE INTO FolderDescriptions 
                            (FolderName, Category, Description, Purpose, DeleteSafety, Impact, UpdatedAt)
                            VALUES (@name, @cat, @desc, @purpose, @safety, @impact, datetime('now'))";
                    }
                    else
                    {
                        command.CommandText = @"
                            INSERT OR IGNORE INTO FolderDescriptions 
                            (FolderName, Category, Description, Purpose, DeleteSafety, Impact)
                            VALUES (@name, @cat, @desc, @purpose, @safety, @impact)";
                    }

                    command.Parameters.AddWithValue("@name", record.FolderName);
                    command.Parameters.AddWithValue("@cat", record.Category ?? "");
                    command.Parameters.AddWithValue("@desc", record.Description);
                    command.Parameters.AddWithValue("@purpose", record.Purpose ?? "");
                    command.Parameters.AddWithValue("@safety", record.DeleteSafety ?? "");
                    command.Parameters.AddWithValue("@impact", record.Impact ?? "");

                    int affected = await command.ExecuteNonQueryAsync();
                    if (affected > 0) count++;
                }

                await transaction.CommitAsync();
                _logger.LogInformation("成功导入 {Count} 条文件夹描述", count);
                return (true, count, $"成功导入 {count} 条记录");
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "导入文件夹描述失败");
            return (false, 0, $"导入失败: {ex.Message}");
        }
    }

    /// <summary>
    /// 检测CSV文件类型
    /// </summary>
    private CsvFileType DetectCsvFileType(string filePath)
    {
        try
        {
            using var reader = new StreamReader(filePath, System.Text.Encoding.UTF8);
            var headerLine = reader.ReadLine();
            
            if (string.IsNullOrWhiteSpace(headerLine))
            {
                return CsvFileType.Unknown;
            }

            var headers = headerLine.Split(',').Select(h => h.Trim('"').Trim()).ToList();

            // 检测文件类型描述的特征列
            bool hasExtension = headers.Any(h => h.Equals("Extension", StringComparison.OrdinalIgnoreCase));
            bool hasTypeName = headers.Any(h => h.Equals("TypeName", StringComparison.OrdinalIgnoreCase));
            
            // 检测文件夹描述的特征列
            bool hasFolderName = headers.Any(h => h.Equals("FolderName", StringComparison.OrdinalIgnoreCase));
            bool hasCategory = headers.Any(h => h.Equals("Category", StringComparison.OrdinalIgnoreCase));

            if (hasExtension && hasTypeName)
            {
                return CsvFileType.FileTypeDescriptions;
            }
            else if (hasFolderName || (hasCategory && headers.Contains("Impact", StringComparer.OrdinalIgnoreCase)))
            {
                return CsvFileType.FolderDescriptions;
            }

            return CsvFileType.Unknown;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "检测CSV文件类型失败");
            return CsvFileType.Unknown;
        }
    }
}

/// <summary>
/// 文件类型描述CSV记录
/// </summary>
public class FileTypeDescriptionCsv
{
    public string Extension { get; set; } = "";
    public string TypeName { get; set; } = "";
    public string Description { get; set; } = "";
    public string? RiskLevel { get; set; }
    public string? DeleteSafety { get; set; }
    public string? CommonUse { get; set; }
}

/// <summary>
/// 文件夹描述CSV记录
/// </summary>
public class FolderDescriptionCsv
{
    public string FolderName { get; set; } = "";
    public string? Category { get; set; }
    public string Description { get; set; } = "";
    public string? Purpose { get; set; }
    public string? DeleteSafety { get; set; }
    public string? Impact { get; set; }
}
