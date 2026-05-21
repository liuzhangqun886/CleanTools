using System.Runtime.Versioning;
using CleanTools.Plugins.RogueSoftware.Detection;
using CleanTools.Plugins.RogueSoftware.Models;
using CleanTools.SDK.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Win32;

namespace CleanTools.Plugins.RogueSoftware.Scanners;

/// <summary>
/// 驱动扫描器
/// 扫描内核驱动程序，检测可疑驱动
/// 注意：驱动扫描需要谨慎，误删可能导致系统问题
/// </summary>
[SupportedOSPlatform("windows")]
public class DriverScanner : ScannerBase
{
    private readonly SignatureVerifier _signatureVerifier;

    // 安全驱动签名白名单（始终跳过）
    private static readonly HashSet<string> SafeSigners = new(StringComparer.OrdinalIgnoreCase)
    {
        "Microsoft Windows", "Microsoft Corporation", "Microsoft Windows Publisher",
        "Microsoft Windows Hardware Compatibility Publisher",
        "NVIDIA Corporation", "AMD", "Advanced Micro Devices",
        "Intel Corporation", "Intel(R) Corporation",
        "Realtek Semiconductor", "Realtek",
        "Broadcom", "Qualcomm", "Atheros",
        "Samsung Electronics", "Western Digital", "Seagate",
        "Logitech", "Razer", "Corsair", "SteelSeries",
        "VMware", "Oracle Corporation", "Citrix",
        "Kaspersky Lab", "ESET", "Bitdefender", "Avast", "AVG",
        "Norton", "Symantec", "McAfee", "Trend Micro", "Malwarebytes",
        "CrowdStrike", "Carbon Black", "SentinelOne",
        "VirtualBox", "Hyper-V", "Docker"
    };

    // 系统驱动路径模式（始终跳过）
    private static readonly string[] SystemDriverPatterns =
    {
        @"\Windows\System32\drivers\",
        @"\Windows\SysWOW64\drivers\",
        @"\Windows\System32\DriverStore\",
        @"\Windows\inf\",
        @"\Windows\WinSxS\"
    };

    // Windows 系统内置驱动服务名（始终跳过）
    private static readonly HashSet<string> SystemDriverNames = new(StringComparer.OrdinalIgnoreCase)
    {
        // 基础系统驱动
        "Beep", "CimFS", "exfat", "fastfat", "Msfs", "MsRPC", "Npfs", "Null",
        "BasicDisplay", "BasicRender", "CompositeBus", "genericusbfn",
        // 存储驱动
        "disk", "partmgr", "volmgr", "volmgrx", "volume", "fvevol", "iorate",
        "RDPBUS", "spaceport", "stornvme", "storahci", "storvsc",
        // 文件系统驱动
        "Ntfs", "refs", "FltMgr", "FileInfo", "Wof", "WdFilter",
        // 网络驱动
        "NetBT", "NetBIOS", "Tcpip", "Tcpip6", "AFD", "tdx", "HTTP", "WfpLwfs",
        "NdisVirtualBus", "ndis", "NDIS", "nsiproxy", "Ndisuio",
        // USB 驱动
        "USBHUB3", "USBXHCI", "usbehci", "usbuhci", "usbohci", "usbhub", "usbccgp",
        "USBSTOR", "WUDFRd", "WUDFPf",
        // 电源/ACPI 驱动
        "ACPI", "AcpiDev", "acpipagr", "AcpiPmi", "intelppm", "AmdPPM", "Processor",
        // PCI/总线驱动
        "pci", "pcmcia", "ISAPNP", "MsIsaSerial", "vdrvroot",
        // 输入设备驱动
        "HidUsb", "mouhid", "kbdhid", "kbdclass", "mouclass", "i8042prt",
        // 图形驱动
        "dxgkrnl", "dxgmms1", "dxgmms2", "monitor", "MSDTC Bridge",
        // 其他系统驱动
        "ksecdd", "ksecpkg", "CLFS", "pcw", "Wanarp", "RasAcd", "vwififlt"
    };

    public DriverScanner(ILogger? logger = null) : base(logger)
    {
        _signatureVerifier = new SignatureVerifier(logger);
    }

    public override string Name => "驱动扫描器";
    public override string Description => "扫描内核驱动程序";

