using System.Windows;
using System.Windows.Input;
using CleanTools.UI.Services;

namespace CleanTools.UI.Views.Windows;

/// <summary>
/// 插件回收站对话框
/// </summary>
public partial class PluginTrashDialog : Window
{
    private readonly IPluginTrashService _trashService;
    private readonly IDialogService _dialogService;

    public PluginTrashDialog(IPluginTrashService trashService, IDialogService dialogService)
    {
        InitializeComponent();
        _trashService = trashService;
        _dialogService = dialogService;
        
        Loaded += PluginTrashDialog_Loaded;
    }

    private async void PluginTrashDialog_Loaded(object sender, RoutedEventArgs e)
    {
        await RefreshListAsync();
    }

    private async Task RefreshListAsync()
    {
        var plugins = await _trashService.GetTrashedPluginsAsync();
        PluginList.ItemsSource = plugins;
        
        // 更新提示信息
        InfoText.Text = plugins.Count > 0 
            ? $"回收站中有 {plugins.Count} 个插件，30天后自动清理"
            : "回收站是空的";
        
        // 显示/隐藏空状态
        EmptyState.Visibility = plugins.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        EmptyTrashButton.IsEnabled = plugins.Count > 0;
    }

    private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount == 1)
        {
            DragMove();
        }
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = true;
        Close();
    }

    private async void RestoreButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is System.Windows.Controls.Button button && button.Tag is string trashPath)
        {
            var success = await _trashService.RestoreFromTrashAsync(trashPath);
            if (success)
            {
                await _dialogService.ShowMessageAsync("恢复成功", "插件已恢复到原位置。\n\n关闭此对话框后将自动刷新插件列表。");
                await RefreshListAsync();
            }
            else
            {
                await _dialogService.ShowErrorAsync("恢复失败", "无法恢复插件，原路径可能已被占用。");
            }
        }
    }

    private async void DeleteButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is System.Windows.Controls.Button button && button.Tag is string trashPath)
        {
            var confirmed = await _dialogService.ShowConfirmAsync("确认删除", "确定要彻底删除此插件吗？此操作不可恢复。");
            if (!confirmed) return;

            var success = await _trashService.DeletePermanentlyAsync(trashPath);
            if (success)
            {
                await RefreshListAsync();
            }
            else
            {
                await _dialogService.ShowErrorAsync("删除失败", "无法删除插件文件。");
            }
        }
    }

    private async void EmptyTrashButton_Click(object sender, RoutedEventArgs e)
    {
        var confirmed = await _dialogService.ShowConfirmAsync("确认清空", "确定要清空回收站吗？所有插件将被彻底删除，此操作不可恢复。");
        if (!confirmed) return;

        var count = await _trashService.EmptyTrashAsync();
        if (count > 0)
        {
            await _dialogService.ShowMessageAsync("清空完成", $"已删除 {count} 个插件。");
        }
        await RefreshListAsync();
    }
}
