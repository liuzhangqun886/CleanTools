using Microsoft.Extensions.DependencyInjection;
using System.Windows.Controls;

namespace CleanTools.UI.Services;

/// <summary>
/// 导航服务 - 负责页面导航
/// </summary>
public class NavigationService : INavigationService
{
    private Frame? _frame;
    private readonly IServiceProvider _serviceProvider;

    public NavigationService(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }

    /// <summary>
    /// 设置导航框架
    /// </summary>
    public void SetFrame(Frame frame)
    {
        _frame = frame;
    }

    /// <summary>
    /// 导航到指定页面
    /// </summary>
    public void NavigateTo(Type pageType)
    {
        if (_frame == null)
            throw new InvalidOperationException("导航框架未初始化");

        var page = _serviceProvider.GetRequiredService(pageType);
        _frame.Navigate(page);
    }

    /// <summary>
    /// 导航到指定页面（带参数）
    /// </summary>
    public void NavigateTo(Type pageType, object parameter)
    {
        if (_frame == null)
            throw new InvalidOperationException("导航框架未初始化");

        var page = _serviceProvider.GetRequiredService(pageType);
        
        // 如果页面有 SetNavigationParameter 方法，调用它
        var method = page.GetType().GetMethod("SetNavigationParameter");
        method?.Invoke(page, new[] { parameter });
        
        _frame.Navigate(page);
    }

    /// <summary>
    /// 返回上一页
    /// </summary>
    public void GoBack()
    {
        if (_frame == null)
            throw new InvalidOperationException("导航框架未初始化");

        if (_frame.CanGoBack)
            _frame.GoBack();
    }

    /// <summary>
    /// 是否可以返回
    /// </summary>
    public bool CanGoBack => _frame?.CanGoBack ?? false;
}

/// <summary>
/// 导航服务接口
/// </summary>
public interface INavigationService
{
    void SetFrame(Frame frame);
    void NavigateTo(Type pageType);
    void NavigateTo(Type pageType, object parameter);
    void GoBack();
    bool CanGoBack { get; }
}
