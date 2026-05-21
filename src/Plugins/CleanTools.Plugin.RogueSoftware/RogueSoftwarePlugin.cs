using System.Runtime.Versioning;
using CleanTools.Plugins.RogueSoftware.Data;
using CleanTools.Plugins.RogueSoftware.Detection;
using CleanTools.Plugins.RogueSoftware.Models;
using CleanTools.Plugins.RogueSoftware.Scanners;
using CleanTools.SDK.Abstractions;
using CleanTools.SDK.Base;
using CleanTools.SDK.Enums;
using CleanTools.SDK.Models;
using Microsoft.Extensions.Logging;

namespace CleanTools.Plugins.RogueSoftware;

/// <summary>
/// 流氓软件清理插件
/// 使用多维度检测：目录特征 + 数字签名 + 进程/服务/任务扫描
/// 参考 SoftCnKiller 的检测方案并增强
/// </summary>
[SupportedOSPlatform("windows")]
public class RogueSoftwarePlugin : BaseCleanerPlugin
{
    private readonly ILogger<RogueSoftwarePlugin> _logger;
    private RogueRuleService? _ruleService;
    private RogueRuleUpdateService? _updateService;
    private string? _databasePath;

    // 扫描器列表
    private readonly List<IRogueScanner> _scanners;

    // 进程终止器 - 用于清理前终止占用进程
    private readonly ProcessKiller _processKiller;

    // 文件锁定解除器 - 用于解锁被占用的文件
    private readonly FileLockResolver _fileLockResolver;

    // 强力卸载器 - 用于卸载有自我保护的软件
    private readonly ForceUninstaller _forceUninstaller;

