using Microsoft.Extensions.Logging;
using System.Diagnostics;

namespace CleanTools.Core.Services.Everything;

/// <summary>
/// Everything 引导服务 - 帮助用户安装和配置 Everything
/// </summary>
public class EverythingGuideService
{
    private readonly ILogger<EverythingGuideService> _logger;
    private readonly EverythingChecker _checker;

    public EverythingGuideService(
        ILogger<EverythingGuideService> logger,
        EverythingChecker checker)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _checker = checker ?? throw new ArgumentNullException(nameof(checker));
    }

    /// <summary>
    /// 检查并引导用户
    /// </summary>
    /// <returns>是否需要用户操作</returns>
    public (bool NeedsAction, string Message, EverythingGuideAction Action) CheckAndGuide()
    {
        var status = _checker.CheckStatus();

        return status.OverallStatus switch
        {
            EverythingOverallStatus.Ready => 
                (false, "Everything 已就绪", EverythingGuideAction.None),

            EverythingOverallStatus.NotInstalled => 
                (true, 
                 "CleanTools 需要 Everything 才能提供极速文件搜索功能。\n\n" +
                 "Everything 是一款免费、轻量级的文件搜索工具，提供毫秒级全盘搜索。\n\n" +
                 "是否现在下载并安装 Everything？",
                 EverythingGuideAction.Install),

            EverythingOverallStatus.NotRunning => 
                (true,
                 "Everything 已安装但未运行。\n\n" +
                 "CleanTools 需要 Everything 在后台运行才能工作。\n\n" +
                 "是否现在启动 Everything？",
                 EverythingGuideAction.Start),

            EverythingOverallStatus.DatabaseNotLoaded => 
                (true,
                 "Everything 正在加载数据库...\n\n" +
                 "首次运行时，Everything 需要几分钟来索引您的文件。\n" +
                 "索引完成后 CleanTools 即可使用。\n\n" +
                 "请稍候片刻。",
                 EverythingGuideAction.Wait),

            EverythingOverallStatus.Error => 
                (true,
                 $"检查 Everything 状态时出错:\n{status.ErrorMessage}\n\n" +
                 "请确保 Everything 已正确安装。",
                 EverythingGuideAction.Troubleshoot),

            _ => 
                (true, "未知状态", EverythingGuideAction.Troubleshoot)
        };
    }

    /// <summary>
    /// 打开 Everything 下载页面
    /// </summary>
    public void OpenDownloadPage()
    {
        try
        {
            var downloadInfo = _checker.GetDownloadInfo();
            
            Process.Start(new ProcessStartInfo
            {
                FileName = downloadInfo.DownloadPageUrl,
                UseShellExecute = true
            });

            _logger.LogInformation("已打开 Everything 下载页面");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "打开下载页面失败");
            throw;
        }
    }

    /// <summary>
    /// 尝试启动 Everything
    /// </summary>
    public bool TryStartEverything()
    {
        try
        {
            var success = _checker.TryStartEverything();
            
            if (success)
            {
                _logger.LogInformation("已启动 Everything");
            }
            else
            {
                _logger.LogWarning("启动 Everything 失败");
            }

            return success;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "启动 Everything 时出错");
            return false;
        }
    }

    /// <summary>
    /// 获取安装指南 URL
    /// </summary>
    public string GetSetupGuideUrl()
    {
        return "https://github.com/yourname/cleantools/blob/main/Docs/User/Everything-Setup-Guide.md";
    }

    /// <summary>
    /// 打开安装指南
    /// </summary>
    public void OpenSetupGuide()
    {
        try
        {
            var guideUrl = GetSetupGuideUrl();
            
            Process.Start(new ProcessStartInfo
            {
                FileName = guideUrl,
                UseShellExecute = true
            });

            _logger.LogInformation("已打开安装指南");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "打开安装指南失败");
        }
    }

    /// <summary>
    /// 获取详细的状态报告
    /// </summary>
    public string GetDetailedStatusReport()
    {
        var status = _checker.CheckStatus();
        var downloadInfo = _checker.GetDownloadInfo();

        var report = $@"
=== Everything 状态报告 ===

整体状态: {status.GetStatusDescription()}
建议操作: {status.GetSuggestedAction()}

详细信息:
- 已安装: {(status.IsInstalled ? "是" : "否")}
- 进程运行: {(status.IsProcessRunning ? "是" : "否")}
- 数据库加载: {(status.IsDatabaseLoaded ? "是" : "否")}
- 版本: {status.Version ?? "未知"}
- 安装路径: {status.InstallPath ?? "未找到"}

下载信息:
- 官网: {downloadInfo.OfficialWebsite}
- 下载页面: {downloadInfo.DownloadPageUrl}
- 最低版本: {downloadInfo.MinimumVersion}
- 推荐版本: {downloadInfo.RecommendedVersion}

===========================
";

        return report;
    }

    /// <summary>
    /// 等待 Everything 就绪
    /// </summary>
    /// <param name="timeoutSeconds">超时时间（秒）</param>
    /// <param name="progress">进度报告</param>
    /// <returns>是否成功</returns>
    public async Task<bool> WaitForReadyAsync(
        int timeoutSeconds = 60,
        IProgress<string>? progress = null)
    {
        var startTime = DateTime.Now;
        var checkInterval = TimeSpan.FromSeconds(2);

        while ((DateTime.Now - startTime).TotalSeconds < timeoutSeconds)
        {
            var status = _checker.CheckStatus();

            if (status.IsReady)
            {
                progress?.Report("Everything 已就绪");
                return true;
            }

            var elapsed = (int)(DateTime.Now - startTime).TotalSeconds;
            var remaining = timeoutSeconds - elapsed;

            progress?.Report(
                $"{status.GetStatusDescription()} - 等待中... ({remaining} 秒)");

            await Task.Delay(checkInterval);
        }

        progress?.Report("等待超时");
        return false;
    }
}

/// <summary>
/// Everything 引导操作
/// </summary>
public enum EverythingGuideAction
{
    /// <summary>
    /// 无需操作
    /// </summary>
    None,

    /// <summary>
    /// 需要安装
    /// </summary>
    Install,

    /// <summary>
    /// 需要启动
    /// </summary>
    Start,

    /// <summary>
    /// 需要等待
    /// </summary>
    Wait,

    /// <summary>
    /// 需要排查问题
    /// </summary>
    Troubleshoot
}
