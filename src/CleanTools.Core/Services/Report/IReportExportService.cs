using CleanTools.SDK.Models;

namespace CleanTools.Core.Services.Report;

/// <summary>
/// 报告导出服务接口
/// </summary>
public interface IReportExportService
{
    /// <summary>
    /// 导出为 HTML 格式
    /// </summary>
    Task<string> ExportToHtmlAsync(CleanResult result, string? outputPath = null);

    /// <summary>
    /// 导出为 JSON 格式
    /// </summary>
    Task<string> ExportToJsonAsync(CleanResult result, string? outputPath = null);

    /// <summary>
    /// 导出为 CSV 格式
    /// </summary>
    Task<string> ExportToCsvAsync(CleanResult result, string? outputPath = null);

    /// <summary>
    /// 获取默认导出目录
    /// </summary>
    string GetDefaultExportDirectory();
}
