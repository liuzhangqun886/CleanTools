using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace CleanTools.UI.Services;

/// <summary>
/// 窗体服务 - 统一管理应用程序中的窗体
/// </summary>
public class WindowService : IWindowService, IDisposable
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<WindowService> _logger;
    private readonly Dictionary<Type, Window> _openWindows = new();
    private bool _disposed;

    public WindowService(IServiceProvider serviceProvider, ILogger<WindowService> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    /// <summary>
    /// 显示模态对话框
    /// </summary>
    public async Task<bool?> ShowDialogAsync<TWindow, TViewModel>() 
        where TWindow : Window 
        where TViewModel : class
    {
        return await ShowDialogAsync<TWindow, TViewModel>(null);
    }

    /// <summary>
    /// 显示模态对话框并配置ViewModel
    /// </summary>
    public async Task<bool?> ShowDialogAsync<TWindow, TViewModel>(Action<TViewModel>? configure) 
        where TWindow : Window 
        where TViewModel : class
    {
        try
        {
            var window = _serviceProvider.GetRequiredService<TWindow>();
            var viewModel = _serviceProvider.GetRequiredService<TViewModel>();
            
            // 配置ViewModel
            configure?.Invoke(viewModel);
            
            // 设置DataContext和Owner
            window.DataContext = viewModel;
            window.Owner = Application.Current.MainWindow;
            
            // 居中显示
            window.WindowStartupLocation = WindowStartupLocation.CenterOwner;
            
            _logger.LogInformation("显示模态对话框: {WindowType}", typeof(TWindow).Name);
            
            // 显示对话框
            var result = window.ShowDialog();
            
            _logger.LogInformation("对话框关闭: {WindowType}, 结果: {Result}", 
                typeof(TWindow).Name, result);
            
            return await Task.FromResult(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "显示对话框失败: {WindowType}", typeof(TWindow).Name);
            throw;
        }
    }

    /// <summary>
    /// 显示非模态窗体
    /// </summary>
    public void ShowWindow<TWindow, TViewModel>() 
        where TWindow : Window 
        where TViewModel : class
    {
        ShowWindow<TWindow, TViewModel>(null);
    }

    /// <summary>
    /// 显示非模态窗体并配置ViewModel
    /// </summary>
    public void ShowWindow<TWindow, TViewModel>(Action<TViewModel>? configure) 
        where TWindow : Window 
        where TViewModel : class
    {
        try
        {
            var windowType = typeof(TWindow);
            
            // 检查窗体是否已打开
            if (_openWindows.TryGetValue(windowType, out var existingWindow))
            {
                _logger.LogInformation("激活已打开的窗体: {WindowType}", windowType.Name);
                existingWindow.Activate();
                existingWindow.Focus();
                return;
            }

            var window = _serviceProvider.GetRequiredService<TWindow>();
            var viewModel = _serviceProvider.GetRequiredService<TViewModel>();
            
            configure?.Invoke(viewModel);
            
            window.DataContext = viewModel;
            window.Owner = Application.Current.MainWindow;
            window.WindowStartupLocation = WindowStartupLocation.CenterOwner;
            
            // 注册关闭事件
            window.Closed += (s, e) =>
            {
                _openWindows.Remove(windowType);
                _logger.LogInformation("窗体已关闭: {WindowType}", windowType.Name);
            };
            
            _openWindows[windowType] = window;
            
            _logger.LogInformation("显示非模态窗体: {WindowType}", windowType.Name);
            window.Show();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "显示窗体失败: {WindowType}", typeof(TWindow).Name);
            throw;
        }
    }

    /// <summary>
    /// 关闭指定类型的窗体
    /// </summary>
    public void CloseWindow<TWindow>() where TWindow : Window
    {
        var windowType = typeof(TWindow);
        if (_openWindows.TryGetValue(windowType, out var window))
        {
            _logger.LogInformation("关闭窗体: {WindowType}", windowType.Name);
            window.Close();
        }
        else
        {
            _logger.LogWarning("窗体未打开: {WindowType}", windowType.Name);
        }
    }

    /// <summary>
    /// 关闭所有打开的窗体
    /// </summary>
    public void CloseAllWindows()
    {
        foreach (var kvp in _openWindows.ToList())
        {
            try
            {
                _logger.LogInformation("关闭窗体: {WindowType}", kvp.Key.Name);
                kvp.Value.Close();
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "关闭窗体失败: {WindowType}", kvp.Key.Name);
            }
        }
        _openWindows.Clear();
    }

    /// <summary>
    /// 释放资源
    /// </summary>
    public void Dispose()
    {
        if (_disposed) return;

        CloseAllWindows();
        _disposed = true;

        GC.SuppressFinalize(this);
    }
}
