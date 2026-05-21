using System.Security.Principal;
using System.Text.Json;
using Microsoft.VisualBasic.FileIO;

namespace CleanTools.AdminService;

/// <summary>
/// 管理员服务 - 通过命令行参数接收删除请求
/// 使用方式: CleanTools.AdminService.exe [json文件路径]
/// </summary>
class Program
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        WriteIndented = true
    };

    static int Main(string[] args)
    {
        // 检查是否以管理员权限运行
        if (!IsRunningAsAdmin())
        {
            Console.Error.WriteLine("错误: 此服务需要管理员权限运行");
            return 1;
        }

        if (args.Length == 0)
        {
            Console.Error.WriteLine("用法: CleanTools.AdminService.exe <请求文件路径>");
            return 1;
        }

        var requestFile = args[0];
        if (!File.Exists(requestFile))
        {
            Console.Error.WriteLine($"错误: 请求文件不存在: {requestFile}");
            return 1;
        }

        try
        {
            // 读取请求
            var requestJson = File.ReadAllText(requestFile);
            var request = JsonSerializer.Deserialize<DeleteRequest>(requestJson, JsonOptions);
            
            if (request == null)
            {
                Console.Error.WriteLine("错误: 无效的请求格式");
                return 1;
            }

            // 处理删除请求
            var response = ProcessDeleteRequest(request);

            // 写入响应到同一文件
            var responseJson = JsonSerializer.Serialize(response, JsonOptions);
            File.WriteAllText(requestFile, responseJson);

            Console.WriteLine($"处理完成: 删除 {response.DeletedCount}/{request.Paths.Count} 项");
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"错误: {ex.Message}");
            return 1;
        }
    }

    private static bool IsRunningAsAdmin()
    {
        try
        {
            var identity = WindowsIdentity.GetCurrent();
            var principal = new WindowsPrincipal(identity);
            return principal.IsInRole(WindowsBuiltInRole.Administrator);
        }
        catch
        {
            return false;
        }
    }

    private static DeleteResponse ProcessDeleteRequest(DeleteRequest request)
    {
        var response = new DeleteResponse
        {
            RequestId = request.RequestId,
            Success = true
        };

        foreach (var path in request.Paths)
        {
            var result = new DeleteItemResult { Path = path };

            try
            {
                if (File.Exists(path))
                {
                    var fileInfo = new FileInfo(path);
                    result.Size = fileInfo.Length;

                    if (request.MoveToRecycleBin)
                    {
                        FileSystem.DeleteFile(path, UIOption.OnlyErrorDialogs, RecycleOption.SendToRecycleBin);
                    }
                    else
                    {
                        File.Delete(path);
                    }

                    result.Success = true;
                    response.DeletedCount++;
                    response.FreedSpace += result.Size;
                    Console.WriteLine($"已删除: {path}");
                }
                else if (Directory.Exists(path))
                {
                    result.Size = GetDirectorySize(path);

                    if (request.MoveToRecycleBin)
                    {
                        FileSystem.DeleteDirectory(path, UIOption.OnlyErrorDialogs, RecycleOption.SendToRecycleBin);
                    }
                    else
                    {
                        Directory.Delete(path, true);
                    }

                    result.Success = true;
                    response.DeletedCount++;
                    response.FreedSpace += result.Size;
                    Console.WriteLine($"已删除目录: {path}");
                }
                else
                {
                    result.Success = false;
                    result.ErrorMessage = "文件或目录不存在";
                    Console.WriteLine($"跳过（不存在）: {path}");
                }
            }
            catch (Exception ex)
            {
                result.Success = false;
                result.ErrorMessage = ex.Message;
                response.Success = false;
                Console.WriteLine($"删除失败: {path} - {ex.Message}");
            }

            response.Results.Add(result);
        }

        return response;
    }

    private static long GetDirectorySize(string path)
    {
        try
        {
            var dirInfo = new DirectoryInfo(path);
            return dirInfo.EnumerateFiles("*", System.IO.SearchOption.AllDirectories)
                .Sum(f => f.Length);
        }
        catch
        {
            return 0;
        }
    }
}

// 请求/响应模型
public class DeleteRequest
{
    public string RequestId { get; set; } = Guid.NewGuid().ToString();
    public List<string> Paths { get; set; } = new();
    public bool MoveToRecycleBin { get; set; } = true;
}

public class DeleteResponse
{
    public string RequestId { get; set; } = string.Empty;
    public bool Success { get; set; }
    public int DeletedCount { get; set; }
    public long FreedSpace { get; set; }
    public List<DeleteItemResult> Results { get; set; } = new();
    public string? ErrorMessage { get; set; }
}

public class DeleteItemResult
{
    public string Path { get; set; } = string.Empty;
    public bool Success { get; set; }
    public long Size { get; set; }
    public string? ErrorMessage { get; set; }
}
