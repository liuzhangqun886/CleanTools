using CleanTools.SDK.Models;

namespace CleanTools.PluginHost.Discovery;

/// <summary>
/// 插件清单验证器接口
/// </summary>
public interface IPluginManifestValidator
{
    /// <summary>
    /// 验证插件清单
    /// </summary>
    /// <param name="manifest">插件清单</param>
    /// <param name="pluginDirectory">插件目录</param>
    /// <returns>验证结果</returns>
    ValidationResult Validate(PluginManifest manifest, string pluginDirectory);

    /// <summary>
    /// 验证插件清单（异步）
    /// </summary>
    /// <param name="manifest">插件清单</param>
    /// <param name="pluginDirectory">插件目录</param>
    /// <returns>验证结果</returns>
    Task<ValidationResult> ValidateAsync(PluginManifest manifest, string pluginDirectory);
}

/// <summary>
/// 验证结果
/// </summary>
public class ValidationResult
{
    /// <summary>
    /// 是否有效（无错误级别的验证问题）
    /// </summary>
    public bool IsValid => !Errors.Any(e => e.Severity == ValidationSeverity.Error);

    /// <summary>
    /// 验证错误列表
    /// </summary>
    public List<ValidationError> Errors { get; init; } = new();

    /// <summary>
    /// 获取所有错误消息
    /// </summary>
    public IEnumerable<string> ErrorMessages => Errors
        .Where(e => e.Severity == ValidationSeverity.Error)
        .Select(e => e.Message);

    /// <summary>
    /// 获取所有警告消息
    /// </summary>
    public IEnumerable<string> WarningMessages => Errors
        .Where(e => e.Severity == ValidationSeverity.Warning)
        .Select(e => e.Message);

    /// <summary>
    /// 创建成功的验证结果
    /// </summary>
    public static ValidationResult Success() => new() { Errors = new List<ValidationError>() };

    /// <summary>
    /// 创建失败的验证结果
    /// </summary>
    public static ValidationResult Failure(params ValidationError[] errors) => new() { Errors = errors.ToList() };

    /// <summary>
    /// 创建失败的验证结果（单个错误）
    /// </summary>
    public static ValidationResult Failure(string field, string message) => new()
    {
        Errors = new List<ValidationError>
        {
            new() { Field = field, Message = message, Severity = ValidationSeverity.Error }
        }
    };
}

/// <summary>
/// 验证错误
/// </summary>
public class ValidationError
{
    /// <summary>
    /// 字段名称
    /// </summary>
    public required string Field { get; init; }

    /// <summary>
    /// 错误消息
    /// </summary>
    public required string Message { get; init; }

    /// <summary>
    /// 严重程度
    /// </summary>
    public ValidationSeverity Severity { get; init; } = ValidationSeverity.Error;

    /// <summary>
    /// 创建错误级别的验证错误
    /// </summary>
    public static ValidationError Error(string field, string message) => new()
    {
        Field = field,
        Message = message,
        Severity = ValidationSeverity.Error
    };

    /// <summary>
    /// 创建警告级别的验证错误
    /// </summary>
    public static ValidationError Warning(string field, string message) => new()
    {
        Field = field,
        Message = message,
        Severity = ValidationSeverity.Warning
    };

    public override string ToString() => $"[{Severity}] {Field}: {Message}";
}

/// <summary>
/// 验证严重程度
/// </summary>
public enum ValidationSeverity
{
    /// <summary>
    /// 错误 - 阻止加载
    /// </summary>
    Error,

    /// <summary>
    /// 警告 - 允许加载但记录警告
    /// </summary>
    Warning
}
