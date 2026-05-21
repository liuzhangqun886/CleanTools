using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CleanTools.Core.Services.Everything;
using Microsoft.Extensions.Logging;

namespace CleanTools.UI.ViewModels;

/// <summary>
/// Everything 引导对话框 ViewModel
/// </summary>
public partial class EverythingGuideViewModel : ObservableObject
{
    private readonly EverythingGuideService _guideService;
    private readonly ILogger<EverythingGuideViewModel> _logger;

    [ObservableProperty]
    private string _title = "Everything 状态检查";

    [ObservableProperty]
    private string _message = string.Empty;

    [ObservableProperty]
    private string _icon = "Alert";

    [ObservableProperty]
    private EverythingGuideAction _action;

    [ObservableProperty]
    private bool _isProcessing;

    [ObservableProperty]
    private string _statusMessage = string.Empty;

    [ObservableProperty]
    private bool _showProgress;

    [ObservableProperty]
    private bool _isReady;

    public event EventHandler? RequestClose;

    public EverythingGuideViewModel(
        EverythingGuideService guideService,
        ILogger<EverythingGuideViewModel> logger)
    {
        _guideService = guideService;
        _logger = logger;

        // 检查状态
        CheckStatus();
    }

    /// <summary>
    /// 检查 Everything 状态
    /// </summary>
    private void CheckStatus()
    {
        var (needsAction, message, action) = _guideService.CheckAndGuide();

        Message = message;
        Action = action;

        // 根据操作类型设置图标
        Icon = action switch
        {
            EverythingGuideAction.Install => "Download",
            EverythingGuideAction.Start => "Play",
            EverythingGuideAction.Wait => "ClockOutline",
            EverythingGuideAction.Troubleshoot => "AlertCircle",
            _ => "CheckCircle"
        };
    }

    /// <summary>
    /// 执行主要操作
    /// </summary>
    [RelayCommand]
    private async Task ExecuteActionAsync()
    {
        // 如果已就绪，直接关闭对话框
        if (Action == EverythingGuideAction.None)
        {
            RequestClose?.Invoke(this, EventArgs.Empty);
            return;
        }

        IsProcessing = true;

        try
        {
            switch (Action)
            {
                case EverythingGuideAction.Install:
                    await InstallEverythingAsync();
                    break;

                case EverythingGuideAction.Start:
                    await StartEverythingAsync();
                    break;

                case EverythingGuideAction.Wait:
                    await WaitForEverythingAsync();
                    break;

                case EverythingGuideAction.Troubleshoot:
                    OpenSetupGuide();
                    break;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "执行操作失败");
            StatusMessage = $"操作失败: {ex.Message}";
        }
        finally
        {
            IsProcessing = false;
        }
    }

    /// <summary>
    /// 安装 Everything
    /// </summary>
    private async Task InstallEverythingAsync()
    {
        StatusMessage = "正在打开下载页面...";
        _guideService.OpenDownloadPage();

        await Task.Delay(1000);
        StatusMessage = "请下载并安装 Everything，安装完成后点击\"重新检查\"";
    }

    /// <summary>
    /// 启动 Everything
    /// </summary>
    private async Task StartEverythingAsync()
    {
        StatusMessage = "正在启动 Everything...";

        await Task.Run(() =>
        {
            var success = _guideService.TryStartEverything();
            
            if (success)
            {
                StatusMessage = "Everything 已启动，正在等待就绪...";
            }
            else
            {
                StatusMessage = "启动失败，请手动启动 Everything";
            }
        });

        // 等待就绪
        if (StatusMessage.Contains("已启动"))
        {
            await WaitForEverythingAsync();
        }
    }

    /// <summary>
    /// 等待 Everything 就绪
    /// </summary>
    private async Task WaitForEverythingAsync()
    {
        ShowProgress = true;

        var progress = new Progress<string>(msg =>
        {
            StatusMessage = msg;
        });

        var success = await _guideService.WaitForReadyAsync(60, progress);

        ShowProgress = false;

        if (success)
        {
            StatusMessage = "✅ Everything 已就绪！";
            IsReady = true;
            await Task.Delay(1000);
            
            // 重新检查状态
            CheckStatus();
            
            // 如果确实就绪，关闭对话框
            if (Action == EverythingGuideAction.None)
            {
                RequestClose?.Invoke(this, EventArgs.Empty);
            }
        }
        else
        {
            StatusMessage = "⚠️ 等待超时，请检查 Everything 是否正常运行";
        }
    }

    /// <summary>
    /// 打开安装指南
    /// </summary>
    [RelayCommand]
    private void OpenSetupGuide()
    {
        _guideService.OpenSetupGuide();
        StatusMessage = "已打开安装指南";
    }

    /// <summary>
    /// 重新检查
    /// </summary>
    [RelayCommand]
    private void Recheck()
    {
        StatusMessage = "正在重新检查...";
        CheckStatus();
        StatusMessage = string.Empty;
    }

    /// <summary>
    /// 跳过检查
    /// </summary>
    [RelayCommand]
    private void Skip()
    {
        _logger.LogWarning("用户跳过了 Everything 检查");
    }
}
