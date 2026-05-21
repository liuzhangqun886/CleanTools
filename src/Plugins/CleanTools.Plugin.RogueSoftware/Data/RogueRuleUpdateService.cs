using System.Data.SQLite;
using System.Net.Http;
using System.Text;
using Microsoft.Extensions.Logging;

namespace CleanTools.Plugins.RogueSoftware.Data;

/// <summary>
/// 流氓软件规则更新服务 - 从 Gitee 仓库下载最新规则
/// </summary>
public class RogueRuleUpdateService
{
    private readonly ILogger _logger;
    private readonly string _connectionString;
    private readonly HttpClient _httpClient;

    // Gitee 仓库原始文件地址
    private const string GiteeBaseUrl = "https://gitee.com/softcnkiller/data/raw/master/";
    private const string FolderUrl = GiteeBaseUrl + "folder.txt";
    private const string SignUrl = GiteeBaseUrl + "sign.txt";
    private const string WhitePathUrl = GiteeBaseUrl + "whitepath.txt";

    public RogueRuleUpdateService(ILogger logger, string databasePath)
    {
        _logger = logger;
        _connectionString = $"Data Source={databasePath};Version=3;";
        _httpClient = new HttpClient
        {
            Timeout = TimeSpan.FromSeconds(30)
        };
        // 注册 GBK 编码支持
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
    }

