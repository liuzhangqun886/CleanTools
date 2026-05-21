using System.Text.RegularExpressions;
using CleanTools.SDK.Models;
using Microsoft.Extensions.Logging;

namespace CleanTools.PluginHost.Discovery;

/// <summary>
/// 插件清单验证器实现
/// </summary>
public partial class PluginManifestValidator : IPluginManifestValidator
{
    private readonly ILogger<PluginManifestValidator> _logger;

    // 插件ID格式正则表达式: com.{author}.{type}.{name} 或 com.{author}.{name}
    [GeneratedRegex(@"^com\.[a-z0-9_-]+(\.[a-z0-9_-]+){1,3}$", RegexOptions.IgnoreCase)]
    private static partial Regex PluginIdRegex();

    // 版本格式正则表达式: SemVer (主.次.补丁)
    [GeneratedRegex(@"^\d+\.\d+(\.\d+)?$")]
    private static partial Regex VersionRegex();

    public PluginManifestValidator(ILogger<PluginManifestValidator> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// 验证插件清单
    /// </summary>
    public ValidationResult Validate(PluginManifest manifest, string pluginDirectory)
    {
        var errors = new List<ValidationError>();

        // 1. 验证必填字段
        ValidateRequiredFields(manifest, errors);

        // 2. 验证程序集存在性
        ValidateAssemblyExists(manifest, pluginDirectory, errors);

        // 3. 验证ID格式
        ValidateIdFormat(manifest, errors);

        // 4. 验证版本格式
        ValidateVersionFormat(manifest, errors);

        var result = new ValidationResult { Errors = errors };

        if (!result.IsValid)
        {
            _logger.LogWarning("插件清单验证失败: {PluginId}, 错误数: {ErrorCount}",
                manifest.Id ?? "(无ID)", errors.Count(e => e.Severity == ValidationSeverity.Error));
        }

        return result;
    }

    /// <summary>
    /// 验证插件清单（异步）
    /// </summary>
    public Task<ValidationResult> ValidateAsync(PluginManifest manifest, string pluginDirectory)
    {
        return Task.FromResult(Validate(manifest, pluginDirectory));
    }

    /// <summary>
    /// 验证必填字段
    /// </summary>
    private void ValidateRequiredFields(PluginManifest manifest, List<ValidationError> errors)
    {
        // ID
        if (string.IsNullOrWhiteSpace(manifest.Id))
        {
            errors.Add(ValidationError.Error("id", "插件ID不能为空"));
        }

        // Name
        if (string.IsNullOrWhiteSpace(manifest.Name))
        {
            errors.Add(ValidationError.Error("name", "插件名称不能为空"));
        }

        // Version
        if (string.IsNullOrWhiteSpace(manifest.Version))
        {
            errors.Add(ValidationError.Error("version", "插件版本不能为空"));
        }

        // Assembly.Main
        if (string.IsNullOrWhiteSpace(manifest.Assembly?.Main))
        {
            errors.Add(ValidationError.Error("assembly.main", "主程序集不能为空"));
        }

        // Assembly.EntryClass
        if (string.IsNullOrWhiteSpace(manifest.Assembly?.EntryClass))
        {
            errors.Add(ValidationError.Error("assembly.entryClass", "入口类不能为空"));
        }
    }

    /// <summary>
    /// 验证程序集存在性
    /// </summary>
    private void ValidateAssemblyExists(PluginManifest manifest, string pluginDirectory, List<ValidationError> errors)
    {
        if (string.IsNullOrWhiteSpace(manifest.Assembly?.Main))
        {
            return; // 已在必填字段验证中报告
        }

        var assemblyPath = Path.Combine(pluginDirectory, manifest.Assembly.Main);
        if (!File.Exists(assemblyPath))
        {
            errors.Add(ValidationError.Error("assembly.main", $"插件程序集不存在: {manifest.Assembly.Main}"));
        }
    }

    /// <summary>
    /// 验证ID格式
    /// </summary>
    private void ValidateIdFormat(PluginManifest manifest, List<ValidationError> errors)
    {
        if (string.IsNullOrWhiteSpace(manifest.Id))
        {
            return; // 已在必填字段验证中报告
        }

        if (!PluginIdRegex().IsMatch(manifest.Id))
        {
            errors.Add(ValidationError.Warning("id",
                $"插件ID格式不符合规范: {manifest.Id}（建议格式: com.{{author}}.{{type}}.{{name}}）"));
        }
    }

    /// <summary>
    /// 验证版本格式
    /// </summary>
    private void ValidateVersionFormat(PluginManifest manifest, List<ValidationError> errors)
    {
        if (string.IsNullOrWhiteSpace(manifest.Version))
        {
            return; // 已在必填字段验证中报告
        }

        if (!VersionRegex().IsMatch(manifest.Version))
        {
            errors.Add(ValidationError.Warning("version",
                $"插件版本格式不符合SemVer规范: {manifest.Version}（建议格式: 主.次.补丁）"));
        }
    }
}
