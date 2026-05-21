using CleanTools.Plugins.Browser.Analytics;
using CleanTools.Plugins.Browser.Cleaning;
using CleanTools.Plugins.Browser.Detection;
using CleanTools.Plugins.Browser.Protection;
using CleanTools.Plugins.Browser.Scanners;
using CleanTools.Plugins.Browser.SmartSuggestion;
using CleanTools.SDK.Abstractions;
using CleanTools.SDK.Base;
using CleanTools.SDK.Enums;
using CleanTools.SDK.Models;
using CleanTools.SDK.Services.FileService;
using Microsoft.Extensions.Logging;

namespace CleanTools.Plugins.Browser;

/// <summary>
/// 浏览器清理插件 - 支持 Chrome、Edge、Firefox、360、QQ 浏览器
/// </summary>
public class BrowserCleanerPlugin : BaseCleanerPlugin
{
    private readonly ILogger<BrowserCleanerPlugin> _logger;
    private IEverythingService? _everythingService;
    private IBrowserDetector? _browserDetector;
    private IProcessChecker? _processChecker;
    private BrowserScannerFactory? _scannerFactory;

    // 新增服务
    private ISmartSuggestionEngine? _suggestionEngine;
    private IDataAnalyzer? _dataAnalyzer;
    private IDataProtectionService? _protectionService;
    private CookieWhitelist? _cookieWhitelist;
    private ISafeCleaningService? _safeCleaningService;

    public BrowserCleanerPlugin(ILogger<BrowserCleanerPlugin> logger)
    {
        _logger = logger;
    }

    public override PluginInfo Info { get; } = new()
    {
        Id = "com.cleantools.builtin.browser",
        Name = "浏览器清理",
        Category = "浏览器清理",
        Description = "清理主流浏览器的缓存、Cookie等数据"
    };

    /// <summary>
    /// 智能建议引擎
    /// </summary>
    public ISmartSuggestionEngine? SuggestionEngine => _suggestionEngine;

    /// <summary>
    /// 数据分析器
    /// </summary>
    public IDataAnalyzer? DataAnalyzer => _dataAnalyzer;

    /// <summary>
    /// 数据保护服务
    /// </summary>
    public IDataProtectionService? ProtectionService => _protectionService;

    /// <summary>
    /// Cookie 白名单
    /// </summary>
    public CookieWhitelist? CookieWhitelist => _cookieWhitelist;

    /// <summary>
    /// 安全清理服务
    /// </summary>
    public ISafeCleaningService? SafeCleaningService => _safeCleaningService;

    public override async Task InitializeAsync(IPluginContext context)
    {
        await base.InitializeAsync(context);

        _everythingService = context.GetService<IEverythingService>();

        // 初始化组件
        var loggerFactory = context.GetService<ILoggerFactory>();
        _browserDetector = new BrowserDetector(loggerFactory?.CreateLogger<BrowserDetector>());
        _processChecker = new ProcessChecker(_browserDetector, loggerFactory?.CreateLogger<ProcessChecker>());
        _scannerFactory = new BrowserScannerFactory(Info.Id, _everythingService, loggerFactory);

        // 初始化新服务
        _suggestionEngine = new SmartSuggestionEngine(
            new RiskScorer(loggerFactory?.CreateLogger<RiskScorer>()),
            loggerFactory?.CreateLogger<SmartSuggestionEngine>());

        _cookieWhitelist = new CookieWhitelist(logger: loggerFactory?.CreateLogger<CookieWhitelist>());

        _dataAnalyzer = new DataAnalyzer(
            logger: loggerFactory?.CreateLogger<DataAnalyzer>());

        _protectionService = new DataProtectionService(
            whitelist: _cookieWhitelist,
            browserDetector: _browserDetector,
            logger: loggerFactory?.CreateLogger<DataProtectionService>());

        // 初始化安全清理服务
        var fileService = context.GetService<IFileService>();
        var unifiedFileService = context.GetService<IUnifiedFileService>();
        _safeCleaningService = new SafeCleaningService(
            processChecker: _processChecker!,
            browserDetector: _browserDetector!,
            fileService: fileService,
            unifiedFileService: unifiedFileService,
            logger: loggerFactory?.CreateLogger<SafeCleaningService>());

        _logger.LogInformation("浏览器清理插件初始化完成，加载了 {Count} 个清理项", CleanItems.Count);
    }

