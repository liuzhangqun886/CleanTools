using System.IO;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using CleanTools.SDK.Models;
using Microsoft.Extensions.Logging;

namespace CleanTools.Core.Services.Report;

/// <summary>
/// 报告导出服务实现
/// </summary>
public class ReportExportService : IReportExportService
{
    private readonly ILogger<ReportExportService> _logger;
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public ReportExportService(ILogger<ReportExportService> logger)
    {
        _logger = logger;
    }

    public string GetDefaultExportDirectory()
    {
        var dir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
            "CleanTools",
            "Reports");

        if (!Directory.Exists(dir))
        {
            Directory.CreateDirectory(dir);
        }

        return dir;
    }

    public async Task<string> ExportToHtmlAsync(CleanResult result, string? outputPath = null)
    {
        var path = outputPath ?? Path.Combine(
            GetDefaultExportDirectory(),
            $"CleanReport_{DateTime.Now:yyyyMMdd_HHmmss}.html");

        var html = GenerateHtmlReport(result);
        await System.IO.File.WriteAllTextAsync(path, html, Encoding.UTF8);

        _logger.LogInformation("HTML 报告已导出: {Path}", path);
        return path;
    }

    public async Task<string> ExportToJsonAsync(CleanResult result, string? outputPath = null)
    {
        var path = outputPath ?? Path.Combine(
            GetDefaultExportDirectory(),
            $"CleanReport_{DateTime.Now:yyyyMMdd_HHmmss}.json");

        var reportData = new
        {
            GeneratedAt = DateTime.Now.ToString("O"),
            Summary = new
            {
                TotalItems = result.TotalItems,
                CleanedItems = result.CleanedItems,
                FailedItems = result.FailedItems.Count,
                SkippedItems = result.SkippedItems.Count,
                FreedSpaceBytes = result.FreedSpace,
                FreedSpaceFormatted = FormatSize(result.FreedSpace),
                Duration = result.Duration?.ToString(@"hh\:mm\:ss"),
                StartTime = result.StartTime?.ToString("O"),
                EndTime = result.EndTime?.ToString("O"),
                Status = result.Status.ToString(),
                Success = result.Success
            },
            SuccessItems = result.SuccessItems.Select(i => new
            {
                Path = i.Path,
                Name = i.Name,
                Size = i.Size,
                SizeFormatted = FormatSize(i.Size),
                Category = i.Category
            }),
            FailedItems = result.FailedItems.Select(i => new
            {
                Path = i.Path,
                Name = i.Name,
                Size = i.Size,
                Reason = result.FailureReasons.TryGetValue(i.Path, out var reason) ? reason : "未知原因"
            }),
            SkippedItems = result.SkippedItems.Select(i => new
            {
                Path = i.Path,
                Name = i.Name,
                Size = i.Size,
                Reason = result.FailureReasons.TryGetValue(i.Path, out var reason) ? reason : "跳过"
            })
        };

        var json = JsonSerializer.Serialize(reportData, JsonOptions);
        await System.IO.File.WriteAllTextAsync(path, json, Encoding.UTF8);

        _logger.LogInformation("JSON 报告已导出: {Path}", path);
        return path;
    }

    public async Task<string> ExportToCsvAsync(CleanResult result, string? outputPath = null)
    {
        var path = outputPath ?? Path.Combine(
            GetDefaultExportDirectory(),
            $"CleanReport_{DateTime.Now:yyyyMMdd_HHmmss}.csv");

        var sb = new StringBuilder();
        sb.AppendLine("状态,文件名,路径,大小,分类,原因");

        foreach (var item in result.SuccessItems)
        {
            sb.AppendLine($"成功,\"{EscapeCsv(item.Name)}\",\"{EscapeCsv(item.Path)}\",{item.Size},\"{item.Category}\",");
        }

        foreach (var item in result.FailedItems)
        {
            var reason = result.FailureReasons.TryGetValue(item.Path, out var r) ? r : "未知";
            sb.AppendLine($"失败,\"{EscapeCsv(item.Name)}\",\"{EscapeCsv(item.Path)}\",{item.Size},\"{item.Category}\",\"{EscapeCsv(reason)}\"");
        }

        foreach (var item in result.SkippedItems)
        {
            var reason = result.FailureReasons.TryGetValue(item.Path, out var r) ? r : "跳过";
            sb.AppendLine($"跳过,\"{EscapeCsv(item.Name)}\",\"{EscapeCsv(item.Path)}\",{item.Size},\"{item.Category}\",\"{EscapeCsv(reason)}\"");
        }

        await System.IO.File.WriteAllTextAsync(path, sb.ToString(), new UTF8Encoding(true));

        _logger.LogInformation("CSV 报告已导出: {Path}", path);
        return path;
    }

    private string GenerateHtmlReport(CleanResult result)
    {
        var successCount = result.SuccessItems.Count;
        var failedCount = result.FailedItems.Count;
        var skippedCount = result.SkippedItems.Count;

        return $@"<!DOCTYPE html>
<html lang=""zh-CN"">
<head>
    <meta charset=""UTF-8"">
    <meta name=""viewport"" content=""width=device-width, initial-scale=1.0"">
    <title>CleanTools 清理报告</title>
    <style>
        * {{ margin: 0; padding: 0; box-sizing: border-box; }}
        body {{ font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, sans-serif; background: #f5f5f5; color: #333; line-height: 1.6; }}
        .container {{ max-width: 1200px; margin: 0 auto; padding: 24px; }}
        .header {{ background: linear-gradient(135deg, #3B82F6, #2563EB); color: white; padding: 32px; border-radius: 16px; margin-bottom: 24px; }}
        .header h1 {{ font-size: 28px; margin-bottom: 8px; }}
        .header .time {{ opacity: 0.9; font-size: 14px; }}
        .card {{ background: white; border-radius: 12px; padding: 24px; margin-bottom: 16px; box-shadow: 0 2px 8px rgba(0,0,0,0.08); }}
        .card h2 {{ font-size: 18px; margin-bottom: 16px; display: flex; align-items: center; gap: 8px; }}
        .summary-grid {{ display: grid; grid-template-columns: repeat(auto-fit, minmax(200px, 1fr)); gap: 16px; }}
        .stat {{ background: #f8fafc; padding: 20px; border-radius: 12px; text-align: center; }}
        .stat .value {{ font-size: 32px; font-weight: bold; color: #3B82F6; }}
        .stat .label {{ font-size: 14px; color: #64748b; margin-top: 4px; }}
        .stat.success .value {{ color: #22C55E; }}
        .stat.error .value {{ color: #EF4444; }}
        .stat.warning .value {{ color: #F59E0B; }}
        table {{ width: 100%; border-collapse: collapse; font-size: 14px; }}
        th, td {{ padding: 12px; text-align: left; border-bottom: 1px solid #e5e7eb; }}
        th {{ background: #f8fafc; font-weight: 600; color: #475569; }}
        tr:hover {{ background: #f8fafc; }}
        .badge {{ display: inline-block; padding: 4px 8px; border-radius: 4px; font-size: 12px; font-weight: 500; }}
        .badge-success {{ background: #DCFCE7; color: #166534; }}
        .badge-error {{ background: #FEE2E2; color: #991B1B; }}
        .badge-warning {{ background: #FEF3C7; color: #92400E; }}
        .path {{ max-width: 400px; overflow: hidden; text-overflow: ellipsis; white-space: nowrap; color: #64748b; font-size: 12px; }}
        .footer {{ text-align: center; color: #94a3b8; font-size: 12px; margin-top: 32px; }}
        @media print {{ body {{ background: white; }} .card {{ box-shadow: none; border: 1px solid #e5e7eb; }} }}
    </style>
</head>
<body>
    <div class=""container"">
        <div class=""header"">
            <h1>CleanTools 清理报告</h1>
            <div class=""time"">生成时间: {DateTime.Now:yyyy-MM-dd HH:mm:ss}</div>
        </div>

        <div class=""card"">
            <h2>清理摘要</h2>
            <div class=""summary-grid"">
                <div class=""stat"">
                    <div class=""value"">{result.TotalItems}</div>
                    <div class=""label"">总文件数</div>
                </div>
                <div class=""stat success"">
                    <div class=""value"">{successCount}</div>
                    <div class=""label"">成功清理</div>
                </div>
                <div class=""stat error"">
                    <div class=""value"">{failedCount}</div>
                    <div class=""label"">清理失败</div>
                </div>
                <div class=""stat warning"">
                    <div class=""value"">{skippedCount}</div>
                    <div class=""label"">已跳过</div>
                </div>
                <div class=""stat"">
                    <div class=""value"">{FormatSize(result.FreedSpace)}</div>
                    <div class=""label"">释放空间</div>
                </div>
                <div class=""stat"">
                    <div class=""value"">{result.Duration?.ToString(@"mm\:ss") ?? "-"}</div>
                    <div class=""label"">耗时</div>
                </div>
            </div>
        </div>

        {(successCount > 0 ? GenerateItemsTable("成功清理", result.SuccessItems, "success", result.FailureReasons) : "")}
        {(failedCount > 0 ? GenerateItemsTable("清理失败", result.FailedItems, "error", result.FailureReasons) : "")}
        {(skippedCount > 0 ? GenerateItemsTable("已跳过", result.SkippedItems, "warning", result.FailureReasons) : "")}

        <div class=""footer"">
            <p>CleanTools - Windows 系统清理工具</p>
        </div>
    </div>
</body>
</html>";
    }

    private string GenerateItemsTable(string title, List<CleanItem> items, string badgeType, Dictionary<string, string> reasons)
    {
        if (items.Count == 0) return string.Empty;

        var badgeClass = badgeType switch
        {
            "success" => "badge-success",
            "error" => "badge-error",
            _ => "badge-warning"
        };

        var rows = new StringBuilder();
        foreach (var item in items.Take(100)) // 限制显示前 100 条
        {
            var reason = reasons.TryGetValue(item.Path, out var r) ? r : "";
            rows.AppendLine($@"
                <tr>
                    <td>{HtmlEncode(item.Name)}</td>
                    <td class=""path"" title=""{HtmlEncode(item.Path)}"">{HtmlEncode(item.Path)}</td>
                    <td>{FormatSize(item.Size)}</td>
                    <td>{HtmlEncode(item.Category)}</td>
                    <td>{(string.IsNullOrEmpty(reason) ? "-" : HtmlEncode(reason))}</td>
                </tr>");
        }

        var moreInfo = items.Count > 100 ? $"<p style=\"color:#64748b;font-size:12px;margin-top:8px;\">仅显示前 100 条，共 {items.Count} 条</p>" : "";

        return $@"
        <div class=""card"">
            <h2><span class=""badge {badgeClass}"">{title}</span> ({items.Count} 项)</h2>
            <table>
                <thead>
                    <tr>
                        <th>文件名</th>
                        <th>路径</th>
                        <th>大小</th>
                        <th>分类</th>
                        <th>备注</th>
                    </tr>
                </thead>
                <tbody>
                    {rows}
                </tbody>
            </table>
            {moreInfo}
        </div>";
    }

    private static string FormatSize(long bytes)
    {
        string[] sizes = { "B", "KB", "MB", "GB", "TB" };
        double len = bytes;
        int order = 0;
        while (len >= 1024 && order < sizes.Length - 1)
        {
            order++;
            len /= 1024;
        }
        return $"{len:0.##} {sizes[order]}";
    }

    private static string HtmlEncode(string text)
    {
        return System.Net.WebUtility.HtmlEncode(text ?? "");
    }

    private static string EscapeCsv(string text)
    {
        return (text ?? "").Replace("\"", "\"\"");
    }
}
