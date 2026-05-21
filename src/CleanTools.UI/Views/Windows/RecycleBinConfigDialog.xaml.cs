using System.Windows;
using System.Windows.Input;
using CleanTools.UI.ViewModels;

namespace CleanTools.UI.Views.Windows;

/// <summary>
/// RecycleBinConfigDialog.xaml 的交互逻辑
/// </summary>
public partial class RecycleBinConfigDialog : Window
{
    public RecycleBinConfigDialog()
    {
        InitializeComponent();
    }

    public RecycleBinConfigDialog(RecycleBinConfigViewModel viewModel) : this()
    {
        DataContext = viewModel;
        
        viewModel.OnConfigured = () =>
        {
            DialogResult = true;
            Close();
        };
        
        viewModel.OnCancelled = () =>
        {
            DialogResult = false;
            Close();
        };
    }

    private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount == 2)
        {
            WindowState = WindowState == WindowState.Maximized 
                ? WindowState.Normal 
                : WindowState.Maximized;
        }
        else
        {
            DragMove();
        }
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}
