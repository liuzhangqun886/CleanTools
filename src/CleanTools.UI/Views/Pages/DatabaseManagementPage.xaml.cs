using CleanTools.UI.ViewModels;
using System.Windows.Controls;

namespace CleanTools.UI.Views.Pages;

/// <summary>
/// DatabaseManagementPage.xaml 的交互逻辑
/// </summary>
public partial class DatabaseManagementPage : Page
{
    private readonly DatabaseManagementViewModel _viewModel;

    public DatabaseManagementPage(DatabaseManagementViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        DataContext = viewModel;
        
        // 页面加载时刷新数据
        Loaded += OnPageLoaded;
    }

    private async void OnPageLoaded(object sender, System.Windows.RoutedEventArgs e)
    {
        // 每次页面显示时刷新历史记录
        await _viewModel.RefreshOnNavigateAsync();
    }
}