    /// <summary>
    /// 更新结果
    /// </summary>
    public class UpdateResult
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public int FolderPatternsCount { get; set; }
        public int SignaturesCount { get; set; }
        public int WhitelistCount { get; set; }
        public Exception? Error { get; set; }
    }

    /// <summary>
    /// 从 Gitee 更新所有规则
    /// </summary>
    public async Task<UpdateResult> UpdateFromGiteeAsync(IProgress<string>? progress = null, CancellationToken cancellationToken = default)
    {
        var result = new UpdateResult();

        try
        {
            progress?.Report("正在连接 Gitee 仓库...");
            _logger.LogInformation("开始从 Gitee 更新流氓软件规则");

            // 下载 folder.txt
            progress?.Report("正在下载目录特征列表...");
            var folderContent = await DownloadFileAsync(FolderUrl, cancellationToken);
            if (string.IsNullOrEmpty(folderContent))
            {
                result.Message = "下载 folder.txt 失败";
                return result;
            }

            // 下载 sign.txt
            progress?.Report("正在下载数字签名黑名单...");
            var signContent = await DownloadFileAsync(SignUrl, cancellationToken);
            if (string.IsNullOrEmpty(signContent))
            {
                result.Message = "下载 sign.txt 失败";
                return result;
            }

            // 下载 whitepath.txt
            progress?.Report("正在下载白名单...");
            var whiteContent = await DownloadFileAsync(WhitePathUrl, cancellationToken);

            // 解析数据
            progress?.Report("正在解析数据...");
            var folders = ParseLines(folderContent);
            var signatures = ParseLines(signContent);
            var whitelist = ParseLines(whiteContent ?? "");

            _logger.LogInformation("下载完成: 目录特征={Folders}, 签名={Signs}, 白名单={White}",
                folders.Count, signatures.Count, whitelist.Count);

            // 验证数据有效性
            if (folders.Count < 100 || signatures.Count < 50)
            {
                result.Message = $"数据量异常 (目录:{folders.Count}, 签名:{signatures.Count})，可能下载不完整";
                _logger.LogWarning(result.Message);
                return result;
            }

            // 导入到数据库
            progress?.Report("正在导入数据库...");
            await ImportToDatabase(folders, signatures, whitelist, progress, cancellationToken);

            result.Success = true;
            result.FolderPatternsCount = folders.Count;
            result.SignaturesCount = signatures.Count;
            result.WhitelistCount = whitelist.Count;
            result.Message = $"更新成功！目录特征: {folders.Count}, 签名黑名单: {signatures.Count}, 白名单: {whitelist.Count}";

            _logger.LogInformation("流氓软件规则更新完成: {Message}", result.Message);
        }
        catch (OperationCanceledException)
        {
            result.Message = "更新已取消";
            _logger.LogInformation("用户取消更新");
        }
        catch (Exception ex)
        {
            result.Error = ex;
            result.Message = $"更新失败: {ex.Message}";
            _logger.LogError(ex, "更新流氓软件规则失败");
        }

        return result;
    }

    /// <summary>
    /// 从本地文件导入规则（用于离线导入）
    /// </summary>
    public async Task<UpdateResult> ImportFromLocalFilesAsync(
        string folderFilePath,
        string signFilePath,
        string? whiteFilePath = null,
        IProgress<string>? progress = null)
    {
        var result = new UpdateResult();

        try
        {
            progress?.Report("正在读取本地文件...");

            // 读取文件（支持 GBK 和 UTF-8）
            var folderContent = await ReadLocalFileAsync(folderFilePath);
            var signContent = await ReadLocalFileAsync(signFilePath);
            var whiteContent = whiteFilePath != null ? await ReadLocalFileAsync(whiteFilePath) : "";

            var folders = ParseLines(folderContent);
            var signatures = ParseLines(signContent);
            var whitelist = ParseLines(whiteContent);

            _logger.LogInformation("本地文件读取完成: 目录特征={Folders}, 签名={Signs}, 白名单={White}",
                folders.Count, signatures.Count, whitelist.Count);

            progress?.Report("正在导入数据库...");
            await ImportToDatabase(folders, signatures, whitelist, progress);

            result.Success = true;
            result.FolderPatternsCount = folders.Count;
            result.SignaturesCount = signatures.Count;
            result.WhitelistCount = whitelist.Count;
            result.Message = $"导入成功！目录特征: {folders.Count}, 签名黑名单: {signatures.Count}, 白名单: {whitelist.Count}";
        }
        catch (Exception ex)
        {
            result.Error = ex;
            result.Message = $"导入失败: {ex.Message}";
            _logger.LogError(ex, "从本地文件导入规则失败");
        }

        return result;
    }

    private async Task<string?> DownloadFileAsync(string url, CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await _httpClient.GetAsync(url, cancellationToken);
            response.EnsureSuccessStatusCode();

            var bytes = await response.Content.ReadAsByteArrayAsync(cancellationToken);

            // 尝试检测编码（Gitee 上的文件可能是 UTF-8 或 GBK）
            var content = TryDecodeContent(bytes);
            return content;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "下载文件失败: {Url}", url);
            return null;
        }
    }

    private async Task<string> ReadLocalFileAsync(string filePath)
    {
        var bytes = await File.ReadAllBytesAsync(filePath);
        return TryDecodeContent(bytes);
    }

    private string TryDecodeContent(byte[] bytes)
    {
        // 检测 BOM
        if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
        {
            return Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3);
        }

        // 尝试 UTF-8
        try
        {
            var utf8 = new UTF8Encoding(false, true);
            return utf8.GetString(bytes);
        }
        catch
        {
            // 回退到 GBK
            var gbk = Encoding.GetEncoding("GBK");
            return gbk.GetString(bytes);
        }
    }


    private List<string> ParseLines(string content)
    {
        var result = new List<string>();
        if (string.IsNullOrEmpty(content)) return result;

        var lines = content.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
        foreach (var line in lines)
        {
            var trimmed = line.Trim();
            // 跳过空行和注释
            if (string.IsNullOrEmpty(trimmed) || trimmed.StartsWith("#") || trimmed.StartsWith("//"))
                continue;
            result.Add(trimmed);
        }
        return result;
    }

    private async Task ImportToDatabase(
        List<string> folders,
        List<string> signatures,
        List<string> whitelist,
        IProgress<string>? progress = null,
        CancellationToken cancellationToken = default)
    {
        await using var conn = new SQLiteConnection(_connectionString);
        await conn.OpenAsync(cancellationToken);

        using var transaction = conn.BeginTransaction();

        try
        {
            // 清空旧的在线数据（保留用户数据）
            progress?.Report("清理旧数据...");
            await ExecuteNonQueryAsync(conn, "DELETE FROM RogueFolderPatterns WHERE Source = 'online'", transaction);
            await ExecuteNonQueryAsync(conn, "DELETE FROM RogueSignatures WHERE Source = 'online'", transaction);
            await ExecuteNonQueryAsync(conn, "DELETE FROM RogueWhitelist WHERE Source = 'online'", transaction);

            // 导入目录特征
            progress?.Report($"导入目录特征 ({folders.Count} 条)...");
            var folderCmd = conn.CreateCommand();
            folderCmd.Transaction = transaction;
            folderCmd.CommandText = @"
                INSERT OR REPLACE INTO RogueFolderPatterns (FolderName, Source, IsEnabled, UpdatedAt)
                VALUES (@name, 'online', 1, datetime('now'))";
            var folderParam = folderCmd.Parameters.Add("@name", System.Data.DbType.String);

            int count = 0;
            foreach (var folder in folders)
            {
                if (cancellationToken.IsCancellationRequested) break;
                folderParam.Value = folder;
                await folderCmd.ExecuteNonQueryAsync(cancellationToken);
                count++;
                if (count % 100 == 0)
                    progress?.Report($"导入目录特征 ({count}/{folders.Count})...");
            }

            // 导入签名黑名单
            progress?.Report($"导入签名黑名单 ({signatures.Count} 条)...");
            var signCmd = conn.CreateCommand();
            signCmd.Transaction = transaction;
            signCmd.CommandText = @"
                INSERT OR REPLACE INTO RogueSignatures (SignatureName, Source, IsEnabled, UpdatedAt)
                VALUES (@name, 'online', 1, datetime('now'))";
            var signParam = signCmd.Parameters.Add("@name", System.Data.DbType.String);

            count = 0;
            foreach (var sign in signatures)
            {
                if (cancellationToken.IsCancellationRequested) break;
                signParam.Value = sign;
                await signCmd.ExecuteNonQueryAsync(cancellationToken);
                count++;
                if (count % 50 == 0)
                    progress?.Report($"导入签名黑名单 ({count}/{signatures.Count})...");
            }

            // 导入白名单
            if (whitelist.Count > 0)
            {
                progress?.Report($"导入白名单 ({whitelist.Count} 条)...");
                var whiteCmd = conn.CreateCommand();
                whiteCmd.Transaction = transaction;
                whiteCmd.CommandText = @"
                    INSERT OR IGNORE INTO RogueWhitelist (PathPattern, Source, IsEnabled)
                    VALUES (@path, 'online', 1)";
                var whiteParam = whiteCmd.Parameters.Add("@path", System.Data.DbType.String);

                foreach (var path in whitelist)
                {
                    if (cancellationToken.IsCancellationRequested) break;
                    whiteParam.Value = path;
                    await whiteCmd.ExecuteNonQueryAsync(cancellationToken);
                }
            }

            // 记录更新时间
            await ExecuteNonQueryAsync(conn, @"
                INSERT OR REPLACE INTO RogueMetadata (Key, Value)
                VALUES ('LastUpdateTime', datetime('now'))", transaction);

            await ExecuteNonQueryAsync(conn, $@"
                INSERT OR REPLACE INTO RogueMetadata (Key, Value)
                VALUES ('LastUpdateStats', 'Folders:{folders.Count},Signs:{signatures.Count},White:{whitelist.Count}')", transaction);

            transaction.Commit();
            progress?.Report("数据库更新完成！");
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    private async Task ExecuteNonQueryAsync(SQLiteConnection conn, string sql, SQLiteTransaction? transaction = null)
    {
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        if (transaction != null) cmd.Transaction = transaction;
        await cmd.ExecuteNonQueryAsync();
    }

    /// <summary>
    /// 获取上次更新时间
    /// </summary>
    public DateTime? GetLastUpdateTime()
    {
        try
        {
            using var conn = new SQLiteConnection(_connectionString);
            conn.Open();

            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT Value FROM RogueMetadata WHERE Key = 'LastUpdateTime'";
            var result = cmd.ExecuteScalar();
            if (result != null && DateTime.TryParse(result.ToString(), out var dt))
                return dt;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "获取上次更新时间失败");
        }
        return null;
    }

    /// <summary>
    /// 获取当前规则统计
    /// </summary>
    public (int folders, int signatures, int whitelist) GetRuleStats()
    {
        try
        {
            using var conn = new SQLiteConnection(_connectionString);
            conn.Open();

            int folders = GetCount(conn, "SELECT COUNT(*) FROM RogueFolderPatterns WHERE IsEnabled = 1");
            int signatures = GetCount(conn, "SELECT COUNT(*) FROM RogueSignatures WHERE IsEnabled = 1");
            int whitelist = GetCount(conn, "SELECT COUNT(*) FROM RogueWhitelist WHERE IsEnabled = 1");

            return (folders, signatures, whitelist);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "获取规则统计失败");
            return (0, 0, 0);
        }
    }

    private int GetCount(SQLiteConnection conn, string sql)
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        return Convert.ToInt32(cmd.ExecuteScalar());
    }

    public void Dispose()
    {
        _httpClient.Dispose();
    }
}
