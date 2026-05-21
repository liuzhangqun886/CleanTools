using System.Data.SQLite;
using System.Text.RegularExpressions;
using CleanTools.Core.Helpers;
using CleanTools.SDK.Abstractions;
using CleanTools.SDK.Interfaces;
using CleanTools.SDK.Models;
using Microsoft.Extensions.Logging;

namespace CleanTools.Core.Services;

/// <summary>
/// 白名单服务实现（简化版）
/// </summary>
public class WhitelistService : IWhitelistService
{
    private readonly string _connectionString;
    private readonly ILogger<WhitelistService> _logger;
    private List<WhitelistRule>? _cachedRules;
    private DateTime _lastCacheUpdate = DateTime.MinValue;

    public WhitelistService(ILogger<WhitelistService> logger)
    {
        // 使用统一的数据库路径帮助类
        _connectionString = DatabasePathHelper.GetSystemSqliteConnectionString();
        _logger = logger;
    }

    public async Task<bool> IsWhitelistedAsync(string filePath)
    {
        var rules = await GetEnabledRulesAsync();
        foreach (var rule in rules.OrderBy(r => r.Priority))
        {
            if (MatchRule(filePath, rule))
                return true;
        }
        return false;
    }

    public async Task<Dictionary<string, bool>> CheckFilesAsync(IEnumerable<string> filePaths)
    {
        var result = new Dictionary<string, bool>();
        var rules = await GetEnabledRulesAsync();
        foreach (var filePath in filePaths)
        {
            result[filePath] = rules.OrderBy(r => r.Priority).Any(r => MatchRule(filePath, r));
        }
        return result;
    }

    public async Task<List<CleanItem>> FilterWhitelistedItemsAsync(List<CleanItem> items)
    {
        var (filtered, _) = await FilterWhitelistedItemsWithCountAsync(items);
        return filtered;
    }

    /// <summary>
    /// 过滤白名单项目并返回过滤数量
    /// </summary>
    public async Task<(List<CleanItem> FilteredItems, int ExcludedCount)> FilterWhitelistedItemsWithCountAsync(List<CleanItem> items)
    {
        var filtered = new List<CleanItem>();
        var rules = await GetEnabledRulesAsync();
        var excludedCount = 0;
        
        foreach (var item in items)
        {
            if (!rules.OrderBy(r => r.Priority).Any(r => MatchRule(item.Path, r, item)))
            {
                filtered.Add(item);
            }
            else
            {
                excludedCount++;
            }
        }
        
        _logger.LogInformation("白名单过滤: 保护 {Protected} 项, 允许清理 {Allowed} 项", 
            excludedCount, filtered.Count);
        return (filtered, excludedCount);
    }

    public async Task<List<WhitelistRule>> GetEnabledRulesAsync()
    {
        if (_cachedRules != null && (DateTime.Now - _lastCacheUpdate).TotalMinutes < 5)
            return _cachedRules.Where(r => r.IsEnabled).ToList();
        
        await ReloadRulesAsync();
        return _cachedRules!.Where(r => r.IsEnabled).ToList();
    }

