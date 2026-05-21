using System.Diagnostics;
using System.Runtime.InteropServices;
using System.ServiceProcess;
using Microsoft.Extensions.Logging;
using Microsoft.Win32;

namespace CleanTools.Plugins.RogueSoftware.Detection;

/// <summary>
/// 强力卸载器 - 用于清理有自我保护机制的软件
/// 策略: 静默卸载 -> 禁用保护 -> 重启后删除
/// </summary>
public class ForceUninstaller
{
    private readonly ILogger? _logger;

    // 重启后删除标志
    private const int MOVEFILE_DELAY_UNTIL_REBOOT = 0x4;

    // 受保护的正规杀毒软件（只有火绒，其他国产杀毒都是流氓软件需要清理）
    private static readonly Dictionary<string, AntivirusInfo> ProtectedAntiviruses = new(StringComparer.OrdinalIgnoreCase)
    {
        { "Huorong", new AntivirusInfo("火绒安全", "HipsDaemon", "HipsTray",
            "火绒安全是正规杀毒软件，如需卸载请在火绒设置中关闭自我保护后手动卸载") },
        { "sysdiag", new AntivirusInfo("火绒安全", "HipsDaemon", "HipsTray",
            "火绒安全是正规杀毒软件") }
    };

    // 流氓杀毒软件的保护服务（需要先禁用才能卸载）
    private static readonly Dictionary<string, string[]> RogueAntivirusServices = new(StringComparer.OrdinalIgnoreCase)
    {
        { "360", new[] { "zhudongfangyu", "360rp", "ZhuDongFangYu", "360sd", "360safemon" } },
        { "360Safe", new[] { "zhudongfangyu", "360rp", "ZhuDongFangYu", "360sd" } },
        { "QQPCMgr", new[] { "QQPCRTP", "QQPCMgr", "QPCore" } },
        { "Tencent", new[] { "QQPCRTP", "QQPCMgr" } },
        { "KingSoft", new[] { "KSafeSvc", "KSafeTray", "kavstart" } },
        { "Duba", new[] { "KSafeSvc", "kavstart" } },
        { "Rising", new[] { "RsRavMon", "RsScanSrv", "rsnetsvr" } },
        { "2345Safe", new[] { "2345SafeSvc", "2345Explorer" } }
    };

    // 流氓杀毒软件的手动卸载说明
    private static readonly Dictionary<string, string> RogueAntivirusGuides = new(StringComparer.OrdinalIgnoreCase)
    {
        { "360", "360使用内核驱动保护自己。手动卸载方法：1.打开360主界面→设置→安全防护中心→关闭\"自我保护\" 2.通过控制面板卸载 3.或重启进入安全模式后删除C:\\Program Files (x86)\\360目录" },
        { "360Safe", "360安全卫士使用内核驱动拦截卸载。手动方法：设置→安全防护中心→关闭自我保护→控制面板卸载。或进入安全模式删除" },
        { "QQPCMgr", "腾讯电脑管家有自保护机制。手动卸载：1.打开电脑管家→右上角菜单→设置中心→自保护→关闭 2.控制面板卸载 3.或安全模式删除C:\\Program Files (x86)\\Tencent\\QQPCMgr" },
        { "Tencent", "腾讯软件有自保护。关闭方法：电脑管家设置中心→自保护→关闭，然后从控制面板卸载" },
        { "KingSoft", "金山毒霸有自保护。手动方法：打开金山毒霸→设置→安全设置→关闭自我保护→控制面板卸载" },
        { "Duba", "金山毒霸(Duba)有自保护机制。需要先在设置中关闭自我保护，再从控制面板卸载" },
        { "Rising", "瑞星杀毒有自保护。手动方法：瑞星设置→防护设置→关闭自我保护→控制面板卸载" },
        { "2345Safe", "2345安全卫士需要从控制面板卸载，或进入安全模式删除安装目录" }
    };

