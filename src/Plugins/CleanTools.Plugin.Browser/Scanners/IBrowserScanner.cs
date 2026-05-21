using CleanTools.Plugins.Browser.Detection;
using CleanTools.SDK.Models;

namespace CleanTools.Plugins.Browser.Scanners;

/// <summary>
/// 浏览器扫描器接口
/// </summary>
public interface IBrowserScanner
{
    /// <summary>
    /// 获取支持的浏览器引擎类型
    /// </summary>
    BrowserEngine SupportedEngine { get; }

    /// <summary>
    /// 扫描浏览器数据
    /// </summary>
    /// <param name="browser">浏览器信息</param>
    /// <param name="subItem">清理子项配置</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>扫描到的清理项列表</returns>
    Task<List<CleanItem>> ScanAsync(
        BrowserInfo browser,
        CleanSubItem subItem,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 扫描指定配置文件目录
    /// </summary>
    /// <param name="browser">浏览器信息</param>
    /// <param name="profilePath">配置文件目录路径</param>
    /// <param name="subItem">清理子项配置</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>扫描到的清理项列表</returns>
    Task<List<CleanItem>> ScanProfileAsync(
        BrowserInfo browser,
        string profilePath,
        CleanSubItem subItem,
        CancellationToken cancellationToken = default);
}
