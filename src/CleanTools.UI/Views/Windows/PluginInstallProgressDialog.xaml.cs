using System.Windows;

namespace CleanTools.UI.Views.Windows;

/// <summary>
/// 插件安装进度对话框
/// </summary>
public partial class PluginInstallProgressDialog : Window
{
    private readonly CancellationTokenSource _cts = new();

    public CancellationToken CancellationToken => _cts.Token;

    public PluginInstallProgressDialog()
    {
        InitializeComponent();
    }

    /// <summary>
    /// 更新进度
    /// </summary>
    public void UpdateProgress(string stage, int percentage, string? message)
    {
        Dispatcher.Invoke(() =>
        {
            StageText.Text = stage;
            ProgressBar.Value = percentage;
            PercentageText.Text = $"{percentage}%";
            if (!string.IsNullOrEmpty(message))
            {
                MessageText.Text = message;
            }
        });
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        _cts.Cancel();
        MessageText.Text = "正在取消...";
        CancelButton.IsEnabled = false;
    }

    protected override void OnClosed(EventArgs e)
    {
        _cts.Dispose();
        base.OnClosed(e);
    }
}
