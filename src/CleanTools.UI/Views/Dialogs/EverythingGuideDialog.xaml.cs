using CleanTools.Core.Services.Everything;
using CleanTools.UI.ViewModels;
using System.ComponentModel;
using System.Windows;

namespace CleanTools.UI.Views.Dialogs;

public partial class EverythingGuideDialog : Window
{
    public EverythingGuideDialog()
    {
        InitializeComponent();
        
        // 监听 ViewModel 变化
        DataContextChanged += OnDataContextChanged;
    }

    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (e.OldValue is EverythingGuideViewModel oldVm)
        {
            oldVm.PropertyChanged -= OnViewModelPropertyChanged;
            oldVm.RequestClose -= OnRequestClose;
        }

        if (e.NewValue is EverythingGuideViewModel newVm)
        {
            newVm.PropertyChanged += OnViewModelPropertyChanged;
            newVm.RequestClose += OnRequestClose;
            UpdateActionButtonText();
        }
    }

    private void OnRequestClose(object? sender, EventArgs e)
    {
        DialogResult = true;
        Close();
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(EverythingGuideViewModel.Action))
        {
            UpdateActionButtonText();
        }
    }

    private void UpdateActionButtonText()
    {
        if (DataContext is EverythingGuideViewModel vm)
        {
            ActionText.Text = vm.Action switch
            {
                EverythingGuideAction.Install => "下载安装",
                EverythingGuideAction.Start => "启动",
                EverythingGuideAction.Wait => "等待",
                EverythingGuideAction.Troubleshoot => "查看帮助",
                _ => "继续"
            };
        }
    }

    private void Exit_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}