    // 常见流氓软件名称映射（目录名/代码名 -> 可能的注册表显示名）
    private static readonly Dictionary<string, string[]> KnownSoftwareNames = new(StringComparer.OrdinalIgnoreCase)
    {
        // 鲁大师及相关
        { "LuDaShi", new[] { "鲁大师", "LuDaShi", "Ludashi", "鲁大师2024", "鲁大师电脑版", "ComputerZ" } },
        { "ComputerZ", new[] { "鲁大师", "ComputerZ", "ComputerZTiny" } },
        // 易清理
        { "EasyClean", new[] { "一键清理", "易清理", "EasyClean", "一键清理大师", "Easy Clean", "EasyCleanup" } },
        // 2345 系列
        { "2345", new[] { "2345", "2345看图王", "2345浏览器", "2345加速浏览器", "2345好压", "2345王牌" } },
        // 大文件清理
        { "LargeFileClean", new[] { "大文件清理", "LargeFileClean", "大文件清理助手", "磁盘清理" } },
        // 芒果压缩
        { "MangoZip", new[] { "芒果压缩", "MangoZip", "Mango", "芒果解压" } },
        // 小鸟壁纸
        { "BirdWallpaper", new[] { "小鸟壁纸", "BirdWallpaper", "Bird Wallpaper", "壁纸小鸟" } },
        // 光环桌面
        { "HaloDesktop", new[] { "光环桌面", "Halo Desktop", "HaloDesktop", "元气桌面", "HD Desktop" } },
        // 极光PDF
        { "MasterPDF", new[] { "极光PDF", "Master PDF", "MasterPDF", "极光PDF阅读器", "PDF阅读器" } },
        // 酷狗音乐
        { "KuGou", new[] { "酷狗音乐", "酷狗", "KuGou", "KuGou Music", "Kugou8" } },
        // 360 系列
        { "360Safe", new[] { "360安全卫士", "360 Safe", "360杀毒", "360 Security", "360 Total Security" } },
        { "360", new[] { "360", "360安全", "360浏览器", "360驱动大师", "360压缩", "360看图" } },
        // 腾讯电脑管家
        { "QQPCMgr", new[] { "腾讯电脑管家", "QQ电脑管家", "电脑管家", "Tencent PCMgr", "PCMgr" } },
        // 金山系列
        { "KingSoft", new[] { "金山毒霸", "金山卫士", "Kingsoft", "猎豹", "金山清理大师", "Duba" } },
        // 瑞星杀毒
        { "Rising", new[] { "瑞星杀毒", "瑞星", "Rising", "瑞星安全" } },
        // 其他常见流氓
        { "LockerX", new[] { "LockerX", "锁屏", "桌面锁" } },
        { "LhpGuardianHome", new[] { "安全卫士", "Guardian", "GuardianHome", "家庭守护" } },
        { "TraGameScout", new[] { "游戏加速", "GameScout", "游戏助手", "Tra Game" } },
        { "FastZip", new[] { "快压", "FastZip", "KuaiYa", "快压解压" } },
        { "WinZip", new[] { "好压", "WinRAR广告版", "压缩软件" } },
        { "PDFReader", new[] { "PDF阅读器", "极速PDF", "迅读PDF", "福昕阅读器广告版" } }
    };

    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern bool MoveFileEx(string lpExistingFileName, string? lpNewFileName, int dwFlags);

    public ForceUninstaller(ILogger? logger = null)
    {
        _logger = logger;
    }

