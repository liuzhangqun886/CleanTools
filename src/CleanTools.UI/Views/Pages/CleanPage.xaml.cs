using CleanTools.UI.Models;
using CleanTools.UI.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace CleanTools.UI.Views.Pages;

public partial class CleanPage : Page
{
    private readonly CleanViewModel _viewModel;
    private object? _navigationParameter;
    private bool _isLoaded;

    public CleanPage(CleanViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        DataContext = _viewModel;
        
        // 监听 Loaded 事件
        Loaded += CleanPage_Loaded;
    }

    private void CleanPage_Loaded(object sender, System.Windows.RoutedEventArgs e)
    {
        _isLoaded = true;
        ProcessNavigationParameter();
    }

    // 用于接收导航参数
    public void SetNavigationParameter(object parameter)
    {
        _navigationParameter = parameter;
        // 如果页面已加载，立即处理参数
        if (_isLoaded)
        {
            ProcessNavigationParameter();
        }
    }

    private void ProcessNavigationParameter()
    {
        // 接收扫描结果
        if (_navigationParameter is ObservableCollection<ScanResultGroupViewModel> groups)
        {
            _viewModel.LoadScanResults(groups);
            _navigationParameter = null; // 清空参数
        }
    }

    /// <summary>
    /// 数据库状态按钮点击事件（备用方案）
    /// </summary>
    private async void DatabaseStatusButton_Click(object sender, RoutedEventArgs e)
    {
        // 如果命令绑定失败，直接调用 ViewModel 方法
        if (_viewModel.UpdateDatabaseCommand.CanExecute(null))
        {
            await _viewModel.UpdateDatabaseCommand.ExecuteAsync(null);
        }
    }

    /// <summary>
    /// 工具栏双击展开/收起筛选面板
    /// </summary>
    private void ToolbarBorder_MouseLeftButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (e.ClickCount == 2)
        {
            FilterToggle.IsChecked = !FilterToggle.IsChecked;
            e.Handled = true;
        }
    }

    /// <summary>
    /// 分组头部双击展开/收起
    /// </summary>
    private void GroupHeader_MouseLeftButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (e.ClickCount == 2 && sender is FrameworkElement element && element.DataContext is ScanResultGroupViewModel group)
        {
            group.IsExpanded = !group.IsExpanded;
            e.Handled = true;
        }
    }

    /// <summary>
    /// 内部 ItemsControl 鼠标滚轮事件 - 冒泡到父级 ScrollViewer
    /// </summary>
    private void ItemsControl_PreviewMouseWheel(object sender, System.Windows.Input.MouseWheelEventArgs e)
    {
        // 阻止内部控件处理滚轮事件，直接传递给主 ScrollViewer
        if (!e.Handled)
        {
            e.Handled = true;
            
            // 直接滚动主 ScrollViewer
            if (MainScrollViewer != null)
            {
                MainScrollViewer.ScrollToVerticalOffset(MainScrollViewer.VerticalOffset - e.Delta);
            }
        }
    }
}
