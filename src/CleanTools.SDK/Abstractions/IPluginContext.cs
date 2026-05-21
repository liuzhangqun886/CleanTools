using Microsoft.Extensions.Logging;
using CleanTools.SDK.Models;

namespace CleanTools.SDK.Abstractions;

/// <summary>
/// 插件上下文 - 提供完整的宿主服务访问（开放架构）
/// </summary>
public interface IPluginContext
{
    /// <summary>
    /// 插件唯一标识符
    /// </summary>
    string PluginId { get; }

    /// <summary>
    /// 插件目录路径
    /// </summary>
    string PluginDirectory { get; }

    /// <summary>
    /// 插件清单
    /// </summary>
    PluginManifest Manifest { get; }

    /// <summary>
    /// 插件宿主服务
    /// </summary>
    IPluginHost Host { get; }

    /// <summary>
    /// 服务提供者 - 访问所有注册的服务
    /// </summary>
    IServiceProvider Services { get; }

    /// <summary>
    /// 日志服务
    /// </summary>
    ILogger Logger { get; }

    /// <summary>
    /// 配置服务
    /// </summary>
    IPluginConfiguration Configuration { get; }

    // 便捷访问器方法 - 通过泛型访问服务

    /// <summary>
    /// 获取服务实例
    /// </summary>
    /// <typeparam name="T">服务类型</typeparam>
    /// <returns>服务实例</returns>
    T? GetService<T>() where T : class;

    /// <summary>
    /// 注册可释放资源
    /// </summary>
    /// <param name="resource">需要在插件卸载时释放的资源</param>
    void RegisterDisposable(IDisposable resource);

    /// <summary>
    /// 释放所有已注册的资源
    /// </summary>
    void ReleaseResources();
}
