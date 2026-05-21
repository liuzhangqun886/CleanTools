using CleanTools.SDK.Models;
using CleanTools.UI.ViewModels;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Input;

namespace CleanTools.UI.Views.Dialogs;

/// <summary>
/// TreeConfigDialog.xaml 的交互逻辑
/// </summary>
public partial class TreeConfigDialog : Window
{
    private readonly TreeConfigViewModel _viewModel;
    
    public bool IsSaved { get; private set; }
    
    public List<CleanItemDefinition> ModifiedItems => _viewModel.GetModifiedItems();
    
    public TreeConfigDialog(string pluginName, string pluginDescription, List<CleanItemDefinition> cleanItems)
    {
        InitializeComponent();
        
        _viewModel = new TreeConfigViewModel(pluginName, pluginDescription, cleanItems);
        DataContext = _viewModel;
    }
    
    /// <summary>
    /// 兼容旧调用方式
    /// </summary>
    public TreeConfigDialog(string pluginName, List<CleanItemDefinition> cleanItems)
        : this(pluginName, "配置清理选项", cleanItems)
    {
    }
    
    private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount == 2)
        {
            // 双击切换最大化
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
        IsSaved = false;
        DialogResult = false;
        Close();
    }
    
    private void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        IsSaved = true;
        DialogResult = true;
        Close();
    }
    
    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        IsSaved = false;
        DialogResult = false;
        Close();
    }
}
