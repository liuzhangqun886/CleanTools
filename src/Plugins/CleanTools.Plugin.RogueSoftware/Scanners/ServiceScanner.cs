using System.Runtime.Versioning;
using System.ServiceProcess;
using CleanTools.Plugins.RogueSoftware.Detection;
using CleanTools.Plugins.RogueSoftware.Models;
using CleanTools.SDK.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Win32;

namespace CleanTools.Plugins.RogueSoftware.Scanners;

/// <summary>
/// 服务扫描器
/// 扫描 Windows 服务，检测可疑服务
/// </summary>
[SupportedOSPlatform("windows")]
public class ServiceScanner : ScannerBase
{
    private readonly SignatureVerifier _signatureVerifier;

    // 系统服务前缀白名单
    private static readonly string[] SystemServicePrefixes =
    {
        "Windows", "Microsoft", "Net", "Wmi", "Dcom", "Remote", "Security",
        "System", "Plug", "Power", "Print", "Workstation", "Server", "Dhcp",
        "Dns", "Tcp", "Ip", "Group", "Local", "User", "Credential", "Task",
        "Schedule", "Time", "Event", "Diagnostic", "Performance", "Update",
        "Defender", "Firewall", "Bits", "Crypto", "App", "Shell", "Com",
        "Audio", "Bluetooth", "Device", "Display", "Graphics", "Human",
        "Portable", "Storage", "Volume", "Disk", "Fax", "Font", "Geolocation"
    };

    public ServiceScanner(ILogger? logger = null) : base(logger)
    {
        _signatureVerifier = new SignatureVerifier(logger);
    }

    public override string Name => "服务扫描器";
    public override string Description => "扫描 Windows 服务";

    protected override Task<List<RogueItem>> ScanCoreAsync(
        ScannerContext context,
        IProgress<ScanProgress>? progress,
        CancellationToken cancellationToken)
    {
        var items = new List<RogueItem>();

        // 获取所有服务
        var services = ServiceController.GetServices();
        var total = services.Length;
        var current = 0;

        foreach (var service in services)
        {
            if (cancellationToken.IsCancellationRequested)
                break;

            current++;
            if (current % 50 == 0)
            {
                ReportProgress(progress, $"扫描服务 ({current}/{total})...", current * 100 / total);
            }

            try
            {
                var serviceName = service.ServiceName;
                var displayName = service.DisplayName;

                // 跳过系统服务
                if (IsSystemService(serviceName, displayName))
                    continue;

                // 获取服务的可执行文件路径
                var imagePath = GetServiceImagePath(serviceName);
                if (string.IsNullOrEmpty(imagePath))
                    continue;

                // 提取实际的可执行文件路径
                var executablePath = ExtractExecutablePath(imagePath);

                // 检查是否应该跳过
                if (context.ShouldSkip(executablePath) || context.ShouldSkip(imagePath))
                    continue;

                // 检查目录特征
                var matchedFolder = context.MatchesFolderPattern(executablePath) ||
                                   context.MatchesFolderPattern(imagePath);

                // 验证数字签名
                var signatureInfo = !string.IsNullOrEmpty(executablePath) && File.Exists(executablePath)
                    ? _signatureVerifier.Verify(executablePath)
                    : SignatureInfo.NoSignature;

                // 检查签名黑名单
                var matchedSignature = context.MatchesSignatureBlacklist(signatureInfo.SignerName);

                // 只有匹配规则的才返回
                if (!matchedFolder && !matchedSignature)
                    continue;

                // 计算风险评估
                var isRunning = service.Status == ServiceControllerStatus.Running;
                var assessment = CalculateRisk(
                    matchedFolder,
                    matchedSignature,
                    signatureInfo.IsValid,
                    isRunning);

                var statusText = GetServiceStatusText(service.Status);

                items.Add(new RogueItem
                {
                    Name = displayName,
                    Path = executablePath ?? imagePath,
                    ItemType = RogueItemType.Service,
                    Description = $"服务: {displayName} ({serviceName}) - {statusText}",
                    Assessment = assessment,
                    ServiceName = serviceName,
                    Signer = signatureInfo.SignerName,
                    HasValidSignature = signatureInfo.IsValid,
                    Source = "ServiceScanner"
                });

                Logger?.LogDebug("检测到可疑服务: {Name} ({ServiceName}), 路径: {Path}",
                    displayName, serviceName, executablePath);
            }
            catch (Exception ex)
            {
                Logger?.LogDebug(ex, "检查服务失败: {Service}", service.ServiceName);
            }
            finally
            {
                service.Dispose();
            }
        }

        return Task.FromResult(items);
    }