    /// <summary>
    /// 强力卸载软件
    /// </summary>
    /// <param name="displayName">显示名称（用于查找卸载信息）</param>
    /// <param name="installPath">安装路径</param>
    /// <returns>卸载结果</returns>
    public UninstallResult ForceUninstall(string displayName, string? installPath)
    {
        var result = new UninstallResult { DisplayName = displayName };

        // 检查是否为受保护的正规杀毒软件（只有火绒）
        var antivirusInfo = DetectProtectedAntivirus(displayName, installPath);
        if (antivirusInfo != null)
        {
            _logger?.LogWarning("检测到受保护的正规杀毒软件: {Name}，需要手动卸载", antivirusInfo.DisplayName);
            result.IsProtectedAntivirus = true;
            result.ManualUninstallGuide = antivirusInfo.ManualUninstallGuide;
            return result;
        }

        // 检查是否为流氓杀毒软件，需要先禁用保护服务
        var rogueAvServices = DetectRogueAntivirusServices(displayName, installPath);
        if (rogueAvServices.Count > 0)
        {
            _logger?.LogInformation("检测到流氓杀毒软件，尝试禁用保护服务: {Services}", string.Join(", ", rogueAvServices));
            foreach (var svc in rogueAvServices)
            {
                if (DisableService(svc))
                {
                    result.DisabledServices.Add(svc);
                    _logger?.LogInformation("已禁用保护服务: {Service}", svc);
                }
                // 额外尝试强制停止
                ForceStopService(svc);
            }
            // 等待服务停止
            Thread.Sleep(1000);
        }

        // 步骤1: 尝试静默卸载
        var uninstallInfo = FindUninstallInfo(displayName, installPath);
        if (uninstallInfo != null)
        {
            _logger?.LogInformation("找到卸载信息: {Name}", displayName);
            result.UninstallStringFound = true;

            if (TrySilentUninstall(uninstallInfo, out var uninstallError))
            {
                result.SilentUninstallSuccess = true;
                _logger?.LogInformation("静默卸载成功: {Name}", displayName);

                // 检查是否还有残留
                if (string.IsNullOrEmpty(installPath) || !Directory.Exists(installPath))
                {
                    result.FullyRemoved = true;
                    return result;
                }
            }
            else
            {
                result.SilentUninstallError = uninstallError;
                _logger?.LogWarning("静默卸载失败: {Name}, 原因: {Error}", displayName, uninstallError);
            }
        }

        // 步骤2: 禁用保护服务
        if (!string.IsNullOrEmpty(installPath))
        {
            var services = FindRelatedServices(installPath);
            foreach (var svc in services)
            {
                if (DisableService(svc))
                {
                    result.DisabledServices.Add(svc);
                    _logger?.LogInformation("已禁用服务: {Service}", svc);
                }
            }

            // 步骤3: 标记重启后删除
            var markedFiles = MarkForDeletionOnReboot(installPath);
            result.MarkedForRebootDelete = markedFiles;

            if (markedFiles > 0)
            {
                result.RequiresReboot = true;
                _logger?.LogInformation("已标记 {Count} 个文件/目录重启后删除", markedFiles);
            }
        }

        return result;
    }

    /// <summary>
    /// 获取流氓杀毒软件的手动卸载指南
    /// </summary>
    public static string? GetRogueAntivirusGuide(string displayName, string? installPath)
    {
        var folderName = !string.IsNullOrEmpty(installPath)
            ? Path.GetFileName(installPath.TrimEnd('\\', '/'))
            : null;

        foreach (var kvp in RogueAntivirusGuides)
        {
            if (displayName.Contains(kvp.Key, StringComparison.OrdinalIgnoreCase) ||
                kvp.Key.Contains(displayName, StringComparison.OrdinalIgnoreCase))
            {
                return kvp.Value;
            }

            if (!string.IsNullOrEmpty(folderName) &&
                (folderName.Contains(kvp.Key, StringComparison.OrdinalIgnoreCase) ||
                 kvp.Key.Contains(folderName, StringComparison.OrdinalIgnoreCase)))
            {
                return kvp.Value;
            }

            if (!string.IsNullOrEmpty(installPath) &&
                installPath.Contains(kvp.Key, StringComparison.OrdinalIgnoreCase))
            {
                return kvp.Value;
            }
        }

        return null;
    }

    /// <summary>
    /// 检测流氓杀毒软件的保护服务
    /// </summary>
    private List<string> DetectRogueAntivirusServices(string displayName, string? installPath)
    {
        var services = new List<string>();
        var folderName = !string.IsNullOrEmpty(installPath)
            ? Path.GetFileName(installPath.TrimEnd('\\', '/'))
            : null;

        foreach (var kvp in RogueAntivirusServices)
        {
            var matched = displayName.Contains(kvp.Key, StringComparison.OrdinalIgnoreCase) ||
                          kvp.Key.Contains(displayName, StringComparison.OrdinalIgnoreCase);

            if (!matched && !string.IsNullOrEmpty(folderName))
            {
                matched = folderName.Contains(kvp.Key, StringComparison.OrdinalIgnoreCase) ||
                          kvp.Key.Contains(folderName, StringComparison.OrdinalIgnoreCase);
            }

            if (!matched && !string.IsNullOrEmpty(installPath))
            {
                matched = installPath.Contains(kvp.Key, StringComparison.OrdinalIgnoreCase);
            }

            if (matched)
            {
                services.AddRange(kvp.Value);
            }
        }

        return services.Distinct().ToList();
    }

