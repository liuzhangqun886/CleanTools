using System;
using System.Threading.Tasks;
using System.Windows;

namespace CleanTools.UI.Services;

/// <summary>
/// 窗体服务接口 - 负责管理应用程序中的窗体
/// </summary>
public interface IWindowService
{
    /// <summary>
    /// 显示模态对话框
    /// </summary>
    /// <typeparam name="TWindow">窗体类型</typeparam>
    /// <typeparam name="TViewModel">ViewModel类型</typeparam>
    /// <returns>对话框结果</returns>
    Task<bool?> ShowDialogAsync<TWindow, TViewModel>() 
        where TWindow : Window 
        where TViewModel : class;
    
    /// <summary>
    /// 显示模态对话框并配置ViewModel
    /// </summary>
    /// <typeparam name="TWindow">窗体类型</typeparam>
    /// <typeparam name="TViewModel">ViewModel类型</typeparam>
    /// <param name="configure">配置ViewModel的委托</param>
    /// <returns>对话框结果</returns>
    Task<bool?> ShowDialogAsync<TWindow, TViewModel>(Action<TViewModel> configure) 
        where TWindow : Window 
        where TViewModel : class;
    
    /// <summary>
    /// 显示非模态窗体
    /// </summary>
    /// <typeparam name="TWindow">窗体类型</typeparam>
    /// <typeparam name="TViewModel">ViewModel类型</typeparam>
    void ShowWindow<TWindow, TViewModel>() 
        where TWindow : Window 
        where TViewModel : class;
    
    /// <summary>
    /// 显示非模态窗体并配置ViewModel
    /// </summary>
    /// <typeparam name="TWindow">窗体类型</typeparam>
    /// <typeparam name="TViewModel">ViewModel类型</typeparam>
    /// <param name="configure">配置ViewModel的委托</param>
    void ShowWindow<TWindow, TViewModel>(Action<TViewModel> configure) 
        where TWindow : Window 
        where TViewModel : class;
    
    /// <summary>
    /// 关闭指定类型的窗体
    /// </summary>
    /// <typeparam name="TWindow">窗体类型</typeparam>
    void CloseWindow<TWindow>() where TWindow : Window;
}