    /// <summary>
    /// 检查是否为系统服务
    /// </summary>
    private bool IsSystemService(string serviceName, string displayName)
    {
        // 检查服务名前缀
        foreach (var prefix in SystemServicePrefixes)
        {
            if (serviceName.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) ||
                displayName.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        // 检查常见的系统服务名
        var lowerName = serviceName.ToLowerInvariant();
        if (lowerName.Contains("windows") ||
            lowerName.Contains("microsoft") ||
            lowerName.Contains("defender") ||
            lowerName.StartsWith("wua") ||
            lowerName.StartsWith("w32") ||
            lowerName.StartsWith("wsearch"))
        {
            return true;
        }

        return false;
    }

    /// <summary>
    /// 从注册表获取服务的 ImagePath
    /// </summary>
    private string? GetServiceImagePath(string serviceName)
    {
        try
        {
            using var key = Registry.LocalMachine.OpenSubKey(
                $@"SYSTEM\CurrentControlSet\Services\{serviceName}");
            return key?.GetValue("ImagePath")?.ToString();
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// 从 ImagePath 中提取可执行文件路径
    /// </summary>
    private string? ExtractExecutablePath(string imagePath)
    {
        if (string.IsNullOrEmpty(imagePath))
            return null;

        var path = imagePath.Trim();

        // 处理带引号的路径
        if (path.StartsWith('"'))
        {
            var endQuote = path.IndexOf('"', 1);
            if (endQuote > 1)
            {
                path = path.Substring(1, endQuote - 1);
            }
        }
        else
        {
            // 处理不带引号的路径（可能包含参数）
            // 尝试找到 .exe 的位置
            var exeIndex = path.IndexOf(".exe", StringComparison.OrdinalIgnoreCase);
            if (exeIndex > 0)
            {
                path = path.Substring(0, exeIndex + 4);
            }
            else
            {
                var spaceIndex = path.IndexOf(' ');
                if (spaceIndex > 0)
                {
                    path = path.Substring(0, spaceIndex);
                }
            }
        }

        // 展开环境变量
        path = Environment.ExpandEnvironmentVariables(path);

        // 处理相对路径
        if (!Path.IsPathRooted(path))
        {
            path = Path.Combine(Environment.SystemDirectory, path);
        }

        return path;
    }

    private static string GetServiceStatusText(ServiceControllerStatus status) => status switch
    {
        ServiceControllerStatus.Running => "运行中",
        ServiceControllerStatus.Stopped => "已停止",
        ServiceControllerStatus.Paused => "已暂停",
        ServiceControllerStatus.StartPending => "正在启动",
        ServiceControllerStatus.StopPending => "正在停止",
        ServiceControllerStatus.ContinuePending => "正在继续",
        ServiceControllerStatus.PausePending => "正在暂停",
        _ => "未知"
    };

    /// <summary>
    /// 停止服务
    /// </summary>
    public static bool StopService(string serviceName, int timeoutMs = 30000)
    {
        // 方法1: 使用 ServiceController
        try
        {
            using var service = new ServiceController(serviceName);
            if (service.Status == ServiceControllerStatus.Running)
            {
                service.Stop();
                service.WaitForStatus(ServiceControllerStatus.Stopped,
                    TimeSpan.FromMilliseconds(timeoutMs));
            }
            if (service.Status == ServiceControllerStatus.Stopped)
                return true;
        }
        catch
        {
            // 继续尝试其他方法
        }

        // 方法2: 使用 sc.exe 命令
        try
        {
            var psi = new System.Diagnostics.ProcessStartInfo
            {
                FileName = "sc.exe",
                Arguments = $"stop \"{serviceName}\"",
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            using var process = System.Diagnostics.Process.Start(psi);
            if (process != null)
            {
                process.WaitForExit(timeoutMs);
                if (process.ExitCode == 0)
                    return true;
            }
        }
        catch
        {
            // 忽略
        }

        // 方法3: 使用 net stop 命令
        try
        {
            var psi = new System.Diagnostics.ProcessStartInfo
            {
                FileName = "net",
                Arguments = $"stop \"{serviceName}\"",
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            using var process = System.Diagnostics.Process.Start(psi);
            if (process != null)
            {
                process.WaitForExit(timeoutMs);
                return process.ExitCode == 0;
            }
        }
        catch
        {
            // 忽略
        }

        return false;
    }

    /// <summary>
    /// 禁用服务（设置启动类型为禁用）
    /// </summary>
    public static bool DisableService(string serviceName)
    {
        var success = false;

        // 方法1: 通过注册表
        try
        {
            using var key = Registry.LocalMachine.OpenSubKey(
                $@"SYSTEM\CurrentControlSet\Services\{serviceName}", writable: true);
            if (key != null)
            {
                key.SetValue("Start", 4); // 4 = Disabled
                success = true;
            }
        }
        catch
        {
            // 继续尝试其他方法
        }

        // 方法2: 使用 sc.exe config 命令
        if (!success)
        {
            try
            {
                var psi = new System.Diagnostics.ProcessStartInfo
                {
                    FileName = "sc.exe",
                    Arguments = $"config \"{serviceName}\" start= disabled",
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true
                };
                using var process = System.Diagnostics.Process.Start(psi);
                if (process != null)
                {
                    process.WaitForExit(10000);
                    success = process.ExitCode == 0;
                }
            }
            catch { }
        }

        // 方法3: 使用 PowerShell Set-Service
        if (!success)
        {
            try
            {
                var psi = new System.Diagnostics.ProcessStartInfo
                {
                    FileName = "powershell.exe",
                    Arguments = $"-NoProfile -Command \"Set-Service -Name '{serviceName}' -StartupType Disabled -ErrorAction SilentlyContinue\"",
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true
                };
                using var process = System.Diagnostics.Process.Start(psi);
                if (process != null)
                {
                    process.WaitForExit(15000);
                    success = process.ExitCode == 0;
                }
            }
            catch { }
        }

        // 方法4: 使用 WMI 修改服务
        if (!success)
        {
            try
            {
                using var searcher = new System.Management.ManagementObjectSearcher(
                    $"SELECT * FROM Win32_Service WHERE Name = '{serviceName}'");
                foreach (System.Management.ManagementObject service in searcher.Get())
                {
                    try
                    {
                        // ChangeStartMode: "Disabled" = 4
                        var result = service.InvokeMethod("ChangeStartMode", new object[] { "Disabled" });
                        if (result != null && (uint)result == 0)
                            success = true;
                    }
                    catch { }
                    finally
                    {
                        service.Dispose();
                    }
                }
            }
            catch { }
        }

        // 方法5: 使用 reg.exe 命令行直接写注册表
        if (!success)
        {
            try
            {
                var psi = new System.Diagnostics.ProcessStartInfo
                {
                    FileName = "reg.exe",
                    Arguments = $"add \"HKLM\\SYSTEM\\CurrentControlSet\\Services\\{serviceName}\" /v Start /t REG_DWORD /d 4 /f",
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true
                };
                using var process = System.Diagnostics.Process.Start(psi);
                if (process != null)
                {
                    process.WaitForExit(10000);
                    success = process.ExitCode == 0;
                }
            }
            catch { }
        }

        return success;
    }

    /// <summary>
    /// 检查服务是否仍在运行
    /// </summary>
    public static bool IsServiceRunning(string serviceName)
    {
        try
        {
            using var service = new ServiceController(serviceName);
            return service.Status == ServiceControllerStatus.Running;
        }
        catch
        {
            return false;
        }
    }
}
