using CleanTools.Plugins.Browser.Detection;
using CleanTools.SDK.Abstractions;
using Microsoft.Extensions.Logging;

namespace CleanTools.Plugins.Browser.Scanners;

/// <summary>
/// 浏览器扫描器工厂
/// 根据浏览器引擎类型创建对应的扫描器
/// </summary>
public class BrowserScannerFactory
{
    private readonly Dictionary<BrowserEngine, IBrowserScanner> _scanners = new();
    private readonly string _pluginId;
    private readonly IEverythingService? _everythingService;
    private readonly ILoggerFactory? _loggerFactory;

    public BrowserScannerFactory(
        string pluginId,
        IEverythingService? everythingService = null,
        ILoggerFactory? loggerFactory = null)
    {
        _pluginId = pluginId;
        _everythingService = everythingService;
        _loggerFactory = loggerFactory;

        // 注册默认扫描器
        RegisterDefaultScanners();
    }

    private void RegisterDefaultScanners()
    {
        var chromiumLogger = _loggerFactory?.CreateLogger<ChromiumScanner>();
        var firefoxLogger = _loggerFactory?.CreateLogger<FirefoxScanner>();

        _scanners[BrowserEngine.Chromium] = new ChromiumScanner(_pluginId, _everythingService, chromiumLogger);
        _scanners[BrowserEngine.Firefox] = new FirefoxScanner(_pluginId, _everythingService, firefoxLogger);
    }

    /// <summary>
    /// 获取指定引擎类型的扫描器
    /// </summary>
    public IBrowserScanner? GetScanner(BrowserEngine engine)
    {
        return _scanners.TryGetValue(engine, out var scanner) ? scanner : null;
    }

    /// <summary>
    /// 获取指定浏览器的扫描器
    /// </summary>
    public IBrowserScanner? GetScanner(BrowserInfo browser)
    {
        return GetScanner(browser.Engine);
    }

    /// <summary>
    /// 注册自定义扫描器
    /// </summary>
    public void RegisterScanner(BrowserEngine engine, IBrowserScanner scanner)
    {
        _scanners[engine] = scanner;
    }

    /// <summary>
    /// 检查是否支持指定引擎
    /// </summary>
    public bool SupportsEngine(BrowserEngine engine)
    {
        return _scanners.ContainsKey(engine);
    }

    /// <summary>
    /// 获取所有支持的引擎类型
    /// </summary>
    public IEnumerable<BrowserEngine> SupportedEngines => _scanners.Keys;
}
