using CleanTools.SDK.Services.FileService.Models;
using Microsoft.Extensions.Logging;

namespace CleanTools.SDK.Services.FileService.Internal;

/// <summary>
/// 错误处理器 - 负责错误分类、聚合和日志记录
/// </summary>
internal static class ErrorHandler
{
    /// <summary>
    /// 将异常分类为 ErrorCategory
    /// </summary>
    public static ErrorCategory CategorizeException(Exception ex)
    {
        return ex switch
        {
            UnauthorizedAccessException => ErrorCategory.PermissionDenied,
            IOException ioEx when IsFileLocked(ioEx) => ErrorCategory.FileInUse,
            FileNotFoundException => ErrorCategory.FileNotFound,
            DirectoryNotFoundException => ErrorCategory.FileNotFound,
            PathTooLongException => ErrorCategory.PathTooLong,
            _ => ErrorCategory.Unknown
        };
    }

    /// <summary>
    /// 检查 IOException 是否是文件锁定错误
    /// </summary>
    private static bool IsFileLocked(IOException ex)
    {
        // ERROR_SHARING_VIOLATION = 0x20
        // ERROR_LOCK_VIOLATION = 0x21
        var errorCode = ex.HResult & 0xFFFF;
        return errorCode == 0x20 || errorCode == 0x21;
    }

    /// <summary>
    /// 获取错误分类的友好描述
    /// </summary>
    public static string GetErrorDescription(ErrorCategory category)
    {
        return category switch
        {
            ErrorCategory.PermissionDenied => "权限被拒绝，需要管理员权限",
            ErrorCategory.FileInUse => "文件正在被其他程序使用",
            ErrorCategory.FileNotFound => "文件或目录不存在",
            ErrorCategory.PathTooLong => "路径过长",
            ErrorCategory.WhitelistProtected => "文件受白名单保护",
            ErrorCategory.Unknown => "未知错误",
            _ => "未知错误"
        };
    }

    /// <summary>
    /// 获取错误分类的建议操作
    /// </summary>
    public static string GetSuggestedAction(ErrorCategory category)
    {
        return category switch
        {
            ErrorCategory.PermissionDenied => "请以管理员身份运行程序，或检查文件权限",
            ErrorCategory.FileInUse => "请关闭正在使用该文件的程序后重试",
            ErrorCategory.FileNotFound => "文件可能已被删除或移动",
            ErrorCategory.PathTooLong => "请尝试缩短文件路径或使用短路径",
            ErrorCategory.WhitelistProtected => "如需删除，请先从白名单中移除该文件",
            ErrorCategory.Unknown => "请查看详细错误信息",
            _ => "请查看详细错误信息"
        };
    }

    /// <summary>
    /// 聚合错误结果
    /// </summary>
    public static Dictionary<ErrorCategory, List<string>> AggregateErrors(
        IEnumerable<DeleteItemResult> results)
    {
        var errors = new Dictionary<ErrorCategory, List<string>>();

        foreach (var result in results.Where(r => !r.Success && r.ErrorCategory.HasValue))
        {
            var category = result.ErrorCategory!.Value;
            if (!errors.ContainsKey(category))
            {
                errors[category] = new List<string>();
            }
            errors[category].Add(result.Path);
        }

        return errors;
    }

    /// <summary>
    /// 生成错误摘要报告
    /// </summary>
    public static string GenerateErrorSummary(Dictionary<ErrorCategory, List<string>> errorsByCategory)
    {
        if (errorsByCategory.Count == 0)
            return "没有错误";

        var lines = new List<string>();
        var totalErrors = errorsByCategory.Values.Sum(v => v.Count);

        lines.Add($"共 {totalErrors} 个文件操作失败：");

        foreach (var (category, paths) in errorsByCategory.OrderByDescending(kv => kv.Value.Count))
        {
            lines.Add($"  - {GetErrorDescription(category)}: {paths.Count} 个文件");
        }

        return string.Join(Environment.NewLine, lines);
    }

    /// <summary>
    /// 记录错误到日志
    /// </summary>
    public static void LogError(
        ILogger? logger,
        Exception ex,
        string path,
        string operation)
    {
        if (logger == null)
            return;

        var category = CategorizeException(ex);

        switch (category)
        {
            case ErrorCategory.PermissionDenied:
                logger.LogWarning("Permission denied for {Operation} on {Path}", operation, path);
                break;

            case ErrorCategory.FileInUse:
                logger.LogWarning("File in use during {Operation} on {Path}", operation, path);
                break;

            case ErrorCategory.FileNotFound:
                logger.LogDebug("File not found during {Operation} on {Path}", operation, path);
                break;

            case ErrorCategory.PathTooLong:
                logger.LogWarning("Path too long for {Operation} on {Path}", operation, path);
                break;

            default:
                logger.LogError(ex, "Unexpected error during {Operation} on {Path}", operation, path);
                break;
        }
    }

    /// <summary>
    /// 判断错误是否可重试
    /// </summary>
    public static bool IsRetryable(ErrorCategory category)
    {
        return category == ErrorCategory.FileInUse;
    }

    /// <summary>
    /// 判断错误是否应该尝试提权
    /// </summary>
    public static bool ShouldTryElevation(ErrorCategory category)
    {
        return category == ErrorCategory.PermissionDenied;
    }

    /// <summary>
    /// 创建错误结果
    /// </summary>
    public static DeleteItemResult CreateErrorResult(
        string path,
        long size,
        Exception ex)
    {
        return new DeleteItemResult
        {
            Path = path,
            Size = size,
            Success = false,
            ErrorCategory = CategorizeException(ex),
            ErrorMessage = ex.Message
        };
    }

    /// <summary>
    /// 创建错误结果
    /// </summary>
    public static DeleteItemResult CreateErrorResult(
        string path,
        long size,
        ErrorCategory category,
        string message)
    {
        return new DeleteItemResult
        {
            Path = path,
            Size = size,
            Success = false,
            ErrorCategory = category,
            ErrorMessage = message
        };
    }
}