    public RogueSoftwarePlugin(ILogger<RogueSoftwarePlugin> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));

        // 初始化扫描器
        _scanners = new List<IRogueScanner>
        {
            new ProcessScanner(logger),
            new ServiceScanner(logger),
            new ScheduledTaskScanner(logger),
            new RegistryScanner(logger),
            new DriverScanner(logger),
            new DirectoryScanner(logger)  // 目录扫描器 - 扫描程序安装目录
        };

        // 初始化进程终止器
        _processKiller = new ProcessKiller(logger);

        // 初始化文件锁定解除器
        _fileLockResolver = new FileLockResolver(logger);

        // 初始化强力卸载器
        _forceUninstaller = new ForceUninstaller(logger);
    }

    public override PluginInfo Info { get; } = new()
    {
        Id = "com.cleantools.builtin.roguesoftware",
        Name = "流氓软件清理",
        Category = "安全清理",
        Description = "检测和清理常见流氓软件、弹窗广告、捆绑安装软件",
        Icon = "ShieldAlert"
    };

    public override async Task InitializeAsync(IPluginContext context)
    {
        await base.InitializeAsync(context);

        // 初始化规则服务
        _databasePath = GetDatabasePath();
        _ruleService = new RogueRuleService(_logger, _databasePath);
        _updateService = new RogueRuleUpdateService(_logger, _databasePath);

        _logger.LogInformation("流氓软件清理插件初始化完成");
    }

    /// <summary>
    /// 获取更新服务（供 UI 调用）
    /// </summary>
    public RogueRuleUpdateService? GetUpdateService() => _updateService;

    /// <summary>
    /// 获取规则服务（供 UI 调用）
    /// </summary>
    public RogueRuleService? GetRuleService() => _ruleService;

    /// <summary>
    /// 从 Gitee 更新规则
    /// </summary>
    public async Task<RogueRuleUpdateService.UpdateResult> UpdateRulesFromGiteeAsync(
        IProgress<string>? progress = null,
        CancellationToken cancellationToken = default)
    {
        if (_updateService == null)
        {
            return new RogueRuleUpdateService.UpdateResult
            {
                Success = false,
                Message = "更新服务未初始化"
            };
        }

        var result = await _updateService.UpdateFromGiteeAsync(progress, cancellationToken);

        // 更新成功后重新加载规则
        if (result.Success)
        {
            _ruleService?.ReloadRules();
        }

        return result;
    }

    /// <summary>
    /// 从本地文件导入规则
    /// </summary>
    public async Task<RogueRuleUpdateService.UpdateResult> ImportRulesFromLocalAsync(
        string folderFilePath,
        string signFilePath,
        string? whiteFilePath = null,
        IProgress<string>? progress = null)
    {
        if (_updateService == null)
        {
            return new RogueRuleUpdateService.UpdateResult
            {
                Success = false,
                Message = "更新服务未初始化"
            };
        }

        var result = await _updateService.ImportFromLocalFilesAsync(
            folderFilePath, signFilePath, whiteFilePath, progress);

        if (result.Success)
        {
            _ruleService?.ReloadRules();
        }

        return result;
    }

    /// <summary>
    /// 获取上次更新时间
    /// </summary>
    public DateTime? GetLastUpdateTime() => _updateService?.GetLastUpdateTime();

    /// <summary>
    /// 获取规则统计
    /// </summary>
    public (int folders, int signatures, int whitelist) GetRuleStats()
        => _updateService?.GetRuleStats() ?? (0, 0, 0);

    private string GetDatabasePath()
    {
        // 获取数据库路径
        var appDir = AppDomain.CurrentDomain.BaseDirectory;
        var dbPath = Path.Combine(appDir, "data", "FileTypes.db");
        if (File.Exists(dbPath)) return dbPath;

        // 开发环境路径
        var devPath = Path.Combine(appDir, "..", "..", "..", "..", "data", "FileTypes.db");
        if (File.Exists(devPath)) return Path.GetFullPath(devPath);

        return dbPath;
    }

    public override async Task<PluginScanResult> ScanAsync(
        ScanOptions options,
        IProgress<ScanProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        EnsureInitialized();

        if (_ruleService == null)
        {
            return new PluginScanResult
            {
                PluginId = Info.Id,
                DisplayName = Info.Name,
                Icon = Info.Icon,
                Success = false,
                ErrorMessage = "规则服务未初始化"
            };
        }

        _logger.LogInformation("开始扫描流氓软件");

        try
        {
            // 重新加载规则
            _ruleService.ReloadRules();

            // 收集所有扫描结果
            var allItems = new List<RogueItem>();
            var scannerCount = _scanners.Count;
            var currentScanner = 0;

            foreach (var scanner in _scanners)
            {
                if (cancellationToken.IsCancellationRequested)
                    break;

                currentScanner++;
                var baseProgress = (currentScanner - 1) * 100 / scannerCount;

                ReportScanProgress(progress, $"{scanner.Name}...", baseProgress);

                var scannerProgress = new Progress<ScanProgress>(p =>
                {
                    var adjustedProgress = baseProgress + p.Percentage / scannerCount;
                    ReportScanProgress(progress, $"{scanner.Name}: {p.Status}", adjustedProgress);
                });

                try
                {
                    var items = await scanner.ScanAsync(_ruleService, scannerProgress, cancellationToken);
                    allItems.AddRange(items);
                    _logger.LogInformation("{Scanner} 发现 {Count} 个可疑项", scanner.Name, items.Count);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "{Scanner} 扫描失败", scanner.Name);
                }
            }

            // 扫描已安装程序（保留原有逻辑）
            ReportScanProgress(progress, "扫描已安装程序...", 90);
            var installedItems = await ScanInstalledProgramsAsync(cancellationToken);
            allItems.AddRange(installedItems.Select(ConvertToRogueItem));

            ReportScanProgress(progress, "整理扫描结果...", 95);

            // 按风险等级分组
            var groups = GroupByRiskLevel(allItems);

            ReportScanProgress(progress, "扫描完成", 100);

            var totalCount = allItems.Count;
            _logger.LogInformation("流氓软件扫描完成，共发现 {Count} 个可疑项", totalCount);

            return new PluginScanResult
            {
                PluginId = Info.Id,
                DisplayName = Info.Name,
                Icon = Info.Icon,
                Success = true,
                Groups = groups
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "扫描流氓软件失败");
            return new PluginScanResult
            {
                PluginId = Info.Id,
                DisplayName = Info.Name,
                Icon = Info.Icon,
                Success = false,
                ErrorMessage = $"扫描失败: {ex.Message}"
            };
        }
    }

    /// <summary>
    /// 按风险等级分组
    /// </summary>
    private List<ScanResultGroup> GroupByRiskLevel(List<RogueItem> items)
    {
        var groups = new List<ScanResultGroup>();

        // 高危组（确认的流氓软件）
        var highRiskItems = items.Where(i => i.Assessment.Level == RiskLevel.High).ToList();
        if (highRiskItems.Count > 0)
        {
            groups.Add(new ScanResultGroup
            {
                Name = "高危项目",
                Description = $"确认的流氓软件，建议立即清理 ({highRiskItems.Count} 项)",
                Items = highRiskItems.Select(ConvertToCleanItem).ToList()
            });
        }

        // 中危组（可疑项目）
        var mediumRiskItems = items.Where(i => i.Assessment.Level == RiskLevel.Medium).ToList();
        if (mediumRiskItems.Count > 0)
        {
            groups.Add(new ScanResultGroup
            {
                Name = "可疑项目",
                Description = $"可能的流氓软件，请确认后清理 ({mediumRiskItems.Count} 项)",
                Items = mediumRiskItems.Select(ConvertToCleanItem).ToList()
            });
        }

        // 低危组（仅提醒）
        var lowRiskItems = items.Where(i => i.Assessment.Level == RiskLevel.Low).ToList();
        if (lowRiskItems.Count > 0)
        {
            groups.Add(new ScanResultGroup
            {
                Name = "低危提醒",
                Description = $"风险较低的项目，可选择性处理 ({lowRiskItems.Count} 项)",
                Items = lowRiskItems.Select(ConvertToCleanItem).ToList()
            });
        }

        return groups;
    }

    /// <summary>
    /// 将 RogueItem 转换为 CleanItem
    /// </summary>
    private CleanItem ConvertToCleanItem(RogueItem item)
    {
        return new CleanItem
        {
            PluginId = Info.Id,
            Name = item.Name,
            Path = item.Path,
            Size = item.Size,
            Type = GetCleanItemType(item.ItemType),
            Category = GetCategoryName(item.ItemType),
            Description = BuildDescription(item),
            Risk = item.RiskLevel,
            IsSelected = item.DefaultSelected, // 高危默认选中
            ExtendedData = new Dictionary<string, object>
            {
                ["RogueItemType"] = item.ItemType,
                ["ProcessId"] = item.ProcessId ?? 0,
                ["ServiceName"] = item.ServiceName ?? "",
                ["TaskName"] = item.TaskName ?? "",
                ["RegistryKeyPath"] = item.RegistryKeyPath ?? "",
                ["RegistryValueName"] = item.RegistryValueName ?? "",
                ["RiskScore"] = item.Assessment.Score,
                ["RiskReasons"] = string.Join("; ", item.Assessment.Reasons)
            }
        };
    }

    /// <summary>
    /// 将 CleanItem 转换为 RogueItem（用于旧代码兼容）
    /// </summary>
    private RogueItem ConvertToRogueItem(CleanItem item)
    {
        return new RogueItem
        {
            Name = item.Name,
            Path = item.Path,
            Size = item.Size,
            ItemType = item.Type == CleanItemType.Application ? RogueItemType.Application : RogueItemType.Folder,
            Description = item.Description,
            Assessment = new RiskAssessment
            {
                Score = item.Risk == RiskLevel.High ? 70 : (item.Risk == RiskLevel.Medium ? 50 : 30),
                Level = item.Risk
            },
            Publisher = item.Description,
            Source = "InstalledProgramScanner"
        };
    }

    private static CleanItemType GetCleanItemType(RogueItemType type) => type switch
    {
        RogueItemType.Process => CleanItemType.Application,
        RogueItemType.Service => CleanItemType.Application,
        RogueItemType.ScheduledTask => CleanItemType.RegistryKey,
        RogueItemType.Driver => CleanItemType.Application,
        RogueItemType.RegistryStartup => CleanItemType.RegistryKey,
        RogueItemType.File => CleanItemType.File,
        RogueItemType.Folder => CleanItemType.Folder,
        RogueItemType.Application => CleanItemType.Application,
        _ => CleanItemType.Custom
    };

    private static string GetCategoryName(RogueItemType type) => type switch
    {
        RogueItemType.Process => "可疑进程",
        RogueItemType.Service => "可疑服务",
        RogueItemType.ScheduledTask => "可疑计划任务",
        RogueItemType.Driver => "可疑驱动",
        RogueItemType.RegistryStartup => "可疑启动项",
        RogueItemType.File => "可疑文件",
        RogueItemType.Folder => "可疑目录",
        RogueItemType.Application => "可疑程序",
        _ => "其他"
    };

    private static string BuildDescription(RogueItem item)
    {
        var desc = item.Description;

        // 添加风险原因
        if (item.Assessment.Reasons.Count > 0)
        {
            desc += $" | 风险: {string.Join(", ", item.Assessment.Reasons)}";
        }

        // 添加签名信息
        if (!string.IsNullOrEmpty(item.Signer))
        {
            desc += $" | 签名: {item.Signer}";
        }
        else if (!item.HasValidSignature)
        {
            desc += " | 无数字签名";
        }

        return desc;
    }

    /// <summary>
    /// 添加路径到白名单
    /// </summary>
    public void AddToWhitelist(string path)
    {
        _ruleService?.AddToWhitelist(path);
    }

    #region 已安装程序扫描（保留原有逻辑）

    private Task<List<CleanItem>> ScanInstalledProgramsAsync(CancellationToken cancellationToken)
    {
        var items = new List<CleanItem>();

        if (_ruleService == null)
            return Task.FromResult(items);

        try
        {
            // 扫描 32 位程序
            ScanRegistryUninstall(
                @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall",
                items, cancellationToken);

            // 扫描 64 位程序
            ScanRegistryUninstall(
                @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall",
                items, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "扫描已安装程序失败");
        }

        return Task.FromResult(items);
    }

    private void ScanRegistryUninstall(string keyPath, List<CleanItem> items, CancellationToken cancellationToken)
    {
        if (_ruleService == null) return;

        try
        {
            using var key = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(keyPath);
            if (key == null) return;

            var folderPatterns = _ruleService.GetFolderPatterns();
            var signatures = _ruleService.GetSignatures();
            var whitelist = _ruleService.GetWhitelist();
            var excludePaths = _ruleService.GetExcludePaths();

            foreach (var subKeyName in key.GetSubKeyNames())
            {
                if (cancellationToken.IsCancellationRequested) break;

                try
                {
                    using var subKey = key.OpenSubKey(subKeyName);
                    if (subKey == null) continue;

                    var displayName = subKey.GetValue("DisplayName")?.ToString();
                    var installLocation = subKey.GetValue("InstallLocation")?.ToString();
                    var uninstallString = subKey.GetValue("UninstallString")?.ToString();
                    var publisher = subKey.GetValue("Publisher")?.ToString();

                    if (string.IsNullOrEmpty(displayName)) continue;

                    // 检查是否在白名单中
                    if (IsWhitelisted(installLocation, whitelist) || IsWhitelisted(displayName, whitelist))
                        continue;

                    // 检查是否在排除路径中
                    if (IsExcludedPath(installLocation, excludePaths))
                        continue;

                    // 检查安装目录是否匹配流氓软件特征
                    var matchedByFolder = !string.IsNullOrEmpty(installLocation) &&
                                          IsRogueFolderMatch(installLocation, folderPatterns);

                    // 检查发布者是否在签名黑名单中
                    var matchedBySignature = !string.IsNullOrEmpty(publisher) &&
                                             signatures.Any(s => publisher.Contains(s, StringComparison.OrdinalIgnoreCase));

                    if (matchedByFolder || matchedBySignature)
                    {
                        var reason = matchedByFolder ? "目录特征匹配" : $"签名黑名单: {publisher}";
                        items.Add(new CleanItem
                        {
                            PluginId = Info.Id,
                            Name = displayName,
                            Path = installLocation ?? uninstallString ?? subKeyName,
                            Size = 0,
                            Type = CleanItemType.Application,
                            Category = "可疑已安装程序",
                            Description = $"检测到可疑程序: {displayName} ({reason})",
                            Risk = matchedByFolder && matchedBySignature ? RiskLevel.High : RiskLevel.Medium
                        });
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogDebug(ex, "读取注册表项失败: {Key}", subKeyName);
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "扫描注册表失败: {Path}", keyPath);
        }
    }

    private bool IsRogueFolderMatch(string path, HashSet<string> folderPatterns)
    {
        if (string.IsNullOrEmpty(path) || folderPatterns.Count == 0)
            return false;

        var normalizedPath = path.Replace('/', '\\');
        if (!normalizedPath.EndsWith('\\'))
            normalizedPath += '\\';

        foreach (var pattern in folderPatterns)
        {
            if (normalizedPath.Contains(pattern, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private bool IsWhitelisted(string? path, HashSet<string> whitelist)
    {
        if (string.IsNullOrEmpty(path) || whitelist.Count == 0)
            return false;

        foreach (var pattern in whitelist)
        {
            if (path.Contains(pattern, StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }

    private bool IsExcludedPath(string? path, HashSet<string> excludePaths)
    {
        if (string.IsNullOrEmpty(path) || excludePaths.Count == 0)
            return false;

        foreach (var pattern in excludePaths)
        {
            if (path.Contains(pattern, StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }

    #endregion

    public override Task<CleanResult> CleanAsync(
        IEnumerable<CleanItem> items,
        CleanOptions options,
        IProgress<CleanProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        EnsureInitialized();

        var itemList = items.ToList();
        var totalCount = itemList.Count;
        var deletedCount = 0;
        var totalSize = 0L;
        var successItems = new List<CleanItem>();
        var failedItems = new List<CleanItem>();
        var failureReasons = new Dictionary<string, string>();

        _logger.LogInformation("开始清理 {Count} 个可疑项目", totalCount);

        foreach (var item in itemList)
        {
            if (cancellationToken.IsCancellationRequested) break;

            try
            {
                var rogueItemType = RogueItemType.File;
                if (item.ExtendedData?.TryGetValue("RogueItemType", out var typeObj) == true &&
                    typeObj is RogueItemType rit)
                {
                    rogueItemType = rit;
                }

                var success = CleanRogueItem(item, rogueItemType, out var failureReason);

                if (success)
                {
                    deletedCount++;
                    totalSize += item.Size;
                    successItems.Add(item);
                }
                else
                {
                    failedItems.Add(item);
                    if (!string.IsNullOrEmpty(failureReason))
                    {
                        failureReasons[item.Path] = failureReason;
                    }
                }
            }
            catch (Exception ex)
            {
                failedItems.Add(item);
                failureReasons[item.Path] = ex.Message;
                _logger.LogWarning(ex, "清理失败: {Path}", item.Path);
            }

            ReportCleanProgress(progress, deletedCount + failedItems.Count, totalCount, totalSize, item.Path);
        }

        _logger.LogInformation("清理完成，成功 {Success}，失败 {Failed}", deletedCount, failedItems.Count);

        return Task.FromResult(new CleanResult
        {
            Success = failedItems.Count == 0,
            FreedSpace = totalSize,
            CleanedItems = deletedCount,
            TotalItems = totalCount,
            SuccessItems = successItems,
            FailedItems = failedItems,
            FailureReasons = failureReasons,
            Status = deletedCount > 0 ? CleanStatus.Completed : CleanStatus.Failed,
            Message = $"清理完成：成功{deletedCount}个，需手动处理{failedItems.Count}个"
        });
    }

    /// <summary>
    /// 清理单个流氓软件项
    /// </summary>
    private bool CleanRogueItem(CleanItem item, RogueItemType type, out string? failureReason)
    {
        failureReason = null;

        switch (type)
        {
            case RogueItemType.Process:
                // 终止进程
                if (item.ExtendedData?.TryGetValue("ProcessId", out var pidObj) == true &&
                    pidObj is int pid && pid > 0)
                {
                    if (!ProcessScanner.TerminateProcess(pid))
                    {
                        // 检查是否为流氓杀毒软件
                        var processGuide = ForceUninstaller.GetRogueAntivirusGuide(item.Name, item.Path);
                        if (!string.IsNullOrEmpty(processGuide))
                        {
                            failureReason = $"该软件使用内核级自我保护，无法强制终止。{processGuide}";
                        }
                        else
                        {
                            failureReason = "无法终止进程。该程序可能有自我保护机制，请先关闭其自我保护功能，或从控制面板卸载";
                        }
                        return false;
                    }
                }
                // 终止后尝试删除文件
                if (File.Exists(item.Path))
                {
                    try
                    {
                        File.Delete(item.Path);
                    }
                    catch
                    {
                        // 进程已终止，文件删除失败可以忽略
                    }
                }
                return true;

            case RogueItemType.Service:
                // 停止并禁用服务
                if (item.ExtendedData?.TryGetValue("ServiceName", out var svcObj) == true &&
                    svcObj is string svcName && !string.IsNullOrEmpty(svcName))
                {
                    ServiceScanner.StopService(svcName);
                    if (!ServiceScanner.DisableService(svcName))
                    {
                        // 检查是否为流氓杀毒软件
                        var serviceGuide = ForceUninstaller.GetRogueAntivirusGuide(item.Name, item.Path);
                        if (!string.IsNullOrEmpty(serviceGuide))
                        {
                            failureReason = $"该服务受内核驱动保护，无法禁用。{serviceGuide}";
                        }
                        else
                        {
                            failureReason = "无法禁用服务。该程序可能有自我保护，需要先在程序设置中关闭自我保护功能";
                        }
                        return false;
                    }
                }
                return true;

            case RogueItemType.ScheduledTask:
                // 删除或禁用计划任务
                if (item.ExtendedData?.TryGetValue("TaskName", out var taskObj) == true &&
                    taskObj is string taskName && !string.IsNullOrEmpty(taskName))
                {
                    if (!ScheduledTaskScanner.DeleteTask(taskName))
                    {
                        // 删除失败尝试禁用
                        if (!ScheduledTaskScanner.DisableTask(taskName))
                        {
                            failureReason = "无法删除或禁用计划任务";
                            return false;
                        }
                    }
                }
                return true;

            case RogueItemType.RegistryStartup:
                // 删除注册表启动项
                if (item.ExtendedData?.TryGetValue("RegistryKeyPath", out var keyPathObj) == true &&
                    item.ExtendedData.TryGetValue("RegistryValueName", out var valueNameObj) == true &&
                    keyPathObj is string keyPath && valueNameObj is string valueName)
                {
                    if (!DeleteRegistryStartup(keyPath, valueName))
                    {
                        failureReason = "无法删除注册表启动项";
                        return false;
                    }
                }
                // 同时尝试删除启动文件夹中的文件
                if (File.Exists(item.Path))
                {
                    try { File.Delete(item.Path); } catch { }
                }
                return true;

            case RogueItemType.Driver:
                // 禁用驱动（需要重启才能生效）
                if (item.ExtendedData?.TryGetValue("ServiceName", out var drvSvcObj) == true &&
                    drvSvcObj is string drvSvcName && !string.IsNullOrEmpty(drvSvcName))
                {
                    if (!DriverScanner.DisableDriver(drvSvcName))
                    {
                        failureReason = "无法禁用驱动，可能需要管理员权限";
                        return false;
                    }
                    _logger.LogInformation("已禁用驱动 {Driver}，需要重启生效", drvSvcName);
                }
                return true;

            case RogueItemType.File:
                if (File.Exists(item.Path))
                {
                    // 使用 FileLockResolver 自动解锁并删除
                    if (!_fileLockResolver.DeleteFileWithUnlock(item.Path))
                    {
                        failureReason = "无法删除文件，可能被系统进程占用";
                        return false;
                    }
                }
                return true;

            case RogueItemType.Folder:
                if (Directory.Exists(item.Path))
                {
                    // 先终止目录下运行的进程（exe 在该目录）
                    var processTerminated = _processKiller.TerminateProcessesInDirectory(item.Path);
                    if (processTerminated > 0)
                    {
                        _logger.LogInformation("已终止 {Count} 个目录内进程", processTerminated);
                    }

                    // 使用 FileLockResolver 解锁文件句柄并删除目录
                    if (!_fileLockResolver.DeleteDirectoryWithUnlock(item.Path))
                    {
                        failureReason = "无法删除目录，部分文件被占用";
                        return false;
                    }
                }
                return true;

            case RogueItemType.Application:
                var installPath = item.Path;
                var displayName = item.Name;

                // 检查是否为捆绑类软件（有自我保护）
                var isBundleware = item.ExtendedData?.TryGetValue("Category", out var catObj) == true &&
                                   catObj?.ToString() == "Bundleware";

                if (isBundleware)
                {
                    // 捆绑类软件使用强力卸载器
                    _logger.LogInformation("使用强力卸载器处理捆绑软件: {Name}", displayName);

                    var result = _forceUninstaller.ForceUninstall(displayName, installPath);
                    _logger.LogInformation("强力卸载结果: {Summary}", result.GetSummary());

                    if (result.FullyRemoved)
                    {
                        return true;
                    }

                    if (result.RequiresReboot)
                    {
                        failureReason = $"需要重启完成清理 ({result.MarkedForRebootDelete} 项待删除)";
                        // 标记为部分成功，需要重启
                        item.ExtendedData ??= new Dictionary<string, object>();
                        item.ExtendedData["RequiresReboot"] = true;
                        item.ExtendedData["PendingDeleteCount"] = result.MarkedForRebootDelete;
                        return true; // 返回成功，但提示需要重启
                    }

                    failureReason = result.GetSummary();
                    return result.SilentUninstallSuccess || result.DisabledServices.Count > 0;
                }

                // 普通流氓软件 - 使用简单卸载流程
                // 先终止相关进程
                if (!string.IsNullOrEmpty(installPath) && Directory.Exists(installPath))
                {
                    var terminated = _processKiller.TerminateProcessesInDirectory(installPath);
                    if (terminated > 0)
                    {
                        _logger.LogInformation("卸载前已终止 {Count} 个相关进程", terminated);
                        Thread.Sleep(1000);
                    }
                }

                // 尝试执行静默卸载
                if (item.ExtendedData?.TryGetValue("UninstallString", out var uninstallObj) == true &&
                    uninstallObj is string uninstallString && !string.IsNullOrEmpty(uninstallString))
                {
                    try
                    {
                        var silentUninstall = GetSilentUninstallCommand(uninstallString);
                        _logger.LogInformation("执行卸载命令: {Command}", silentUninstall);

                        var psi = new System.Diagnostics.ProcessStartInfo
                        {
                            FileName = "cmd.exe",
                            Arguments = $"/c {silentUninstall}",
                            UseShellExecute = false,
                            CreateNoWindow = true,
                            WindowStyle = System.Diagnostics.ProcessWindowStyle.Hidden
                        };

                        using var process = System.Diagnostics.Process.Start(psi);
                        process?.WaitForExit(60000);

                        if (!string.IsNullOrEmpty(installPath) && !Directory.Exists(installPath))
                        {
                            return true;
                        }

                        // 卸载程序执行了但目录还在，尝试强制删除
                        if (!string.IsNullOrEmpty(installPath) && Directory.Exists(installPath))
                        {
                            if (_fileLockResolver.DeleteDirectoryWithUnlock(installPath))
                            {
                                return true;
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "自动卸载失败: {Path}", item.Path);
                    }
                }

                // 检查是否为流氓杀毒软件，提供更详细的说明
                var rogueGuide = ForceUninstaller.GetRogueAntivirusGuide(item.Name, installPath);
                if (!string.IsNullOrEmpty(rogueGuide))
                {
                    failureReason = rogueGuide;
                }
                else
                {
                    failureReason = "自动卸载失败，请从控制面板手动卸载此程序";
                }
                return false;

            default:
                failureReason = "不支持的项目类型";
                return false;
        }
    }

    /// <summary>
    /// 删除注册表启动项
    /// </summary>
    private bool DeleteRegistryStartup(string keyPath, string valueName)
    {
        try
        {
            // 解析键路径
            Microsoft.Win32.RegistryKey? baseKey = null;
            string subKeyPath;

            if (keyPath.StartsWith("HKCU\\"))
            {
                baseKey = Microsoft.Win32.Registry.CurrentUser;
                subKeyPath = keyPath.Substring(5);
            }
            else if (keyPath.StartsWith("HKLM\\"))
            {
                baseKey = Microsoft.Win32.Registry.LocalMachine;
                subKeyPath = keyPath.Substring(5);
            }
            else
            {
                return false;
            }

            using var key = baseKey.OpenSubKey(subKeyPath, writable: true);
            if (key != null)
            {
                key.DeleteValue(valueName, throwOnMissingValue: false);
                return true;
            }

            return false;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "删除注册表启动项失败: {KeyPath}\\{ValueName}", keyPath, valueName);
            return false;
        }
    }

    /// <summary>
    /// 获取静默卸载命令
    /// </summary>
    private static string GetSilentUninstallCommand(string uninstallString)
    {
        // 已包含静默参数的直接返回
        if (uninstallString.Contains("/S", StringComparison.OrdinalIgnoreCase) ||
            uninstallString.Contains("/silent", StringComparison.OrdinalIgnoreCase) ||
            uninstallString.Contains("/quiet", StringComparison.OrdinalIgnoreCase) ||
            uninstallString.Contains("/qn", StringComparison.OrdinalIgnoreCase))
        {
            return uninstallString;
        }

        // 根据卸载程序类型添加静默参数
        var lowerCmd = uninstallString.ToLowerInvariant();

        // NSIS 安装程序
        if (lowerCmd.Contains("unins") || lowerCmd.Contains("uninst"))
        {
            return $"{uninstallString} /S";
        }

        // MSI 卸载
        if (lowerCmd.Contains("msiexec"))
        {
            if (!uninstallString.Contains("/qn", StringComparison.OrdinalIgnoreCase))
            {
                return $"{uninstallString} /qn /norestart";
            }
        }

        // Inno Setup
        if (lowerCmd.Contains("unins000"))
        {
            return $"{uninstallString} /VERYSILENT /SUPPRESSMSGBOXES /NORESTART";
        }

        // 默认添加常用静默参数
        return $"{uninstallString} /S /silent /quiet";
    }
}
