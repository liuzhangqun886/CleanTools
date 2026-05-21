using CleanTools.UI.ViewModels;
using System.Windows.Controls;

namespace CleanTools.UI.Views.Pages;

public partial class DiskAnalyzerPage : Page
{
    public DiskAnalyzerPage(DiskAnalyzerViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
    }
}