    public override async Task<PluginScanResult> ScanAsync(
        ScanOptions options,
        IProgress<ScanProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        EnsureInitialized();

        var allItems = new List<CleanItem>();
        var installedBrowsers = _browserDetector!.DetectInstalledBrowsers();

        foreach (var item in CleanItems)
        {
            var enabledSubItems = item.SubItems.Where(s => s.Enabled).ToList();
            if (!enabledSubItems.Any()) continue;

            // 检查浏览器是否安装
            if (!installedBrowsers.TryGetValue(item.Id, out var browserInfo) || !browserInfo.IsInstalled)
            {
                _logger.LogInformation("浏览器 {Name} 未安装，跳过扫描", item.Name);
                continue;
            }

            // 获取对应的扫描器
            var scanner = _scannerFactory!.GetScanner(browserInfo);
            if (scanner == null)
            {
                _logger.LogWarning("未找到浏览器 {Name} 的扫描器", item.Name);
                continue;
            }

            // 扫描每个启用的子项
            foreach (var subItem in enabledSubItems)
            {
                var items = await scanner.ScanAsync(browserInfo, subItem, cancellationToken);
                allItems.AddRange(items);
            }

            // 记录趋势数据
            if (_dataAnalyzer != null)
            {
                var browserItems = allItems.Where(i => i.Category?.Contains(item.Name) == true).ToList();
                var totalSize = browserItems.Sum(i => i.Size);
                await _dataAnalyzer.RecordScanResultAsync(item.Id, totalSize, browserItems.Count);
            }
        }

        // 计算风险评分
        if (_suggestionEngine != null)
        {
            foreach (var item in allItems)
            {
                var score = _suggestionEngine.CalculateRiskScore(item);
                item.Risk = score.Level switch
                {
                    SmartSuggestion.RiskLevel.Low => SDK.Enums.RiskLevel.Low,
                    SmartSuggestion.RiskLevel.Medium => SDK.Enums.RiskLevel.Medium,
                    SmartSuggestion.RiskLevel.High => SDK.Enums.RiskLevel.High,
                    _ => SDK.Enums.RiskLevel.Low
                };
                // 存储详细风险信息到扩展数据
                item.ExtendedData["RiskScore"] = score.Value;
                item.ExtendedData["RiskReason"] = score.Reason;
            }
        }

        var groups = allItems
            .GroupBy(i => i.Category)
            .Select(g => new ScanResultGroup
            {
                Name = g.Key,
                Description = $"{g.Key}数据",
                Items = g.ToList()
            })
            .ToList();

        return new PluginScanResult
        {
            PluginId = Info.Id,
            DisplayName = Info.Name,
            Icon = Info.Icon,
            Success = true,
            Groups = groups
        };
    }

    /// <summary>
    /// 获取安全清理项（低风险）
    /// </summary>
    public IEnumerable<CleanItem> GetSafeCleanItems(IEnumerable<CleanItem> items)
    {
        if (_suggestionEngine == null)
            return items;

        return _suggestionEngine.FilterSafeItems(items);
    }

    /// <summary>
    /// 获取清理建议
    /// </summary>
    public CleaningSuggestion? GetCleaningSuggestion(CleanItem item)
    {
        return _suggestionEngine?.GetSuggestion(item);
    }

    /// <summary>
    /// 获取浏览器空间分布
    /// </summary>
    public BrowserSpaceDistribution? GetSpaceDistribution(IEnumerable<CleanItem> items)
    {
        return _dataAnalyzer?.GetSpaceDistribution(items);
    }

    /// <summary>
    /// 获取数据类型分布
    /// </summary>
    public DataTypeBreakdown? GetDataTypeBreakdown(string browserId, IEnumerable<CleanItem> items)
    {
        return _dataAnalyzer?.GetDataTypeBreakdown(browserId, items);
    }

    /// <summary>
    /// 查找重复文件
    /// </summary>
    public async Task<IEnumerable<DuplicateGroup>> FindDuplicatesAsync(
        IEnumerable<CleanItem> items,
        CancellationToken cancellationToken = default)
    {
        if (_dataAnalyzer == null)
            return Enumerable.Empty<DuplicateGroup>();

        return await _dataAnalyzer.FindDuplicatesAsync(items, cancellationToken);
    }

    /// <summary>
    /// 创建备份
    /// </summary>
    public async Task<BackupInfo?> CreateBackupAsync(string browserId, BackupType type)
    {
        if (_protectionService == null) return null;
        return await _protectionService.CreateBackupAsync(browserId, type);
    }

