namespace CleanTools.Plugins.Browser.Detection;

/// <summary>
/// 浏览器引擎类型
/// </summary>
public enum BrowserEngine
{
    /// <summary>Chromium 内核浏览器 (Chrome, Edge, 360, QQ等)</summary>
    Chromium,
    /// <summary>Firefox 内核浏览器</summary>
    Firefox,
    /// <summary>其他内核浏览器</summary>
    Other
}

/// <summary>
/// 浏览器信息模型
/// </summary>
public class BrowserInfo
{
    /// <summary>浏览器唯一标识</summary>
    public string Id { get; set; } = string.Empty;

    /// <summary>浏览器显示名称</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>浏览器数据目录路径</summary>
    public string DataPath { get; set; } = string.Empty;

    /// <summary>浏览器引擎类型</summary>
    public BrowserEngine Engine { get; set; } = BrowserEngine.Chromium;

    /// <summary>浏览器进程名称（用于检测是否运行）</summary>
    public string ProcessName { get; set; } = string.Empty;

    /// <summary>配置文件目录列表</summary>
    public List<string> Profiles { get; set; } = new();

    /// <summary>是否已安装</summary>
    public bool IsInstalled { get; set; }

    /// <summary>浏览器图标名称</summary>
    public string Icon { get; set; } = string.Empty;

    /// <summary>
    /// 所有发现的数据目录路径（支持非默认安装路径）
    /// 第一个为主路径，其余为备选路径
    /// </summary>
    public List<string> AllDataPaths { get; set; } = new();
}
