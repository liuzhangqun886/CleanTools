using CleanTools.SDK.Models;

namespace CleanTools.SDK.Abstractions;

/// <summary>
/// 插件宿主服务接口
/// </summary>
public interface IPluginHost
{
    /// <summary>
    /// 宿主名称
    /// </summary>
    string Name { get; }

    /// <summary>
    /// 宿主版本
    /// </summary>
    string Version { get; }

    /// <summary>
    /// API 版本
    /// </summary>
    string ApiVersion { get; }

    /// <summary>
    /// 应用程序根目录
    /// </summary>
    string RootDirectory { get; }

    /// <summary>
    /// 数据目录
    /// </summary>
    string DataDirectory { get; }

    /// <summary>
    /// 插件目录
    /// </summary>
    string PluginDirectory { get; }

    /// <summary>
    /// 获取已加载的插件列表
    /// </summary>
    /// <returns>插件信息列表</returns>
    IEnumerable<PluginInfo> GetLoadedPlugins();

    /// <summary>
    /// 检查插件是否已加载
    /// </summary>
    /// <param name="pluginId">插件ID</param>
    /// <returns>是否已加载</returns>
    Task<bool> IsPluginLoadedAsync(string pluginId);

    /// <summary>
    /// 显示消息对话框
    /// </summary>
    /// <param name="title">标题</param>
    /// <param name="message">消息</param>
    Task ShowMessageAsync(string title, string message);

    /// <summary>
    /// 显示确认对话框
    /// </summary>
    /// <param name="title">标题</param>
    /// <param name="message">消息</param>
    /// <returns>用户是否确认</returns>
    Task<bool> ShowConfirmAsync(string title, string message);

    /// <summary>
    /// 显示通知
    /// </summary>
    /// <param name="message">通知消息</param>
    /// <param name="type">通知类型</param>
    Task ShowNotificationAsync(string message, NotificationType type = NotificationType.Info);

    /// <summary>
    /// 导航到指定页面
    /// </summary>
    /// <param name="pageId">页面标识符</param>
    Task NavigateToPageAsync(string pageId);
}
