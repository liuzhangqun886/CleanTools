using System.Data.SQLite;
using CleanTools.Core.Helpers;
using CleanTools.Core.Models;
using CleanTools.Core.Services.FileType;
using Microsoft.Extensions.Logging;

namespace CleanTools.Core.Services.FileIdentification;

/// <summary>
/// 文件识别服务实现
/// </summary>
public class FileIdentificationService : IFileIdentificationService
{
    private readonly ILogger<FileIdentificationService> _logger;
    private readonly FileIdentificationRuleEngine _ruleEngine;
    private readonly string _connectionString;
    
    private List<FileIdentificationRule>? _cachedRules;
    private DateTime _lastCacheUpdate = DateTime.MinValue;
    private readonly TimeSpan _cacheExpiry = TimeSpan.FromMinutes(5);

    public FileIdentificationService(
        ILogger<FileIdentificationService> logger,
        FileIdentificationRuleEngine ruleEngine)
    {
        _logger = logger;
        _ruleEngine = ruleEngine;
        _connectionString = DatabasePathHelper.GetSystemSqliteConnectionString();
    }

    public async Task<FileIdentificationResult> IdentifyFileAsync(string filePath, long? fileSize = null)
    {
        try
        {
            var rules = await GetEnabledRulesAsync();
            var matchedRule = _ruleEngine.FindBestMatch(filePath, fileSize, rules);
            
            if (matchedRule != null)
            {
                return new FileIdentificationResult
                {
                    Category = matchedRule.Category,
                    DisplayName = matchedRule.DisplayName,
                    Description = matchedRule.Description ?? string.Empty,
                    RiskLevel = matchedRule.RiskLevel,
                    Icon = matchedRule.Icon,
                    MatchSource = MatchSources.Rule,
                    MatchedRuleId = matchedRule.Id,
                    MatchedRuleName = matchedRule.RuleName
                };
            }
            
            // 回退到扩展名匹配
            var extension = Path.GetExtension(filePath);
            if (!string.IsNullOrEmpty(extension))
            {
                var extResult = await GetExtensionBasedResultAsync(extension);
                if (extResult != null)
                    return extResult;
            }
            
            return FileIdentificationResult.Unknown;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "文件识别失败: {FilePath}", filePath);
            return FileIdentificationResult.Unknown;
        }
    }

    public async Task<string> GetFileDescriptionAsync(string filePath, long? fileSize = null)
    {
        var result = await IdentifyFileAsync(filePath, fileSize);
        return result.Description;
    }

    public async Task<Dictionary<string, FileIdentificationResult>> IdentifyFilesAsync(IEnumerable<string> filePaths)
    {
        var results = new Dictionary<string, FileIdentificationResult>();
        var rules = await GetEnabledRulesAsync();
        
        _logger.LogInformation("开始批量文件识别，规则数: {RuleCount}", rules.Count);
        
        // 记录前几条规则用于调试
        foreach (var rule in rules.Take(5))
        {
            _logger.LogDebug("规则: {RuleName}, 类型: {RuleType}, 模式: {Pattern}", 
                rule.RuleName, rule.RuleType, rule.PathPattern ?? rule.FileNamePattern ?? rule.Extension);
        }
        
        var unmatchedSamples = new List<string>();
        
        foreach (var filePath in filePaths)
        {
            var matchedRule = _ruleEngine.FindBestMatch(filePath, null, rules);
            
            if (matchedRule != null)
            {
                results[filePath] = new FileIdentificationResult
                {
                    Category = matchedRule.Category,
                    DisplayName = matchedRule.DisplayName,
                    Description = matchedRule.Description ?? string.Empty,
                    RiskLevel = matchedRule.RiskLevel,
                    Icon = matchedRule.Icon,
                    MatchSource = MatchSources.Rule,
                    MatchedRuleId = matchedRule.Id,
                    MatchedRuleName = matchedRule.RuleName
                };
            }
            else
            {
                var extension = Path.GetExtension(filePath);
                var extResult = await GetExtensionBasedResultAsync(extension);
                results[filePath] = extResult ?? FileIdentificationResult.Unknown;
                
                // 记录未匹配的文件样本（最多5个）
                if (unmatchedSamples.Count < 5 && extResult == null)
                {
                    unmatchedSamples.Add(filePath);
                }
            }
        }
        
        // 输出未匹配的文件样本
        if (unmatchedSamples.Any())
        {
            _logger.LogWarning("未匹配的文件样本: {Samples}", string.Join(", ", unmatchedSamples));
        }
        
        return results;
    }

    public async Task<int> AddRuleAsync(FileIdentificationRule rule)
    {
        using var conn = new SQLiteConnection(_connectionString);
        await conn.OpenAsync();
        
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
            INSERT INTO FileIdentificationRules (
                RuleName, RuleType, PathPattern, FileNamePattern, Extension,
                MinSizeBytes, MaxSizeBytes, Hash, HashType,
                Category, DisplayName, Description, RiskLevel, Icon,
                Priority, IsEnabled, IsCaseSensitive, Source,
                CreatedAt, UpdatedAt
            ) VALUES (
                @ruleName, @ruleType, @pathPattern, @fileNamePattern, @extension,
                @minSizeBytes, @maxSizeBytes, @hash, @hashType,
                @category, @displayName, @description, @riskLevel, @icon,
                @priority, @isEnabled, @isCaseSensitive, @source,
                @createdAt, @updatedAt
            );
            SELECT last_insert_rowid();";
        
        AddRuleParameters(cmd, rule);
        
        var id = Convert.ToInt32(await cmd.ExecuteScalarAsync());
        await ReloadRulesAsync();
        
        _logger.LogInformation("添加文件识别规则: {RuleName} (ID: {Id})", rule.RuleName, id);
        return id;
    }

    public async Task UpdateRuleAsync(FileIdentificationRule rule)
    {
        using var conn = new SQLiteConnection(_connectionString);
        await conn.OpenAsync();
        
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
            UPDATE FileIdentificationRules SET
                RuleName = @ruleName, RuleType = @ruleType,
                PathPattern = @pathPattern, FileNamePattern = @fileNamePattern,
                Extension = @extension, MinSizeBytes = @minSizeBytes,
                MaxSizeBytes = @maxSizeBytes, Hash = @hash, HashType = @hashType,
                Category = @category, DisplayName = @displayName,
                Description = @description, RiskLevel = @riskLevel, Icon = @icon,
                Priority = @priority, IsEnabled = @isEnabled,
                IsCaseSensitive = @isCaseSensitive, Source = @source,
                UpdatedAt = @updatedAt
            WHERE Id = @id";
        
        cmd.Parameters.AddWithValue("@id", rule.Id);
        AddRuleParameters(cmd, rule);
        
        await cmd.ExecuteNonQueryAsync();
        await ReloadRulesAsync();
        
        _logger.LogInformation("更新文件识别规则: {RuleName} (ID: {Id})", rule.RuleName, rule.Id);
    }

    public async Task DeleteRuleAsync(int ruleId)
    {
        using var conn = new SQLiteConnection(_connectionString);
        await conn.OpenAsync();
        
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "DELETE FROM FileIdentificationRules WHERE Id = @id";
        cmd.Parameters.AddWithValue("@id", ruleId);
        
        await cmd.ExecuteNonQueryAsync();
        await ReloadRulesAsync();
        
        _logger.LogInformation("删除文件识别规则: ID={Id}", ruleId);
    }

    public async Task<List<FileIdentificationRule>> GetAllRulesAsync()
    {
        var rules = new List<FileIdentificationRule>();
        
        using var conn = new SQLiteConnection(_connectionString);
        await conn.OpenAsync();
        
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT * FROM FileIdentificationRules ORDER BY Priority DESC, Id";
        
        using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            rules.Add(ReadRule(reader));
        }
        
        return rules;
    }

    public async Task<List<FileIdentificationRule>> GetEnabledRulesAsync()
    {
        if (_cachedRules != null && DateTime.Now - _lastCacheUpdate < _cacheExpiry)
            return _cachedRules.Where(r => r.IsEnabled).ToList();
        
        await ReloadRulesAsync();
        return _cachedRules!.Where(r => r.IsEnabled).ToList();
    }

    public async Task ReloadRulesAsync()
    {
        _cachedRules = await GetAllRulesAsync();
        _lastCacheUpdate = DateTime.Now;
        _logger.LogInformation("加载文件识别规则: {Count} 条", _cachedRules.Count);
        
        // 输出规则详情用于调试
        foreach (var rule in _cachedRules.Take(5))
        {
            _logger.LogDebug("规则: {RuleName}, 类型: {RuleType}, 模式: {Pattern}", 
                rule.RuleName, rule.RuleType, rule.PathPattern ?? rule.FileNamePattern ?? rule.Extension);
        }
    }

    private async Task<FileIdentificationResult?> GetExtensionBasedResultAsync(string extension)
    {
        if (string.IsNullOrEmpty(extension)) return null;
        
        extension = extension.ToLowerInvariant();
        if (!extension.StartsWith(".")) extension = "." + extension;
        
        try
        {
            using var conn = new SQLiteConnection(_connectionString);
            await conn.OpenAsync();
            
            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
                SELECT Category, DisplayName, Description, RiskLevel, Icon
                FROM FileTypes WHERE Extension = @ext";
            cmd.Parameters.AddWithValue("@ext", extension);
            
            using var reader = await cmd.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                return new FileIdentificationResult
                {
                    Category = reader.GetString(0),
                    DisplayName = reader.GetString(1),
                    Description = reader.IsDBNull(2) ? string.Empty : reader.GetString(2),
                    RiskLevel = reader.IsDBNull(3) ? "Low" : reader.GetString(3),
                    Icon = reader.IsDBNull(4) ? null : reader.GetString(4),
                    MatchSource = MatchSources.Extension
                };
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "扩展名查询失败: {Extension}", extension);
        }
        
        return null;
    }

    private void AddRuleParameters(SQLiteCommand cmd, FileIdentificationRule rule)
    {
        cmd.Parameters.AddWithValue("@ruleName", rule.RuleName);
        cmd.Parameters.AddWithValue("@ruleType", rule.RuleType);
        cmd.Parameters.AddWithValue("@pathPattern", rule.PathPattern ?? (object)DBNull.Value);
        cmd.Parameters.AddWithValue("@fileNamePattern", rule.FileNamePattern ?? (object)DBNull.Value);
        cmd.Parameters.AddWithValue("@extension", rule.Extension ?? (object)DBNull.Value);
        cmd.Parameters.AddWithValue("@minSizeBytes", rule.MinSizeBytes ?? (object)DBNull.Value);
        cmd.Parameters.AddWithValue("@maxSizeBytes", rule.MaxSizeBytes ?? (object)DBNull.Value);
        cmd.Parameters.AddWithValue("@hash", rule.Hash ?? (object)DBNull.Value);
        cmd.Parameters.AddWithValue("@hashType", rule.HashType);
        cmd.Parameters.AddWithValue("@category", rule.Category);
        cmd.Parameters.AddWithValue("@displayName", rule.DisplayName);
        cmd.Parameters.AddWithValue("@description", rule.Description ?? (object)DBNull.Value);
        cmd.Parameters.AddWithValue("@riskLevel", rule.RiskLevel);
        cmd.Parameters.AddWithValue("@icon", rule.Icon ?? (object)DBNull.Value);
        cmd.Parameters.AddWithValue("@priority", rule.Priority);
        cmd.Parameters.AddWithValue("@isEnabled", rule.IsEnabled ? 1 : 0);
        cmd.Parameters.AddWithValue("@isCaseSensitive", rule.IsCaseSensitive ? 1 : 0);
        cmd.Parameters.AddWithValue("@source", rule.Source);
        cmd.Parameters.AddWithValue("@createdAt", rule.CreatedAt.ToString("yyyy-MM-dd HH:mm:ss"));
        cmd.Parameters.AddWithValue("@updatedAt", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
    }

    private FileIdentificationRule ReadRule(System.Data.Common.DbDataReader reader)
    {
        return new FileIdentificationRule
        {
            Id = reader.GetInt32(0),
            RuleName = reader.GetString(1),
            RuleType = reader.GetString(2),
            PathPattern = reader.IsDBNull(3) ? null : reader.GetString(3),
            FileNamePattern = reader.IsDBNull(4) ? null : reader.GetString(4),
            Extension = reader.IsDBNull(5) ? null : reader.GetString(5),
            MinSizeBytes = reader.IsDBNull(6) ? null : reader.GetInt64(6),
            MaxSizeBytes = reader.IsDBNull(7) ? null : reader.GetInt64(7),
            Hash = reader.IsDBNull(8) ? null : reader.GetString(8),
            HashType = reader.IsDBNull(9) ? "MD5" : reader.GetString(9),
            Category = reader.GetString(10),
            DisplayName = reader.GetString(11),
            Description = reader.IsDBNull(12) ? null : reader.GetString(12),
            RiskLevel = reader.IsDBNull(13) ? "Low" : reader.GetString(13),
            Icon = reader.IsDBNull(14) ? null : reader.GetString(14),
            Priority = reader.GetInt32(15),
            IsEnabled = reader.GetBoolean(16),
            IsCaseSensitive = reader.GetBoolean(17),
            Source = reader.IsDBNull(18) ? "user" : reader.GetString(18),
            CreatedAt = reader.IsDBNull(19) ? DateTime.Now : reader.GetDateTime(19),
            UpdatedAt = reader.IsDBNull(20) ? DateTime.Now : reader.GetDateTime(20)
        };
    }
}
