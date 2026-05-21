using CleanTools.UI.Helpers;
using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;

namespace CleanTools.UI.Views.Windows;

/// <summary>
/// Everything 安装引导对话框
/// </summary>
public partial class EverythingRequiredDialog : Window
{
    /// <summary>
    /// 安装是否成功
    /// </summary>
    public bool InstallSucceeded { get; private set; }

    public EverythingRequiredDialog()
    {
        InitializeComponent();
    }

    private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.LeftButton == MouseButtonState.Pressed)
        {
            DragMove();
        }
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e)
    {
        InstallSucceeded = false;
        DialogResult = false;
        Close();
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        InstallSucceeded = false;
        DialogResult = false;
        Close();
    }

    private async void InstallButton_Click(object sender, RoutedEventArgs e)
    {
        // 检查安装包
        var installerPath = EverythingHelper.GetInstallerPath();
        if (string.IsNullOrEmpty(installerPath))
        {
            ModernDialog.ShowError("错误", "未找到 Everything 安装包，请手动下载安装。");
            return;
        }
        
        // 切换到安装状态
        ShowInstallingState();
        
        try
        {
            var progress = new Progress<string>(msg => 
            {
                Dispatcher.Invoke(() => InstallStatusText.Text = msg);
            });
            
            var success = await EverythingHelper.InstallAsync(progress);
            
            if (success)
            {
                InstallStatusText.Text = "安装成功！正在配置 Everything...";
                
                // 如果当前以管理员权限运行，需要以管理员权限重启 Everything
                // 否则 IPC 通信会因为权限不匹配而失败
                if (AdminHelper.IsRunningAsAdministrator())
                {
                    InstallStatusText.Text = "正在以管理员权限启动 Everything...";
                    await Task.Delay(1000);
                    
                    // 关闭安装程序启动的 Everything（普通权限）
                    try
                    {
                        var processes = System.Diagnostics.Process.GetProcessesByName("Everything");
                        foreach (var p in processes)
                        {
                            try { p.Kill(); p.WaitForExit(3000); } catch { }
                        }
                    }
                    catch { }
                    
                    await Task.Delay(500);
                    
                    // 以管理员权限重新启动 Everything
                    EverythingHelper.TryStartEverythingAsAdmin();
                    await Task.Delay(2000);
                }
                
                InstallStatusText.Text = "首次安装需要初始化索引，请耐心等待...";
                
                // 首次安装需要等待 Everything 建立索引
                for (int i = 15; i > 0; i--)
                {
                    InstallStatusText.Text = $"正在初始化 Everything 索引，请稍候... ({i}秒)";
                    await Task.Delay(1000);
                }
                
                InstallStatusText.Text = "初始化完成！";
                await Task.Delay(500);
                
                InstallSucceeded = true;
                DialogResult = true;
                Close();
            }
            else
            {
                ShowDefaultState();
                ModernDialog.ShowError("安装失败", "Everything 安装失败，请尝试手动安装。");
            }
        }
        catch (Exception ex)
        {
            ShowDefaultState();
            ModernDialog.ShowError("安装错误", $"安装过程中发生错误：{ex.Message}");
        }
    }
    
    private void ShowInstallingState()
    {
        DefaultContent.Visibility = Visibility.Collapsed;
        InstallingContent.Visibility = Visibility.Visible;
        ButtonPanel.Visibility = Visibility.Collapsed;
        CloseBtn.IsEnabled = false;
        InstallStatusText.Text = "正在安装 Everything...";
    }
    
    private void ShowDefaultState()
    {
        DefaultContent.Visibility = Visibility.Visible;
        InstallingContent.Visibility = Visibility.Collapsed;
        ButtonPanel.Visibility = Visibility.Visible;
        CloseBtn.IsEnabled = true;
    }
}
