using System.Windows;
using CleanTools.UI.Views.Windows;

namespace CleanTools.UI.Services;

/// <summary>
/// 对话框服务 - 负责显示各种对话框
/// </summary>
public class DialogService : IDialogService
{
    /// <summary>
    /// 显示消息对话框
    /// </summary>
    public async Task ShowMessageAsync(string title, string message)
    {
        await Application.Current.Dispatcher.InvokeAsync(() =>
        {
            ModernDialog.ShowMessage(title, message);
        });
    }

    /// <summary>
    /// 显示成功对话框
    /// </summary>
    public async Task ShowSuccessAsync(string title, string message)
    {
        await Application.Current.Dispatcher.InvokeAsync(() =>
        {
            ModernDialog.ShowSuccess(title, message);
        });
    }

    /// <summary>
    /// 显示错误对话框
    /// </summary>
    public async Task ShowErrorAsync(string title, string message)
    {
        await Application.Current.Dispatcher.InvokeAsync(() =>
        {
            ModernDialog.ShowError(title, message);
        });
    }

    /// <summary>
    /// 显示警告对话框
    /// </summary>
    public async Task ShowWarningAsync(string title, string message)
    {
        await Application.Current.Dispatcher.InvokeAsync(() =>
        {
            ModernDialog.ShowWarning(title, message);
        });
    }

    /// <summary>
    /// 显示确认对话框
    /// </summary>
    public async Task<bool> ShowConfirmAsync(string title, string message)
    {
        var result = await Application.Current.Dispatcher.InvokeAsync(() =>
        {
            return ModernDialog.ShowConfirm(title, message);
        });

        return result == ModernDialogResult.Yes;
    }

    /// <summary>
    /// 显示确认对话框（带取消按钮）
    /// </summary>
    public async Task<bool?> ShowConfirmWithCancelAsync(string title, string message)
    {
        var result = await Application.Current.Dispatcher.InvokeAsync(() =>
        {
            return ModernDialog.ShowConfirm(title, message);
        });

        return result switch
        {
            ModernDialogResult.Yes => true,
            ModernDialogResult.No => false,
            _ => null
        };
    }
}

/// <summary>
/// 对话框服务接口
/// </summary>
public interface IDialogService
{
    Task ShowMessageAsync(string title, string message);
    Task ShowSuccessAsync(string title, string message);
    Task ShowErrorAsync(string title, string message);
    Task ShowWarningAsync(string title, string message);
    Task<bool> ShowConfirmAsync(string title, string message);
    Task<bool?> ShowConfirmWithCancelAsync(string title, string message);
}
