using CleanTools.UI.ViewModels;
using System.Windows.Controls;

namespace CleanTools.UI.Views.Pages;

public partial class SettingsPage : Page
{
    public SettingsPage(SettingsViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
    }
}