    public async Task<List<WhitelistRule>> GetAllRulesAsync()
    {
        var rules = new List<WhitelistRule>();
        using (var conn = new SQLiteConnection(_connectionString))
        {
            await conn.OpenAsync();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT * FROM WhitelistRules ORDER BY Priority, Id";
            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                rules.Add(new WhitelistRule
                {
                    Id = reader.GetInt32(0),
                    RuleName = reader.GetString(1),
                    RuleType = reader.GetString(2),
                    RulePattern = reader.GetString(3),
                    MinSizeBytes = reader.IsDBNull(4) ? null : reader.GetInt64(4),
                    MaxSizeBytes = reader.IsDBNull(5) ? null : reader.GetInt64(5),
                    MinAgeDays = reader.IsDBNull(6) ? null : reader.GetInt32(6),
                    MaxAgeDays = reader.IsDBNull(7) ? null : reader.GetInt32(7),
                    Category = reader.IsDBNull(8) ? null : reader.GetString(8),
                    Priority = reader.GetInt32(9),
                    IsEnabled = reader.GetBoolean(10)
                });
            }
        }
        return rules;
    }

    public async Task ReloadRulesAsync()
    {
        _cachedRules = await GetAllRulesAsync();
        _lastCacheUpdate = DateTime.Now;
        _logger.LogInformation("加载白名单规则: {Count} 条", _cachedRules.Count);
    }

    public async Task<Dictionary<string, int>> GetStatisticsAsync()
    {
        var stats = new Dictionary<string, int>();
        using (var conn = new SQLiteConnection(_connectionString))
        {
            await conn.OpenAsync();
            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = "SELECT COUNT(*) FROM WhitelistRules";
                stats["Total"] = Convert.ToInt32(await cmd.ExecuteScalarAsync());
            }
        }
        return stats;
    }

    // CRUD 操作
    public async Task<int> AddRuleAsync(WhitelistRule rule)
    {
        using var conn = new SQLiteConnection(_connectionString);
        await conn.OpenAsync();
        
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
            INSERT INTO WhitelistRules (
                RuleName, RuleType, RulePattern, MinSizeBytes, MaxSizeBytes, 
                MinAgeDays, MaxAgeDays, Category, Priority, IsEnabled,
                Description, Reason, IsCaseSensitive, MatchSubdirectories,
                CreatedAt, UpdatedAt, CreatedBy, Source
            ) VALUES (
                @ruleName, @ruleType, @rulePattern, @minSizeBytes, @maxSizeBytes,
                @minAgeDays, @maxAgeDays, @category, @priority, @isEnabled,
                @description, @reason, @isCaseSensitive, @matchSubdirectories,
                @createdAt, @updatedAt, @createdBy, @source
            );
            SELECT last_insert_rowid();";
        
        cmd.Parameters.AddWithValue("@ruleName", rule.RuleName);
        cmd.Parameters.AddWithValue("@ruleType", rule.RuleType);
        cmd.Parameters.AddWithValue("@rulePattern", rule.RulePattern);
        cmd.Parameters.AddWithValue("@minSizeBytes", rule.MinSizeBytes ?? (object)DBNull.Value);
        cmd.Parameters.AddWithValue("@maxSizeBytes", rule.MaxSizeBytes ?? (object)DBNull.Value);
        cmd.Parameters.AddWithValue("@minAgeDays", rule.MinAgeDays ?? (object)DBNull.Value);
        cmd.Parameters.AddWithValue("@maxAgeDays", rule.MaxAgeDays ?? (object)DBNull.Value);
        cmd.Parameters.AddWithValue("@category", rule.Category ?? (object)DBNull.Value);
        cmd.Parameters.AddWithValue("@priority", rule.Priority);
        cmd.Parameters.AddWithValue("@isEnabled", rule.IsEnabled ? 1 : 0);
        cmd.Parameters.AddWithValue("@description", rule.Description ?? (object)DBNull.Value);
        cmd.Parameters.AddWithValue("@reason", rule.Reason ?? (object)DBNull.Value);
        cmd.Parameters.AddWithValue("@isCaseSensitive", rule.IsCaseSensitive ? 1 : 0);
        cmd.Parameters.AddWithValue("@matchSubdirectories", rule.MatchSubdirectories ? 1 : 0);
        cmd.Parameters.AddWithValue("@createdAt", rule.CreatedAt.ToString("yyyy-MM-dd HH:mm:ss"));
        cmd.Parameters.AddWithValue("@updatedAt", rule.UpdatedAt.ToString("yyyy-MM-dd HH:mm:ss"));
        cmd.Parameters.AddWithValue("@createdBy", rule.CreatedBy ?? (object)DBNull.Value);
        cmd.Parameters.AddWithValue("@source", rule.Source);
        
        var id = Convert.ToInt32(await cmd.ExecuteScalarAsync());
        
        // 刷新缓存
        await ReloadRulesAsync();
        
        _logger.LogInformation("添加白名单规则: {RuleName} (ID: {Id})", rule.RuleName, id);
        return id;
    }

    public async Task UpdateRuleAsync(WhitelistRule rule)
    {
        using var conn = new SQLiteConnection(_connectionString);
        await conn.OpenAsync();
        
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
            UPDATE WhitelistRules SET
                RuleName = @ruleName,
                RuleType = @ruleType,
                RulePattern = @rulePattern,
                MinSizeBytes = @minSizeBytes,
                MaxSizeBytes = @maxSizeBytes,
                MinAgeDays = @minAgeDays,
                MaxAgeDays = @maxAgeDays,
                Category = @category,
                Priority = @priority,
                IsEnabled = @isEnabled,
                Description = @description,
                Reason = @reason,
                IsCaseSensitive = @isCaseSensitive,
                MatchSubdirectories = @matchSubdirectories,
                UpdatedAt = @updatedAt
            WHERE Id = @id";
        
        cmd.Parameters.AddWithValue("@id", rule.Id);
        cmd.Parameters.AddWithValue("@ruleName", rule.RuleName);
        cmd.Parameters.AddWithValue("@ruleType", rule.RuleType);
        cmd.Parameters.AddWithValue("@rulePattern", rule.RulePattern);
        cmd.Parameters.AddWithValue("@minSizeBytes", rule.MinSizeBytes ?? (object)DBNull.Value);
        cmd.Parameters.AddWithValue("@maxSizeBytes", rule.MaxSizeBytes ?? (object)DBNull.Value);
        cmd.Parameters.AddWithValue("@minAgeDays", rule.MinAgeDays ?? (object)DBNull.Value);
        cmd.Parameters.AddWithValue("@maxAgeDays", rule.MaxAgeDays ?? (object)DBNull.Value);
        cmd.Parameters.AddWithValue("@category", rule.Category ?? (object)DBNull.Value);
        cmd.Parameters.AddWithValue("@priority", rule.Priority);
        cmd.Parameters.AddWithValue("@isEnabled", rule.IsEnabled ? 1 : 0);
        cmd.Parameters.AddWithValue("@description", rule.Description ?? (object)DBNull.Value);
        cmd.Parameters.AddWithValue("@reason", rule.Reason ?? (object)DBNull.Value);
        cmd.Parameters.AddWithValue("@isCaseSensitive", rule.IsCaseSensitive ? 1 : 0);
        cmd.Parameters.AddWithValue("@matchSubdirectories", rule.MatchSubdirectories ? 1 : 0);
        cmd.Parameters.AddWithValue("@updatedAt", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
        
        await cmd.ExecuteNonQueryAsync();
        
        // 刷新缓存
        await ReloadRulesAsync();
        
        _logger.LogInformation("更新白名单规则: {RuleName} (ID: {Id})", rule.RuleName, rule.Id);
    }

    public async Task DeleteRuleAsync(int ruleId)
    {
        using var conn = new SQLiteConnection(_connectionString);
        await conn.OpenAsync();
        
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "DELETE FROM WhitelistRules WHERE Id = @id";
        cmd.Parameters.AddWithValue("@id", ruleId);
        
        await cmd.ExecuteNonQueryAsync();
        
        // 刷新缓存
        await ReloadRulesAsync();
        
        _logger.LogInformation("删除白名单规则: ID={Id}", ruleId);
    }

    public async Task ToggleRuleAsync(int ruleId, bool isEnabled)
    {
        using var conn = new SQLiteConnection(_connectionString);
        await conn.OpenAsync();
        
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "UPDATE WhitelistRules SET IsEnabled = @isEnabled, UpdatedAt = @updatedAt WHERE Id = @id";
        cmd.Parameters.AddWithValue("@id", ruleId);
        cmd.Parameters.AddWithValue("@isEnabled", isEnabled ? 1 : 0);
        cmd.Parameters.AddWithValue("@updatedAt", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
        
        await cmd.ExecuteNonQueryAsync();
        
        // 刷新缓存
        await ReloadRulesAsync();
        
        _logger.LogInformation("切换白名单规则状态: ID={Id}, IsEnabled={IsEnabled}", ruleId, isEnabled);
    }

    private bool MatchRule(string path, WhitelistRule rule, CleanItem? item = null)
    {
        try
        {
            path = ExpandEnvVars(path);
            var pattern = ExpandEnvVars(rule.RulePattern);
            
            // 根据规则类型选择匹配方式
            switch (rule.RuleType?.ToLowerInvariant())
            {
                case "path":
                    // 路径匹配：检查是否以模式开头（支持子目录）或完全匹配
                    var comparison = rule.IsCaseSensitive 
                        ? StringComparison.Ordinal 
                        : StringComparison.OrdinalIgnoreCase;
                    
                    if (rule.MatchSubdirectories)
                    {
                        // 匹配路径或其子目录
                        return path.Equals(pattern, comparison) || 
                               path.StartsWith(pattern + Path.DirectorySeparatorChar, comparison) ||
                               path.StartsWith(pattern + Path.AltDirectorySeparatorChar, comparison);
                    }
                    else
                    {
                        // 精确匹配
                        return path.Equals(pattern, comparison);
                    }
                    
                case "extension":
                    // 扩展名匹配
                    var ext = Path.GetExtension(path);
                    return ext.Equals(pattern, rule.IsCaseSensitive ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase);
                    
                case "regex":
                    // 正则表达式匹配
                    var options = rule.IsCaseSensitive ? RegexOptions.None : RegexOptions.IgnoreCase;
                    return Regex.IsMatch(path, pattern, options);
                    
                case "wildcard":
                    // 通配符匹配（转换为正则）
                    var regexPattern = "^" + Regex.Escape(pattern)
                        .Replace("\\*", ".*")
                        .Replace("\\?", ".") + "$";
                    var wildcardOptions = rule.IsCaseSensitive ? RegexOptions.None : RegexOptions.IgnoreCase;
                    return Regex.IsMatch(path, regexPattern, wildcardOptions);
                    
                default:
                    // 默认使用路径匹配
                    return path.Equals(pattern, StringComparison.OrdinalIgnoreCase) ||
                           path.StartsWith(pattern, StringComparison.OrdinalIgnoreCase);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "白名单规则匹配失败: {RuleName}, Pattern: {Pattern}", rule.RuleName, rule.RulePattern);
            return false;
        }
    }

    private string ExpandEnvVars(string path)
    {
        return path
            .Replace("%USERPROFILE%", Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), StringComparison.OrdinalIgnoreCase)
            .Replace("%TEMP%", Path.GetTempPath().TrimEnd('\\'), StringComparison.OrdinalIgnoreCase)
            .Replace("%APPDATA%", Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), StringComparison.OrdinalIgnoreCase)
            .Replace("%PROGRAMFILES%", Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), StringComparison.OrdinalIgnoreCase);
    }
}
