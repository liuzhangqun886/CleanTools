using CleanTools.UI.ViewModels;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;

namespace CleanTools.UI.Views.Pages;

public partial class PluginsPage : Page
{
    private readonly PluginsViewModel _viewModel;
    
    public PluginsPage(PluginsViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        DataContext = viewModel;
    }
    
    /// <summary>
    /// 导航参数设置（由NavigationService调用）
    /// </summary>
    public void SetNavigationParameter(object parameter)
    {
        if (parameter is string source)
        {
            // 设置筛选和更新SelectedSource
            _viewModel.SetSourceFilter(source);
            
            // 更新SelectedSource以便UI绑定
            if (source == "BuiltIn")
            {
                _viewModel.SelectedSource = "内置插件";
            }
            else if (source == "ThirdParty")
            {
                _viewModel.SelectedSource = "三方插件";
            }
        }
    }
    
    /// <summary>
    /// 启用全部按钮点击
    /// </summary>
    private async void EnableAllButton_Click(object sender, RoutedEventArgs e)
    {
        Debug.WriteLine("[PluginsPage] 启用全部按钮被点击");
        await _viewModel.EnableAllPlugins();
    }
    
    /// <summary>
    /// 禁用全部按钮点击
    /// </summary>
    private async void DisableAllButton_Click(object sender, RoutedEventArgs e)
    {
        Debug.WriteLine("[PluginsPage] 禁用全部按钮被点击");
        await _viewModel.DisableAllPlugins();
    }
}
