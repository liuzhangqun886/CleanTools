using System.Data.SQLite;
using Microsoft.Extensions.Logging;

namespace CleanTools.Plugins.RogueSoftware.Data;

/// <summary>
/// 流氓软件规则服务 - 从数据库加载检测规则
/// </summary>
public class RogueRuleService
{
    private readonly ILogger _logger;
    private readonly string _connectionString;
    
    private HashSet<string>? _folderPatterns;
    private HashSet<string>? _signatures;
    private HashSet<string>? _excludePaths;
    private HashSet<string>? _whitelist;
    private DateTime _lastLoadTime = DateTime.MinValue;
    private readonly TimeSpan _cacheExpiry = TimeSpan.FromMinutes(5);

    public RogueRuleService(ILogger logger, string databasePath)
    {
        _logger = logger;
        _connectionString = $"Data Source={databasePath};Version=3;";
        
        // 确保表存在并初始化数据
        InitializeDatabase();
    }

    /// <summary>
    /// 获取流氓软件目录特征列表
    /// </summary>
    public HashSet<string> GetFolderPatterns()
    {
        EnsureCacheValid();
        return _folderPatterns ?? new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>
    /// 获取数字签名黑名单
    /// </summary>
    public HashSet<string> GetSignatures()
    {
        EnsureCacheValid();
        return _signatures ?? new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>
    /// 获取排除路径列表
    /// </summary>
    public HashSet<string> GetExcludePaths()
    {
        EnsureCacheValid();
        return _excludePaths ?? new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>
    /// 获取白名单列表
    /// </summary>
    public HashSet<string> GetWhitelist()
    {
        EnsureCacheValid();
        return _whitelist ?? new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>
    /// 添加用户白名单
    /// </summary>
    public void AddToWhitelist(string path, string? description = null)
    {
        try
        {
            using var conn = new SQLiteConnection(_connectionString);
            conn.Open();
            
            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
                INSERT OR IGNORE INTO RogueWhitelist (PathPattern, Description, Source)
                VALUES (@path, @desc, 'user')";
            cmd.Parameters.AddWithValue("@path", path);
            cmd.Parameters.AddWithValue("@desc", description ?? $"用户添加: {DateTime.Now:yyyy-MM-dd}");
            cmd.ExecuteNonQuery();
            
            _whitelist?.Add(path);
            _logger.LogInformation("添加白名单: {Path}", path);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "添加白名单失败: {Path}", path);
        }
    }

    /// <summary>
    /// 重新加载规则
    /// </summary>
    public void ReloadRules()
    {
        _lastLoadTime = DateTime.MinValue;
        EnsureCacheValid();
    }

    private void EnsureCacheValid()
    {
        if (DateTime.Now - _lastLoadTime < _cacheExpiry && _folderPatterns != null)
            return;
        
        LoadAllRules();
    }

    private void LoadAllRules()
    {
        try
        {
            using var conn = new SQLiteConnection(_connectionString);
            conn.Open();

            _folderPatterns = LoadStringSet(conn, "SELECT FolderName FROM RogueFolderPatterns WHERE IsEnabled = 1");
            _signatures = LoadStringSet(conn, "SELECT SignatureName FROM RogueSignatures WHERE IsEnabled = 1");
            _excludePaths = LoadStringSet(conn, "SELECT PathPattern FROM RogueExcludePaths WHERE IsEnabled = 1");
            _whitelist = LoadStringSet(conn, "SELECT PathPattern FROM RogueWhitelist WHERE IsEnabled = 1");
            
            _lastLoadTime = DateTime.Now;
            
            _logger.LogInformation("加载流氓软件规则: 目录特征={Folders}, 签名={Signs}, 排除={Exclude}, 白名单={White}",
                _folderPatterns.Count, _signatures.Count, _excludePaths.Count, _whitelist.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "加载流氓软件规则失败");
            _folderPatterns ??= new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            _signatures ??= new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            _excludePaths ??= new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            _whitelist ??= new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        }
    }

    private HashSet<string> LoadStringSet(SQLiteConnection conn, string sql)
    {
        var result = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            var value = reader.GetString(0);
            if (!string.IsNullOrWhiteSpace(value))
                result.Add(value.Trim());
        }
        return result;
    }

    private void InitializeDatabase()
    {
        try
        {
            using var conn = new SQLiteConnection(_connectionString);
            conn.Open();

            // 确保表结构存在（数据库已包含规则数据，无需初始化）
            CreateTables(conn);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "初始化流氓软件规则数据库失败");
        }
    }

    private void CreateTables(SQLiteConnection conn)
    {
        var sql = @"
            CREATE TABLE IF NOT EXISTS RogueFolderPatterns (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                FolderName TEXT NOT NULL UNIQUE,
                DisplayName TEXT,
                Description TEXT,
                RiskLevel TEXT DEFAULT 'High',
                Category TEXT DEFAULT 'Rogue',
                Source TEXT DEFAULT 'builtin',
                IsEnabled INTEGER DEFAULT 1,
                CreatedAt TEXT DEFAULT CURRENT_TIMESTAMP,
                UpdatedAt TEXT DEFAULT CURRENT_TIMESTAMP
            );

            CREATE TABLE IF NOT EXISTS RogueSignatures (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                SignatureName TEXT NOT NULL UNIQUE,
                DisplayName TEXT,
                Description TEXT,
                RiskLevel TEXT DEFAULT 'High',
                Source TEXT DEFAULT 'builtin',
                IsEnabled INTEGER DEFAULT 1,
                CreatedAt TEXT DEFAULT CURRENT_TIMESTAMP,
                UpdatedAt TEXT DEFAULT CURRENT_TIMESTAMP
            );

            CREATE TABLE IF NOT EXISTS RogueExcludePaths (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                PathPattern TEXT NOT NULL UNIQUE,
                Description TEXT,
                Source TEXT DEFAULT 'builtin',
                IsEnabled INTEGER DEFAULT 1,
                CreatedAt TEXT DEFAULT CURRENT_TIMESTAMP
            );

            CREATE TABLE IF NOT EXISTS RogueWhitelist (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                PathPattern TEXT NOT NULL UNIQUE,
                Description TEXT,
                Source TEXT DEFAULT 'user',
                IsEnabled INTEGER DEFAULT 1,
                CreatedAt TEXT DEFAULT CURRENT_TIMESTAMP
            );

            CREATE INDEX IF NOT EXISTS idx_rogue_folder_enabled ON RogueFolderPatterns(IsEnabled);
            CREATE INDEX IF NOT EXISTS idx_rogue_signature_enabled ON RogueSignatures(IsEnabled);

            CREATE TABLE IF NOT EXISTS RogueMetadata (
                Key TEXT PRIMARY KEY,
                Value TEXT,
                UpdatedAt TEXT DEFAULT CURRENT_TIMESTAMP
            );
        ";

        using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        cmd.ExecuteNonQuery();
    }
}
