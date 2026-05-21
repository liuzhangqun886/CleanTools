using System.Diagnostics;
using System.IO;
using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace CleanTools.UI.Services;

/// <summary>
/// 管理员服务客户端实现 - 通过临时文件与管理员进程通信
/// </summary>
public class AdminService : IAdminService, IDisposable
{
    private const string ServiceExeName = "CleanTools.AdminService.exe";
    private const int ProcessTimeoutMs = 60000; // 60秒超时

    private readonly ILogger<AdminService> _logger;
    private readonly JsonSerializerOptions _jsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        WriteIndented = true
    };

    public AdminService(ILogger<AdminService> logger)
    {
        _logger = logger;
    }

    public Task<bool> IsAvailableAsync()
    {
        // 检查服务程序是否存在
        var servicePath = GetServicePath();
        return Task.FromResult(File.Exists(servicePath));
    }

    public Task<bool> StartServiceAsync()
    {
        // 不需要预启动，每次删除时按需启动
        return Task.FromResult(true);
    }

    public Task StopServiceAsync()
    {
        // 不需要停止，进程执行完自动退出
        return Task.CompletedTask;
    }

    public async Task<AdminDeleteResult> DeleteAsync(
        IEnumerable<string> paths,
        bool moveToRecycleBin = true,
        IProgress<AdminDeleteProgress>? progress = null)
    {
        var pathList = paths.ToList();
        if (pathList.Count == 0)
        {
            return new AdminDeleteResult { Success = true };
        }

        var servicePath = GetServicePath();
        if (!File.Exists(servicePath))
        {
            _logger.LogError("管理员服务程序不存在: {Path}", servicePath);
            return new AdminDeleteResult
            {
                Success = false,
                ErrorMessage = "管理员服务程序不存在"
            };
        }

        // 创建临时请求文件
        var tempFile = Path.Combine(Path.GetTempPath(), $"CleanTools_AdminRequest_{Guid.NewGuid()}.json");
        
        try
        {
            // 写入请求
            var request = new DeleteRequest
            {
                Paths = pathList,
                MoveToRecycleBin = moveToRecycleBin
            };
            var requestJson = JsonSerializer.Serialize(request, _jsonOptions);
            await File.WriteAllTextAsync(tempFile, requestJson);

            _logger.LogInformation("启动管理员服务处理 {Count} 个文件", pathList.Count);

            // 启动管理员进程
            var startInfo = new ProcessStartInfo
            {
                FileName = servicePath,
                Arguments = $"\"{tempFile}\"",
                UseShellExecute = true,
                Verb = "runas", // 请求管理员权限
                CreateNoWindow = false,
                WindowStyle = ProcessWindowStyle.Hidden
            };

            using var process = Process.Start(startInfo);
            if (process == null)
            {
                _logger.LogError("无法启动管理员服务进程");
                return new AdminDeleteResult
                {
                    Success = false,
                    ErrorMessage = "无法启动管理员服务进程"
                };
            }

            // 等待进程完成
            var completed = await Task.Run(() => process.WaitForExit(ProcessTimeoutMs));
            if (!completed)
            {
                _logger.LogError("管理员服务执行超时");
                try { process.Kill(); } catch (Exception ex) { _logger.LogDebug(ex, "终止超时进程失败"); }
                return new AdminDeleteResult
                {
                    Success = false,
                    ErrorMessage = "管理员服务执行超时"
                };
            }

            if (process.ExitCode != 0)
            {
                _logger.LogWarning("管理员服务退出码: {ExitCode}", process.ExitCode);
            }

            // 读取响应
            if (!File.Exists(tempFile))
            {
                return new AdminDeleteResult
                {
                    Success = false,
                    ErrorMessage = "管理员服务未返回响应"
                };
            }

            var responseJson = await File.ReadAllTextAsync(tempFile);
            var response = JsonSerializer.Deserialize<DeleteResponse>(responseJson, _jsonOptions);
            
            if (response == null)
            {
                return new AdminDeleteResult
                {
                    Success = false,
                    ErrorMessage = "无法解析管理员服务响应"
                };
            }

            // 转换响应
            var result = new AdminDeleteResult
            {
                Success = response.Success,
                DeletedCount = response.DeletedCount,
                FailedCount = response.Results.Count(r => !r.Success),
                FreedSpace = response.FreedSpace,
                ErrorMessage = response.ErrorMessage
            };

            foreach (var item in response.Results)
            {
                result.Results.Add(new AdminDeleteItemResult
                {
                    Path = item.Path,
                    Success = item.Success,
                    Size = item.Size,
                    ErrorMessage = item.ErrorMessage
                });
            }

            _logger.LogInformation("管理员服务完成: 成功 {Success}, 失败 {Failed}", 
                result.DeletedCount, result.FailedCount);

            return result;
        }
        catch (System.ComponentModel.Win32Exception ex) when (ex.NativeErrorCode == 1223)
        {
            _logger.LogWarning("用户取消了管理员权限请求");
            return new AdminDeleteResult
            {
                Success = false,
                ErrorMessage = "用户取消了管理员权限请求"
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "管理员服务执行失败");
            return new AdminDeleteResult
            {
                Success = false,
                ErrorMessage = $"管理员服务执行失败: {ex.Message}"
            };
        }
        finally
        {
            // 清理临时文件
            try
            {
                if (File.Exists(tempFile))
                {
                    File.Delete(tempFile);
                }
            }
            catch (Exception ex)
            {
                _logger.LogDebug(ex, "清理临时文件失败: {Path}", tempFile);
            }
        }
    }

    private string GetServicePath()
    {
        var appDir = AppDomain.CurrentDomain.BaseDirectory;
        return Path.Combine(appDir, ServiceExeName);
    }

    public void Dispose()
    {
        // 无需清理
    }
}


/// <summary>
/// 删除请求
/// </summary>
internal class DeleteRequest
{
    public string RequestId { get; set; } = Guid.NewGuid().ToString();
    public List<string> Paths { get; set; } = new();
    public bool MoveToRecycleBin { get; set; } = true;
}

/// <summary>
/// 删除响应
/// </summary>
internal class DeleteResponse
{
    public string RequestId { get; set; } = string.Empty;
    public bool Success { get; set; }
    public int DeletedCount { get; set; }
    public long FreedSpace { get; set; }
    public List<DeleteItemResponse> Results { get; set; } = new();
    public string? ErrorMessage { get; set; }
}

/// <summary>
/// 单个项目删除响应
/// </summary>
internal class DeleteItemResponse
{
    public string Path { get; set; } = string.Empty;
    public bool Success { get; set; }
    public long Size { get; set; }
    public string? ErrorMessage { get; set; }
}
