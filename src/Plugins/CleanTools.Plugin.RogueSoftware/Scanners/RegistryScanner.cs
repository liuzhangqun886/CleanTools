using System.Runtime.Versioning;
using CleanTools.Plugins.RogueSoftware.Detection;
using CleanTools.Plugins.RogueSoftware.Models;
using CleanTools.SDK.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Win32;

namespace CleanTools.Plugins.RogueSoftware.Scanners;

/// <summary>
/// 注册表启动项扫描器
/// 扫描所有可能的自启动注册表位置
/// </summary>
[SupportedOSPlatform("windows")]
public class RegistryScanner : ScannerBase
{
    private readonly SignatureVerifier _signatureVerifier;
    private readonly ShortcutResolver _shortcutResolver;

    /// <summary>
    /// 注册表启动位置定义
    /// </summary>
    private static readonly RegistryLocation[] StartupLocations =
    {
        // Run 和 RunOnce 键
        new(RegistryHive.CurrentUser, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run", "用户启动项 (Run)"),
        new(RegistryHive.CurrentUser, @"SOFTWARE\Microsoft\Windows\CurrentVersion\RunOnce", "用户一次性启动项 (RunOnce)"),
        new(RegistryHive.LocalMachine, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run", "系统启动项 (Run)"),
        new(RegistryHive.LocalMachine, @"SOFTWARE\Microsoft\Windows\CurrentVersion\RunOnce", "系统一次性启动项 (RunOnce)"),

        // 32位程序在64位系统上的位置
        new(RegistryHive.LocalMachine, @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Run", "系统启动项 32位 (Run)"),
        new(RegistryHive.LocalMachine, @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\RunOnce", "系统一次性启动项 32位 (RunOnce)"),

        // RunServices (已废弃但仍有程序使用)
        new(RegistryHive.CurrentUser, @"SOFTWARE\Microsoft\Windows\CurrentVersion\RunServices", "用户服务启动项 (RunServices)"),
        new(RegistryHive.LocalMachine, @"SOFTWARE\Microsoft\Windows\CurrentVersion\RunServices", "系统服务启动项 (RunServices)"),

        // Policies 下的 Run 键
        new(RegistryHive.CurrentUser, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\Explorer\Run", "用户策略启动项"),
        new(RegistryHive.LocalMachine, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\Explorer\Run", "系统策略启动项"),

        // Winlogon 相关
        new(RegistryHive.LocalMachine, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Winlogon", "Winlogon", "Shell", "Userinit"),

        // Explorer 相关
        new(RegistryHive.LocalMachine, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\ShellExecuteHooks", "Shell执行钩子"),

        // BHO (Browser Helper Objects) - IE 插件
        new(RegistryHive.LocalMachine, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\Browser Helper Objects", "浏览器辅助对象 (BHO)", isBhoKey: true),
        new(RegistryHive.LocalMachine, @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Explorer\Browser Helper Objects", "浏览器辅助对象 32位 (BHO)", isBhoKey: true),

        // AppInit_DLLs (已被安全软件限制但仍需检测)
        new(RegistryHive.LocalMachine, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Windows", "AppInit DLLs", "AppInit_DLLs"),
        new(RegistryHive.LocalMachine, @"SOFTWARE\WOW6432Node\Microsoft\Windows NT\CurrentVersion\Windows", "AppInit DLLs 32位", "AppInit_DLLs"),

        // 已安装程序 (用于检测，不是启动项)
        // new(RegistryHive.LocalMachine, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall", "已安装程序"),
    };

    public RegistryScanner(ILogger? logger = null) : base(logger)
    {
        _signatureVerifier = new SignatureVerifier(logger);
        _shortcutResolver = new ShortcutResolver(logger);
    }

    public override string Name => "注册表扫描器";
    public override string Description => "扫描注册表中的自启动项";

    protected override Task<List<RogueItem>> ScanCoreAsync(
        ScannerContext context,
        IProgress<ScanProgress>? progress,
        CancellationToken cancellationToken)
    {
        var items = new List<RogueItem>();
        var totalLocations = StartupLocations.Length;
        var currentLocation = 0;

        foreach (var location in StartupLocations)
        {
            if (cancellationToken.IsCancellationRequested)
                break;

            currentLocation++;
            ReportProgress(progress, $"扫描 {location.Description}...", currentLocation * 100 / totalLocations);

            try
            {
                var locationItems = ScanRegistryLocation(location, context);
                items.AddRange(locationItems);
            }
            catch (Exception ex)
            {
                Logger?.LogDebug(ex, "扫描注册表位置失败: {Path}", location.Path);
            }
        }

        // 扫描启动文件夹
        ReportProgress(progress, "扫描启动文件夹...", 95);
        items.AddRange(ScanStartupFolder(context));

        return Task.FromResult(items);
    }

    private List<RogueItem> ScanRegistryLocation(RegistryLocation location, ScannerContext context)
    {
        var items = new List<RogueItem>();

        using var baseKey = RegistryKey.OpenBaseKey(location.Hive, RegistryView.Default);
        using var key = baseKey.OpenSubKey(location.Path);

        if (key == null)
            return items;

        if (location.IsBhoKey)
        {
            // BHO 键是子键形式，每个子键是一个 CLSID
            items.AddRange(ScanBhoSubKeys(key, location, context));
        }
        else if (location.SpecificValues.Length > 0)
        {
            // 只扫描特定值
            foreach (var valueName in location.SpecificValues)
            {
                var item = ScanRegistryValue(key, valueName, location, context);
                if (item != null)
                    items.Add(item);
            }
        }
        else
        {
            // 扫描所有值
            foreach (var valueName in key.GetValueNames())
            {
                var item = ScanRegistryValue(key, valueName, location, context);
                if (item != null)
                    items.Add(item);
            }
        }

        return items;
    }

    private RogueItem? ScanRegistryValue(
        RegistryKey key,
        string valueName,
        RegistryLocation location,
        ScannerContext context)
    {
        try
        {
            var value = key.GetValue(valueName)?.ToString();
            if (string.IsNullOrEmpty(value))
                return null;

            // 提取可执行文件路径
            var executablePath = ExtractExecutablePath(value);

            // 检查是否应该跳过
            if (context.ShouldSkip(executablePath) || context.ShouldSkip(value))
                return null;

            // 检查目录特征
            var matchedFolder = context.MatchesFolderPattern(executablePath) ||
                               context.MatchesFolderPattern(value);

            // 验证数字签名
            var signatureInfo = !string.IsNullOrEmpty(executablePath) && File.Exists(executablePath)
                ? _signatureVerifier.Verify(executablePath)
                : SignatureInfo.NoSignature;

            // 检查签名黑名单
            var matchedSignature = context.MatchesSignatureBlacklist(signatureInfo.SignerName);

            // 只有匹配规则的才返回
            if (!matchedFolder && !matchedSignature)
                return null;

            // 计算风险评估
            var assessment = CalculateRisk(matchedFolder, matchedSignature, signatureInfo.IsValid);

            return new RogueItem
            {
                Name = valueName,
                Path = executablePath ?? value,
                ItemType = RogueItemType.RegistryStartup,
                Description = $"{location.Description}: {valueName}",
                Assessment = assessment,
                RegistryKeyPath = $"{GetHivePrefix(location.Hive)}\\{location.Path}",
                RegistryValueName = valueName,
                Signer = signatureInfo.SignerName,
                HasValidSignature = signatureInfo.IsValid,
                Source = "RegistryScanner"
            };
        }
        catch (Exception ex)
        {
            Logger?.LogDebug(ex, "扫描注册表值失败: {Value}", valueName);
            return null;
        }
    }

    private List<RogueItem> ScanBhoSubKeys(RegistryKey key, RegistryLocation location, ScannerContext context)
    {
        var items = new List<RogueItem>();

        foreach (var subKeyName in key.GetSubKeyNames())
        {
            try
            {
                // 查找 CLSID 对应的 DLL 路径
                var dllPath = GetBhoDllPath(subKeyName);
                if (string.IsNullOrEmpty(dllPath))
                    continue;

                if (context.ShouldSkip(dllPath))
                    continue;

                var matchedFolder = context.MatchesFolderPattern(dllPath);
                var signatureInfo = File.Exists(dllPath)
                    ? _signatureVerifier.Verify(dllPath)
                    : SignatureInfo.NoSignature;
                var matchedSignature = context.MatchesSignatureBlacklist(signatureInfo.SignerName);

                if (!matchedFolder && !matchedSignature)
                    continue;

                var assessment = CalculateRisk(matchedFolder, matchedSignature, signatureInfo.IsValid);

                items.Add(new RogueItem
                {
                    Name = Path.GetFileName(dllPath),
                    Path = dllPath,
                    ItemType = RogueItemType.RegistryStartup,
                    Description = $"浏览器辅助对象 (BHO): {subKeyName}",
                    Assessment = assessment,
                    RegistryKeyPath = $"{GetHivePrefix(location.Hive)}\\{location.Path}\\{subKeyName}",
                    Signer = signatureInfo.SignerName,
                    HasValidSignature = signatureInfo.IsValid,
                    Source = "RegistryScanner"
                });
            }
            catch (Exception ex)
            {
                Logger?.LogDebug(ex, "扫描 BHO 子键失败: {Key}", subKeyName);
            }
        }

        return items;
    }

    private string? GetBhoDllPath(string clsid)
    {
        try
        {
            // CLSID 对应的 InprocServer32 包含 DLL 路径
            using var baseKey = RegistryKey.OpenBaseKey(RegistryHive.ClassesRoot, RegistryView.Default);
            using var key = baseKey.OpenSubKey($@"CLSID\{clsid}\InprocServer32");
            return key?.GetValue(null)?.ToString();
        }
        catch
        {
            return null;
        }
    }

    private List<RogueItem> ScanStartupFolder(ScannerContext context)
    {
        var items = new List<RogueItem>();

        // 用户启动文件夹
        var userStartup = Environment.GetFolderPath(Environment.SpecialFolder.Startup);
        items.AddRange(ScanStartupFolderPath(userStartup, "用户启动文件夹", context));

        // 公共启动文件夹
        var commonStartup = Environment.GetFolderPath(Environment.SpecialFolder.CommonStartup);
        items.AddRange(ScanStartupFolderPath(commonStartup, "公共启动文件夹", context));

        return items;
    }

    private List<RogueItem> ScanStartupFolderPath(string folderPath, string description, ScannerContext context)
    {
        var items = new List<RogueItem>();

        if (!Directory.Exists(folderPath))
            return items;

        try
        {
            foreach (var file in Directory.GetFiles(folderPath))
            {
                try
                {
                    var targetPath = file;

                    // 如果是快捷方式，解析目标
                    if (file.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase))
                    {
                        var shortcutInfo = _shortcutResolver.Resolve(file);
                        if (shortcutInfo.IsValid && !string.IsNullOrEmpty(shortcutInfo.TargetPath))
                        {
                            targetPath = shortcutInfo.TargetPath;
                        }
                    }

                    if (context.ShouldSkip(targetPath))
                        continue;

                    var matchedFolder = context.MatchesFolderPattern(targetPath);
                    var signatureInfo = File.Exists(targetPath)
                        ? _signatureVerifier.Verify(targetPath)
                        : SignatureInfo.NoSignature;
                    var matchedSignature = context.MatchesSignatureBlacklist(signatureInfo.SignerName);

                    if (!matchedFolder && !matchedSignature)
                        continue;

                    var assessment = CalculateRisk(matchedFolder, matchedSignature, signatureInfo.IsValid);
                    var fileInfo = new FileInfo(file);

                    items.Add(new RogueItem
                    {
                        Name = Path.GetFileName(file),
                        Path = file,
                        ItemType = RogueItemType.File,
                        Size = fileInfo.Length,
                        Description = $"{description}: {Path.GetFileName(file)}",
                        Assessment = assessment,
                        Signer = signatureInfo.SignerName,
                        HasValidSignature = signatureInfo.IsValid,
                        Source = "RegistryScanner"
                    });
                }
                catch (Exception ex)
                {
                    Logger?.LogDebug(ex, "扫描启动文件失败: {File}", file);
                }
            }
        }
        catch (Exception ex)
        {
            Logger?.LogDebug(ex, "扫描启动文件夹失败: {Path}", folderPath);
        }

        return items;
    }

    /// <summary>
    /// 从命令行中提取可执行文件路径
    /// </summary>
    private string? ExtractExecutablePath(string commandLine)
    {
        if (string.IsNullOrEmpty(commandLine))
            return null;

        var cmd = commandLine.Trim();

        // 处理带引号的路径
        if (cmd.StartsWith('"'))
        {
            var endQuote = cmd.IndexOf('"', 1);
            if (endQuote > 1)
            {
                return cmd.Substring(1, endQuote - 1);
            }
        }

        // 处理不带引号的路径
        var spaceIndex = cmd.IndexOf(' ');
        if (spaceIndex > 0)
        {
            var potentialPath = cmd.Substring(0, spaceIndex);
            if (File.Exists(potentialPath) || File.Exists(potentialPath + ".exe"))
            {
                return File.Exists(potentialPath) ? potentialPath : potentialPath + ".exe";
            }
        }

        // 尝试整个字符串作为路径
        if (File.Exists(cmd))
            return cmd;

        // 展开环境变量
        var expanded = Environment.ExpandEnvironmentVariables(cmd);
        if (expanded != cmd && File.Exists(expanded))
            return expanded;

        // 返回原始命令行作为路径参考
        return cmd;
    }

    private static string GetHivePrefix(RegistryHive hive) => hive switch
    {
        RegistryHive.CurrentUser => "HKCU",
        RegistryHive.LocalMachine => "HKLM",
        RegistryHive.ClassesRoot => "HKCR",
        RegistryHive.Users => "HKU",
        RegistryHive.CurrentConfig => "HKCC",
        _ => hive.ToString()
    };

    /// <summary>
    /// 注册表位置定义
    /// </summary>
    private class RegistryLocation
    {
        public RegistryHive Hive { get; }
        public string Path { get; }
        public string Description { get; }
        public string[] SpecificValues { get; }
        public bool IsBhoKey { get; }

        public RegistryLocation(RegistryHive hive, string path, string description,
            params string[] specificValues)
        {
            Hive = hive;
            Path = path;
            Description = description;
            SpecificValues = specificValues;
            IsBhoKey = false;
        }

        public RegistryLocation(RegistryHive hive, string path, string description, bool isBhoKey)
        {
            Hive = hive;
            Path = path;
            Description = description;
            SpecificValues = Array.Empty<string>();
            IsBhoKey = isBhoKey;
        }
    }
}