    /// <summary>
    /// 强制停止服务（使用多种方法）
    /// </summary>
    private void ForceStopService(string serviceName)
    {
        // 方法1: 使用 net stop
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = "net",
                Arguments = $"stop \"{serviceName}\" /y",
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            using var process = Process.Start(psi);
            process?.WaitForExit(5000);
        }
        catch { }

        // 方法2: 使用 sc stop
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = "sc",
                Arguments = $"stop \"{serviceName}\"",
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            using var process = Process.Start(psi);
            process?.WaitForExit(5000);
        }
        catch { }

        // 方法3: 尝试结束相关进程
        try
        {
            var processes = Process.GetProcessesByName(serviceName);
            foreach (var p in processes)
            {
                try
                {
                    p.Kill();
                    p.WaitForExit(3000);
                }
                catch { }
                finally
                {
                    p.Dispose();
                }
            }
        }
        catch { }
    }

    /// <summary>
    /// 检测是否为受保护的正规杀毒软件（只有火绒）
    /// </summary>
    private AntivirusInfo? DetectProtectedAntivirus(string displayName, string? installPath)
    {
        // 提取目录名
        var folderName = !string.IsNullOrEmpty(installPath)
            ? Path.GetFileName(installPath.TrimEnd('\\', '/'))
            : null;

        // 检查名称匹配
        foreach (var kvp in ProtectedAntiviruses)
        {
            // 检查 displayName
            if (displayName.Contains(kvp.Key, StringComparison.OrdinalIgnoreCase) ||
                kvp.Key.Contains(displayName, StringComparison.OrdinalIgnoreCase))
            {
                return kvp.Value;
            }

            // 检查目录名
            if (!string.IsNullOrEmpty(folderName) &&
                (folderName.Contains(kvp.Key, StringComparison.OrdinalIgnoreCase) ||
                 kvp.Key.Contains(folderName, StringComparison.OrdinalIgnoreCase)))
            {
                return kvp.Value;
            }

            // 检查路径包含
            if (!string.IsNullOrEmpty(installPath) &&
                installPath.Contains(kvp.Key, StringComparison.OrdinalIgnoreCase))
            {
                return kvp.Value;
            }
        }

        // 额外检查火绒路径特征
        if (!string.IsNullOrEmpty(installPath))
        {
            var lowerPath = installPath.ToLowerInvariant();

            // 只保护火绒安全
            if (lowerPath.Contains("huorong") || lowerPath.Contains("sysdiag"))
                return ProtectedAntiviruses.GetValueOrDefault("Huorong");
        }

        return null;
    }

    /// <summary>
    /// 查找软件的卸载信息
    /// </summary>
    private UninstallInfo? FindUninstallInfo(string displayName, string? installPath = null)
    {
        var paths = new[]
        {
            @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall",
            @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall"
        };

        // 提取目录名用于匹配
        var folderName = !string.IsNullOrEmpty(installPath)
            ? Path.GetFileName(installPath.TrimEnd('\\', '/'))
            : null;

        // 构建搜索名称列表（包含已知映射）
        var searchNames = new List<string> { displayName };
        if (!string.IsNullOrEmpty(folderName) && !folderName.Equals(displayName, StringComparison.OrdinalIgnoreCase))
        {
            searchNames.Add(folderName);
        }

        // 添加已知映射
        foreach (var kvp in KnownSoftwareNames)
        {
            if (displayName.Contains(kvp.Key, StringComparison.OrdinalIgnoreCase) ||
                kvp.Key.Contains(displayName, StringComparison.OrdinalIgnoreCase) ||
                (!string.IsNullOrEmpty(folderName) && folderName.Contains(kvp.Key, StringComparison.OrdinalIgnoreCase)))
            {
                searchNames.AddRange(kvp.Value);
            }
        }

        foreach (var path in paths)
        {
            using var key = Registry.LocalMachine.OpenSubKey(path);
            if (key == null) continue;

            foreach (var subKeyName in key.GetSubKeyNames())
            {
                try
                {
                    using var subKey = key.OpenSubKey(subKeyName);
                    if (subKey == null) continue;

                    var name = subKey.GetValue("DisplayName")?.ToString();
                    var location = subKey.GetValue("InstallLocation")?.ToString();
                    var uninstallStr = subKey.GetValue("UninstallString")?.ToString();

                    // 多种匹配方式
                    var matched = false;

                    // 1. 显示名称匹配（包括已知映射）
                    if (!string.IsNullOrEmpty(name))
                    {
                        foreach (var searchName in searchNames)
                        {
                            if (name.Contains(searchName, StringComparison.OrdinalIgnoreCase) ||
                                searchName.Contains(name, StringComparison.OrdinalIgnoreCase))
                            {
                                matched = true;
                                break;
                            }
                        }
                    }

                    // 2. 安装路径匹配
                    if (!matched && !string.IsNullOrEmpty(installPath) && !string.IsNullOrEmpty(location))
                    {
                        var normalizedInstall = Path.GetFullPath(installPath).TrimEnd('\\');
                        var normalizedLocation = Path.GetFullPath(location).TrimEnd('\\');
                        if (normalizedInstall.Equals(normalizedLocation, StringComparison.OrdinalIgnoreCase))
                        {
                            matched = true;
                        }
                    }

                    // 3. 卸载命令路径包含安装目录
                    if (!matched && !string.IsNullOrEmpty(installPath) && !string.IsNullOrEmpty(uninstallStr))
                    {
                        if (uninstallStr.Contains(installPath, StringComparison.OrdinalIgnoreCase))
                        {
                            matched = true;
                        }
                    }

                    // 4. 目录名匹配（最后手段）
                    if (!matched && !string.IsNullOrEmpty(folderName))
                    {
                        // 检查子键名或显示名是否包含目录名
                        if (subKeyName.Contains(folderName, StringComparison.OrdinalIgnoreCase) ||
                            (!string.IsNullOrEmpty(name) && name.Replace(" ", "").Contains(folderName, StringComparison.OrdinalIgnoreCase)))
                        {
                            matched = true;
                        }
                    }

                    if (matched)
                    {
                        return new UninstallInfo
                        {
                            DisplayName = name ?? displayName,
                            UninstallString = uninstallStr,
                            QuietUninstallString = subKey.GetValue("QuietUninstallString")?.ToString(),
                            InstallLocation = location,
                            Publisher = subKey.GetValue("Publisher")?.ToString()
                        };
                    }
                }
                catch
                {
                    // 继续下一个
                }
            }
        }

        return null;
    }

    /// <summary>
    /// 尝试静默卸载
    /// </summary>
    private bool TrySilentUninstall(UninstallInfo info, out string? error)
    {
        error = null;

        // 优先使用 QuietUninstallString
        var uninstallCmd = info.QuietUninstallString ?? info.UninstallString;
        if (string.IsNullOrEmpty(uninstallCmd))
        {
            error = "无卸载命令";
            return false;
        }

        // 添加静默参数
        var silentCmd = AddSilentArguments(uninstallCmd, info.Publisher);

        try
        {
            _logger?.LogDebug("执行卸载命令: {Command}", silentCmd);

            var psi = new ProcessStartInfo
            {
                FileName = "cmd.exe",
                Arguments = $"/c {silentCmd}",
                UseShellExecute = false,
                CreateNoWindow = true,
                WindowStyle = ProcessWindowStyle.Hidden,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };

            using var process = Process.Start(psi);
            if (process == null)
            {
                error = "无法启动卸载进程";
                return false;
            }

            // 等待卸载完成（最多2分钟）
            var completed = process.WaitForExit(120000);
            if (!completed)
            {
                process.Kill();
                error = "卸载超时";
                return false;
            }

            // 检查退出码
            if (process.ExitCode != 0)
            {
                error = $"卸载程序返回错误码: {process.ExitCode}";
                // 某些卸载程序返回非0也可能成功，继续检查
            }

            return true;
        }
        catch (Exception ex)
        {
            error = ex.Message;
            return false;
        }
    }

    /// <summary>
    /// 根据发布者添加静默参数
    /// </summary>
    private static string AddSilentArguments(string cmd, string? publisher)
    {
        var lowerCmd = cmd.ToLowerInvariant();
        var lowerPub = publisher?.ToLowerInvariant() ?? "";

        // 已有静默参数
        if (lowerCmd.Contains("/s") || lowerCmd.Contains("/silent") ||
            lowerCmd.Contains("/quiet") || lowerCmd.Contains("/qn"))
        {
            return cmd;
        }

        // 360 系列
        if (lowerPub.Contains("qihu") || lowerPub.Contains("360") || lowerPub.Contains("奇虎"))
        {
            return $"{cmd} /S /f"; // /f 强制
        }

        // 腾讯系列
        if (lowerPub.Contains("tencent") || lowerPub.Contains("腾讯"))
        {
            return $"{cmd} /S";
        }

        // 金山系列
        if (lowerPub.Contains("kingsoft") || lowerPub.Contains("金山") || lowerPub.Contains("cheetah"))
        {
            return $"{cmd} /S /FORCE";
        }

        // 瑞星
        if (lowerPub.Contains("rising") || lowerPub.Contains("瑞星"))
        {
            return $"{cmd} /S";
        }

        // MSI
        if (lowerCmd.Contains("msiexec"))
        {
            return $"{cmd} /qn /norestart";
        }

        // NSIS / Inno Setup
        if (lowerCmd.Contains("unins"))
        {
            return $"{cmd} /VERYSILENT /SUPPRESSMSGBOXES /NORESTART /SP-";
        }

        // 默认
        return $"{cmd} /S /silent /quiet";
    }

    /// <summary>
    /// 查找相关服务
    /// </summary>
    private List<string> FindRelatedServices(string installPath)
    {
        var services = new List<string>();
        var normalizedPath = Path.GetFullPath(installPath).ToLowerInvariant();

        try
        {
            using var servicesKey = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services");
            if (servicesKey == null) return services;

            foreach (var svcName in servicesKey.GetSubKeyNames())
            {
                try
                {
                    using var svcKey = servicesKey.OpenSubKey(svcName);
                    if (svcKey == null) continue;

                    var imagePath = svcKey.GetValue("ImagePath")?.ToString();
                    if (string.IsNullOrEmpty(imagePath)) continue;

                    // 清理路径
                    imagePath = imagePath.Trim('"').ToLowerInvariant();
                    if (imagePath.StartsWith("\\??\\"))
                        imagePath = imagePath.Substring(4);

                    if (imagePath.Contains(normalizedPath) ||
                        normalizedPath.Contains(Path.GetDirectoryName(imagePath) ?? ""))
                    {
                        services.Add(svcName);
                    }
                }
                catch
                {
                    // 继续下一个
                }
            }
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "查找相关服务失败");
        }

        return services;
    }

    /// <summary>
    /// 禁用服务
    /// </summary>
    private bool DisableService(string serviceName)
    {
        try
        {
            // 尝试停止服务
            try
            {
                using var sc = new ServiceController(serviceName);
                if (sc.Status != ServiceControllerStatus.Stopped)
                {
                    sc.Stop();
                    sc.WaitForStatus(ServiceControllerStatus.Stopped, TimeSpan.FromSeconds(10));
                }
            }
            catch
            {
                // 停止失败继续尝试禁用
            }

            // 禁用服务
            using var key = Registry.LocalMachine.OpenSubKey(
                $@"SYSTEM\CurrentControlSet\Services\{serviceName}", writable: true);

            if (key != null)
            {
                key.SetValue("Start", 4); // 4 = Disabled
                return true;
            }
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "禁用服务失败: {Service}", serviceName);
        }

        return false;
    }

    /// <summary>
    /// 标记文件/目录重启后删除
    /// </summary>
    private int MarkForDeletionOnReboot(string path)
    {
        var count = 0;

        if (!Directory.Exists(path) && !File.Exists(path))
            return 0;

        try
        {
            if (File.Exists(path))
            {
                if (MoveFileEx(path, null, MOVEFILE_DELAY_UNTIL_REBOOT))
                {
                    count++;
                }
                return count;
            }

            // 递归处理目录
            foreach (var file in Directory.EnumerateFiles(path, "*", SearchOption.AllDirectories))
            {
                try
                {
                    if (MoveFileEx(file, null, MOVEFILE_DELAY_UNTIL_REBOOT))
                    {
                        count++;
                    }
                }
                catch
                {
                    // 继续下一个
                }
            }

            // 标记目录（从深到浅）
            var dirs = Directory.EnumerateDirectories(path, "*", SearchOption.AllDirectories)
                .OrderByDescending(d => d.Length)
                .ToList();
            dirs.Add(path);

            foreach (var dir in dirs)
            {
                try
                {
                    if (MoveFileEx(dir, null, MOVEFILE_DELAY_UNTIL_REBOOT))
                    {
                        count++;
                    }
                }
                catch
                {
                    // 继续下一个
                }
            }
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "标记重启删除失败: {Path}", path);
        }

        return count;
    }

    /// <summary>
    /// 检查是否有待重启删除的项目
    /// </summary>
    public static bool HasPendingDeletions()
    {
        try
        {
            using var key = Registry.LocalMachine.OpenSubKey(
                @"SYSTEM\CurrentControlSet\Control\Session Manager");

            var value = key?.GetValue("PendingFileRenameOperations");
            return value != null;
        }
        catch
        {
            return false;
        }
    }
}

