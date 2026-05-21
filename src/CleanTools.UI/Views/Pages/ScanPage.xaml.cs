using CleanTools.UI.ViewModels;
using System.Windows.Controls;

namespace CleanTools.UI.Views.Pages;

/// <summary>
/// ScanPage.xaml 的交互逻辑
/// </summary>
public partial class ScanPage : Page
{
    public ScanPage(ScanViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
    }
}