    /// <summary>
    /// 恢复备份
    /// </summary>
    public async Task<bool> RestoreBackupAsync(string backupId)
    {
        if (_protectionService == null) return false;
        return await _protectionService.RestoreBackupAsync(backupId);
    }

    /// <summary>
    /// 获取所有备份
    /// </summary>
    public async Task<IEnumerable<BackupInfo>> GetBackupsAsync()
    {
        if (_protectionService == null) return Enumerable.Empty<BackupInfo>();
        return await _protectionService.GetBackupsAsync();
    }

    /// <summary>
    /// 添加域名到 Cookie 白名单
    /// </summary>
    public void AddToWhitelist(string domain)
    {
        _cookieWhitelist?.Add(domain);
    }

    /// <summary>
    /// 检查域名是否在白名单中
    /// </summary>
    public bool IsWhitelisted(string domain)
    {
        return _cookieWhitelist?.IsWhitelisted(domain) ?? false;
    }

    /// <summary>
    /// 获取白名单域名列表
    /// </summary>
    public IEnumerable<string> GetWhitelist()
    {
        return _cookieWhitelist?.GetAll() ?? Enumerable.Empty<string>();
    }

    /// <summary>
    /// 检查是否有浏览器正在运行
    /// </summary>
    public List<string> GetRunningBrowsers()
    {
        if (_processChecker == null || _browserDetector == null)
            return new List<string>();

        var installedBrowsers = _browserDetector.DetectInstalledBrowsers();
        var installedIds = installedBrowsers
            .Where(b => b.Value.IsInstalled)
            .Select(b => b.Key)
            .ToList();

        return _processChecker.GetRunningBrowsers(installedIds);
    }

    /// <summary>
    /// 获取运行中浏览器的显示名称
    /// </summary>
    public List<string> GetRunningBrowserNames()
    {
        if (_processChecker == null) return new List<string>();
        return _processChecker.GetRunningBrowserNames(GetRunningBrowsers());
    }

    public override async Task<CleanResult> CleanAsync(
        IEnumerable<CleanItem> items,
        CleanOptions options,
        IProgress<CleanProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        EnsureInitialized();

        if (_safeCleaningService == null)
        {
            _logger.LogError("安全清理服务未初始化");
            return new CleanResult
            {
                Success = false,
                Status = CleanStatus.Failed,
                Message = "清理服务初始化失败"
            };
        }

        // 转换为安全清理选项
        var safeOptions = SafeCleanOptions.FromCleanOptions(options);

        // 执行安全清理
        var safeResult = await _safeCleaningService.CleanAsync(
            items, safeOptions, progress, cancellationToken);

        // 转换为标准清理结果
        return safeResult.ToCleanResult();
    }

    /// <summary>
    /// 执行安全清理（高级版本，支持更多选项）
    /// </summary>
    /// <param name="items">要清理的项目</param>
    /// <param name="options">安全清理选项</param>
    /// <param name="progress">进度报告</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>安全清理结果</returns>
    public async Task<SafeCleanResult> SafeCleanAsync(
        IEnumerable<CleanItem> items,
        SafeCleanOptions options,
        IProgress<CleanProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        EnsureInitialized();

        if (_safeCleaningService == null)
        {
            return new SafeCleanResult
            {
                Message = "清理服务未初始化"
            };
        }

        return await _safeCleaningService.CleanAsync(items, options, progress, cancellationToken);
    }

    /// <summary>
    /// 清理前预检查
    /// </summary>
    /// <param name="items">要清理的项目</param>
    /// <returns>预检查结果</returns>
    public PreCleanCheckResult? PreCheckClean(IEnumerable<CleanItem> items)
    {
        return _safeCleaningService?.PreCheck(items);
    }

    /// <summary>
    /// 请求关闭指定浏览器
    /// </summary>
    /// <param name="browserIds">浏览器ID列表</param>
    /// <param name="forceKill">是否强制终止</param>
    /// <returns>关闭结果</returns>
    public async Task<BrowserCloseResult?> CloseBrowsersAsync(
        IEnumerable<string> browserIds,
        bool forceKill = false)
    {
        return _safeCleaningService != null
            ? await _safeCleaningService.CloseBrowsersAsync(browserIds, forceKill)
            : null;
    }
}