    protected override Task<List<RogueItem>> ScanCoreAsync(
        ScannerContext context,
        IProgress<ScanProgress>? progress,
        CancellationToken cancellationToken)
    {
        var items = new List<RogueItem>();

        ReportProgress(progress, "枚举系统驱动...", 10);

        // 从注册表获取所有驱动服务
        var drivers = GetAllDriverServices();
        var total = drivers.Count;
        var current = 0;

        foreach (var driver in drivers)
        {
            if (cancellationToken.IsCancellationRequested)
                break;

            current++;
            if (current % 50 == 0)
            {
                ReportProgress(progress, $"扫描驱动 ({current}/{total})...", 10 + current * 80 / total);
            }

            try
            {
                // 跳过系统驱动（路径或服务名匹配）
                if (IsSystemDriver(driver.ImagePath, driver.ServiceName))
                    continue;

                // 检查是否应该跳过
                if (context.ShouldSkip(driver.ImagePath))
                    continue;

                // 检查目录特征
                var matchedFolder = context.MatchesFolderPattern(driver.ImagePath);

                // 验证数字签名
                var signatureInfo = !string.IsNullOrEmpty(driver.ImagePath) && File.Exists(driver.ImagePath)
                    ? _signatureVerifier.Verify(driver.ImagePath)
                    : SignatureInfo.NoSignature;

                // 跳过安全签名者
                if (IsSafeSigner(signatureInfo.SignerName))
                    continue;

                // 检查签名黑名单
                var matchedSignature = context.MatchesSignatureBlacklist(signatureInfo.SignerName);

                // 驱动扫描更严格：需要匹配规则或无签名才标记
                var isUnsigned = !signatureInfo.HasSignature || !signatureInfo.IsValid;

                // 必须满足以下条件之一才标记：
                // 1. 目录特征匹配
                // 2. 签名黑名单匹配
                // 3. 无签名且不是系统目录
                if (!matchedFolder && !matchedSignature && !isUnsigned)
                    continue;

                // 计算风险评估
                var additionalScore = 0;
                var additionalReasons = new List<string>();

                if (driver.IsRunning)
                {
                    additionalScore += 10;
                    additionalReasons.Add("驱动正在运行");
                }

                if (isUnsigned && !matchedFolder && !matchedSignature)
                {
                    // 仅无签名的驱动，降低风险等级
                    additionalScore = -20;
                }

                var assessment = CalculateRisk(
                    matchedFolder,
                    matchedSignature,
                    signatureInfo.IsValid,
                    driver.IsRunning,
                    additionalScore,
                    additionalReasons.ToArray());

                // 驱动项目风险提升一档
                if (assessment.Score >= 40)
                {
                    assessment.Score = Math.Min(100, assessment.Score + 10);
                    assessment.Level = RiskAssessment.GetLevelFromScore(assessment.Score);
                }

                items.Add(new RogueItem
                {
                    Name = driver.DisplayName ?? driver.ServiceName,
                    Path = driver.ImagePath ?? driver.ServiceName,
                    ItemType = RogueItemType.Driver,
                    Description = $"驱动: {driver.DisplayName ?? driver.ServiceName} ({(driver.IsRunning ? "运行中" : "已停止")})",
                    Assessment = assessment,
                    ServiceName = driver.ServiceName,
                    Signer = signatureInfo.SignerName,
                    HasValidSignature = signatureInfo.IsValid,
                    Source = "DriverScanner"
                });

                Logger?.LogDebug("检测到可疑驱动: {Name}, 路径: {Path}, 签名: {Signer}",
                    driver.DisplayName, driver.ImagePath, signatureInfo.SignerName ?? "无");
            }
            catch (Exception ex)
            {
                Logger?.LogDebug(ex, "检查驱动失败: {Driver}", driver.ServiceName);
            }
        }

        return Task.FromResult(items);
    }

