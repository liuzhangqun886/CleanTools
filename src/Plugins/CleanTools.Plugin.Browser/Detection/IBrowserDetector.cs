namespace CleanTools.Plugins.Browser.Detection;

/// <summary>
/// 浏览器检测器接口
/// </summary>
public interface IBrowserDetector
{
    /// <summary>
    /// 检测系统中已安装的所有浏览器
    /// </summary>
    /// <returns>浏览器ID到浏览器信息的字典</returns>
    Dictionary<string, BrowserInfo> DetectInstalledBrowsers();

    /// <summary>
    /// 检查指定浏览器是否已安装
    /// </summary>
    /// <param name="browserId">浏览器ID</param>
    /// <returns>是否已安装</returns>
    bool IsBrowserInstalled(string browserId);

    /// <summary>
    /// 获取浏览器数据目录路径
    /// </summary>
    /// <param name="browserId">浏览器ID</param>
    /// <returns>数据目录路径，未安装返回null</returns>
    string? GetBrowserDataPath(string browserId);

    /// <summary>
    /// 获取浏览器的所有配置文件目录
    /// </summary>
    /// <param name="browserId">浏览器ID</param>
    /// <returns>配置文件目录列表</returns>
    List<string> GetProfileDirectories(string browserId);
}
