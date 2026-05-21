using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using CleanTools.UI.ViewModels;
using CleanTools.UI.Views.Windows;

namespace CleanTools.UI.Views.Pages;

/// <summary>
/// 三方插件页面
/// </summary>
public partial class ThirdPartyPluginsPage : Page
{
    private ThirdPartyPluginsViewModel? _viewModel;
    
    public ThirdPartyPluginsPage()
    {
        InitializeComponent();
        
        // 从DI容器获取ViewModel
        _viewModel = App.GetService<ThirdPartyPluginsViewModel>();
        if (_viewModel != null)
        {
            DataContext = _viewModel;
        }
    }

    /// <summary>
    /// 安装插件按钮点击事件
    /// </summary>
    private async void InstallPluginButton_Click(object sender, RoutedEventArgs e)
    {
        if (_viewModel != null)
        {
            await _viewModel.InstallPluginCommand.ExecuteAsync(null);
        }
    }

    /// <summary>
    /// 打开插件目录按钮点击事件
    /// </summary>
    private void OpenPluginsFolderButton_Click(object sender, RoutedEventArgs e)
    {
        _viewModel?.OpenPluginsFolderCommand.Execute(null);
    }
    
    /// <summary>
    /// 启用全部按钮点击
    /// </summary>
    private async void EnableAllButton_Click(object sender, RoutedEventArgs e)
    {
        Debug.WriteLine("[ThirdPartyPluginsPage] 启用全部按钮被点击");
        if (_viewModel != null)
        {
            await _viewModel.EnableAllPlugins();
        }
    }
    
    /// <summary>
    /// 禁用全部按钮点击
    /// </summary>
    private async void DisableAllButton_Click(object sender, RoutedEventArgs e)
    {
        Debug.WriteLine("[ThirdPartyPluginsPage] 禁用全部按钮被点击");
        if (_viewModel != null)
        {
            await _viewModel.DisableAllPlugins();
        }
    }

    /// <summary>
    /// 回收站卡片点击事件
    /// </summary>
    private async void TrashCard_Click(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        Debug.WriteLine("[ThirdPartyPluginsPage] 回收站卡片被点击");
        if (_viewModel != null)
        {
            await _viewModel.OpenTrashCommand.ExecuteAsync(null);
        }
    }
}
