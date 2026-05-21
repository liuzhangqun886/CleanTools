using CleanTools.Core.Services.Everything;
using System.Windows;
using System.Windows.Input;

namespace CleanTools.UI.Views.Windows;

/// <summary>
/// Everything 加载等待对话框
/// </summary>
public partial class EverythingLoadingDialog : Window
{
    private readonly EverythingGuideService _guideService;
    private bool _isReady;

    public EverythingLoadingDialog(EverythingGuideService guideService)
    {
        InitializeComponent();
        _guideService = guideService;

        Loaded += async (s, e) => await WaitForEverythingAsync();
    }

    private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.LeftButton == MouseButtonState.Pressed)
        {
            DragMove();
        }
    }

    private async Task WaitForEverythingAsync()
    {
        // 首先尝试启动 Everything
        UpdateStatus("正在启动 Everything...");

        var started = _guideService.TryStartEverything();
        if (!started)
        {
            UpdateStatus("启动失败，正在重试...");
            await Task.Delay(1000);
            started = _guideService.TryStartEverything();
        }

        if (!started)
        {
            UpdateStatus("Everything 启动失败");
            await Task.Delay(2000);
            _isReady = false;
            DialogResult = false;
            Close();
            return;
        }

        // 等待 Everything 就绪
        UpdateStatus("正在加载数据库...");

        var progress = new Progress<string>(msg => UpdateStatus(msg));
        _isReady = await _guideService.WaitForReadyAsync(60, progress);

        if (_isReady)
        {
            UpdateStatus("初始化完成");
            await Task.Delay(500);
            DialogResult = true;
        }
        else
        {
            UpdateStatus("加载超时，请稍后重试");
            await Task.Delay(2000);
            DialogResult = false;
        }

        Close();
    }

    private void UpdateStatus(string status)
    {
        Dispatcher.Invoke(() => StatusText.Text = status);
    }

    /// <summary>
    /// 是否成功就绪
    /// </summary>
    public bool IsReady => _isReady;

    // 禁止通过 Alt+F4 关闭
    protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
    {
        if (!_isReady && DialogResult != false)
        {
            e.Cancel = true;
        }
        base.OnClosing(e);
    }
}