/// <summary>
/// 卸载信息
/// </summary>
public class UninstallInfo
{
    public string? DisplayName { get; set; }
    public string? UninstallString { get; set; }
    public string? QuietUninstallString { get; set; }
    public string? InstallLocation { get; set; }
    public string? Publisher { get; set; }
}

/// <summary>
/// 杀毒软件信息
/// </summary>
public class AntivirusInfo
{
    public string DisplayName { get; }
    public string ServiceName { get; }
    public string ProcessName { get; }
    public string ManualUninstallGuide { get; }

    public AntivirusInfo(string displayName, string serviceName, string processName, string guide)
    {
        DisplayName = displayName;
        ServiceName = serviceName;
        ProcessName = processName;
        ManualUninstallGuide = guide;
    }
}

/// <summary>
/// 卸载结果
/// </summary>
public class UninstallResult
{
    public string DisplayName { get; set; } = "";
    public bool UninstallStringFound { get; set; }
    public bool SilentUninstallSuccess { get; set; }
    public string? SilentUninstallError { get; set; }
    public List<string> DisabledServices { get; set; } = new();
    public int MarkedForRebootDelete { get; set; }
    public bool RequiresReboot { get; set; }
    public bool FullyRemoved { get; set; }

    /// <summary>
    /// 是否为受保护的杀毒软件
    /// </summary>
    public bool IsProtectedAntivirus { get; set; }

    /// <summary>
    /// 手动卸载指南（针对杀毒软件）
    /// </summary>
    public string? ManualUninstallGuide { get; set; }

    public string GetSummary()
    {
        if (FullyRemoved)
            return "已完全卸载";

        // 杀毒软件特殊处理
        if (IsProtectedAntivirus)
        {
            return ManualUninstallGuide ?? "此软件有自我保护机制，请手动卸载";
        }

        var parts = new List<string>();

        if (SilentUninstallSuccess)
            parts.Add("静默卸载成功");
        else if (!string.IsNullOrEmpty(SilentUninstallError))
            parts.Add($"静默卸载失败: {SilentUninstallError}");

        if (DisabledServices.Count > 0)
            parts.Add($"已禁用 {DisabledServices.Count} 个服务");

        if (MarkedForRebootDelete > 0)
            parts.Add($"已标记 {MarkedForRebootDelete} 项重启后删除");

        if (RequiresReboot)
            parts.Add("需要重启完成清理");

        return parts.Count > 0 ? string.Join("; ", parts) : "未执行任何操作";
    }
}