    /// <summary>
    /// 获取所有驱动服务
    /// </summary>
    private List<DriverInfo> GetAllDriverServices()
    {
        var drivers = new List<DriverInfo>();

        try
        {
            using var servicesKey = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services");
            if (servicesKey == null)
                return drivers;

            foreach (var serviceName in servicesKey.GetSubKeyNames())
            {
                try
                {
                    using var serviceKey = servicesKey.OpenSubKey(serviceName);
                    if (serviceKey == null)
                        continue;

                    // 检查服务类型是否为驱动
                    var typeValue = serviceKey.GetValue("Type");
                    if (typeValue == null)
                        continue;

                    var serviceType = Convert.ToInt32(typeValue);

                    // 驱动类型：1 = Kernel driver, 2 = File system driver
                    if (serviceType != 1 && serviceType != 2)
                        continue;

                    var imagePath = serviceKey.GetValue("ImagePath")?.ToString();
                    var displayName = serviceKey.GetValue("DisplayName")?.ToString();
                    var startValue = serviceKey.GetValue("Start");
                    var startType = startValue != null ? Convert.ToInt32(startValue) : 4;

                    // 规范化路径
                    if (!string.IsNullOrEmpty(imagePath))
                    {
                        imagePath = NormalizeDriverPath(imagePath);
                    }

                    // 检查驱动是否正在运行
                    var isRunning = IsDriverRunning(serviceName);

                    drivers.Add(new DriverInfo
                    {
                        ServiceName = serviceName,
                        DisplayName = displayName ?? serviceName,
                        ImagePath = imagePath,
                        ServiceType = serviceType,
                        StartType = startType,
                        IsRunning = isRunning
                    });
                }
                catch (Exception ex)
                {
                    Logger?.LogDebug(ex, "读取驱动服务信息失败: {Service}", serviceName);
                }
            }
        }
        catch (Exception ex)
        {
            Logger?.LogWarning(ex, "枚举驱动服务失败");
        }

        return drivers;
    }

    /// <summary>
    /// 规范化驱动路径
    /// </summary>
    private string NormalizeDriverPath(string imagePath)
    {
        var path = imagePath.Trim();

        // 处理 \SystemRoot\ 前缀
        if (path.StartsWith(@"\SystemRoot\", StringComparison.OrdinalIgnoreCase))
        {
            path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),
                path.Substring(12));
        }
        // 处理 \??\ 前缀
        else if (path.StartsWith(@"\??\"))
        {
            path = path.Substring(4);
        }
        // 处理 system32\drivers\ 相对路径
        else if (path.StartsWith("system32", StringComparison.OrdinalIgnoreCase) ||
                 path.StartsWith(@"\system32", StringComparison.OrdinalIgnoreCase))
        {
            path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), path.TrimStart('\\'));
        }

        // 展开环境变量
        path = Environment.ExpandEnvironmentVariables(path);

        return path;
    }

    /// <summary>
    /// 检查是否为系统驱动
    /// </summary>
    private bool IsSystemDriver(string? imagePath, string? serviceName = null)
    {
        // 检查服务名是否在系统驱动白名单中
        if (!string.IsNullOrEmpty(serviceName) && SystemDriverNames.Contains(serviceName))
            return true;

        if (string.IsNullOrEmpty(imagePath))
            return true; // 无路径的驱动通常是系统内置驱动

        foreach (var pattern in SystemDriverPatterns)
        {
            if (imagePath.Contains(pattern, StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }

    /// <summary>
    /// 检查签名者是否在安全白名单中
    /// </summary>
    private bool IsSafeSigner(string? signerName)
    {
        if (string.IsNullOrEmpty(signerName))
            return false;

        foreach (var safe in SafeSigners)
        {
            if (signerName.Contains(safe, StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }

    /// <summary>
    /// 检查驱动是否正在运行
    /// </summary>
    private bool IsDriverRunning(string serviceName)
    {
        try
        {
            // 通过查询服务状态判断
            using var sc = new System.ServiceProcess.ServiceController(serviceName);
            return sc.Status == System.ServiceProcess.ServiceControllerStatus.Running;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// 禁用驱动（设置启动类型为禁用）
    /// 注意：禁用驱动后需要重启才能生效
    /// </summary>
    public static bool DisableDriver(string serviceName)
    {
        // 方法1: 通过注册表
        try
        {
            using var key = Registry.LocalMachine.OpenSubKey(
                $@"SYSTEM\CurrentControlSet\Services\{serviceName}", writable: true);
            if (key != null)
            {
                key.SetValue("Start", 4); // 4 = Disabled
                return true;
            }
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
    /// 驱动信息
    /// </summary>
    private class DriverInfo
    {
        public string ServiceName { get; set; } = string.Empty;
        public string? DisplayName { get; set; }
        public string? ImagePath { get; set; }
        public int ServiceType { get; set; }
        public int StartType { get; set; }
        public bool IsRunning { get; set; }
    }
}
