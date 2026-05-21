using System.Runtime.Versioning;
using CleanTools.Plugins.RogueSoftware.Detection;
using CleanTools.Plugins.RogueSoftware.Models;
using CleanTools.SDK.Models;
using Microsoft.Extensions.Logging;

namespace CleanTools.Plugins.RogueSoftware.Scanners;

/// <summary>
/// 目录扫描器
/// 扫描常见程序安装目录，检测可疑软件
/// </summary>
[SupportedOSPlatform("windows")]
public class DirectoryScanner : ScannerBase
{
    private readonly SignatureVerifier _signatureVerifier;

    // 要扫描的目录列表
    private static readonly string[] ScanDirectories =
    {
        Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
        Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),  // AppData\Roaming
        Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData)
    };

    // 白名单目录（在 AppData 中需要跳过的正常软件目录）
    private static readonly HashSet<string> WhitelistedFolders = new(StringComparer.OrdinalIgnoreCase)
    {
        // 系统/微软
        "Microsoft", "Microsoft Corporation", ".NET Foundation", "Adobe", "Apple", "Apple Computer",
        "Mozilla", "Google", "NVIDIA", "NVIDIA Corporation", "Intel", "AMD", "Realtek",
        // 常用软件
        "JetBrains", "VSCode", "Visual Studio", "GitHub", "Git", "npm", "npm-cache", "yarn",
        "Docker", "docker", "Code", "Cursor", "cursor", "Claude", "Sublime Text",
        "Discord", "Slack", "Telegram Desktop", "Signal", "WeChat", "QQ", "DingTalk",
        "Notepad++", "Typora", "Obsidian", "Notion",
        "VLC", "mpv", "PotPlayer", "OBS Studio",
        "Steam", "Epic", "GOG.com", "Origin", "Ubisoft",
        "WinRAR", "7-Zip", "Bandizip",
        "CleanTools",  // 本软件
        // 系统目录
        "Microsoft\\Windows", "Microsoft\\Edge", "Microsoft\\Office",
        "nuget", "Local", "LocalLow", "Roaming",
        // 开发工具
        "Python", "Node.js", "Rust", "Go", "Java", "Maven", "Gradle",
        "NuGet", "pip", "cargo", "Composer", "Ruby",
        // 游戏平台（正版）
        "Steam", "Valve", "Blizzard", "Battle.net", "Riot Games",
        // 常用办公
        "Zoom", "Teams", "Skype", "WPS Office",
        // 安全软件（火绒）
        "Huorong", "HRSword"
    };

    // AppData 目录路径（用于白名单检查）
    private static readonly string AppDataRoaming = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
    private static readonly string AppDataLocal = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

    public DirectoryScanner(ILogger? logger = null) : base(logger)
    {
        _signatureVerifier = new SignatureVerifier(logger);
    }

    public override string Name => "目录扫描器";
    public override string Description => "扫描程序安装目录";

    protected override Task<List<RogueItem>> ScanCoreAsync(
        ScannerContext context,
        IProgress<ScanProgress>? progress,
        CancellationToken cancellationToken)
    {
        var items = new List<RogueItem>();
        var processedDirs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var totalDirs = ScanDirectories.Where(Directory.Exists).Count();
        var currentDir = 0;

        foreach (var baseDir in ScanDirectories)
        {
            if (cancellationToken.IsCancellationRequested)
                break;

            if (!Directory.Exists(baseDir))
                continue;

            currentDir++;
            ReportProgress(progress, $"扫描目录: {baseDir}...", currentDir * 100 / (totalDirs + 1));

            try
            {
                // 只扫描一级子目录
                foreach (var dir in Directory.EnumerateDirectories(baseDir))
                {
                    if (cancellationToken.IsCancellationRequested)
                        break;

                    // 跳过已处理的目录
                    if (processedDirs.Contains(dir))
                        continue;
                    processedDirs.Add(dir);

                    try
                    {
                        // 检查是否应该跳过
                        if (context.ShouldSkip(dir))
                            continue;

                        // 获取目录信息
                        var dirInfo = new DirectoryInfo(dir);
                        var dirName = dirInfo.Name;

                        // 在 AppData 目录中，跳过白名单中的正常软件目录
                        var isInAppData = baseDir.Equals(AppDataRoaming, StringComparison.OrdinalIgnoreCase) ||
                                          baseDir.Equals(AppDataLocal, StringComparison.OrdinalIgnoreCase);
                        if (isInAppData && WhitelistedFolders.Contains(dirName))
                        {
                            Logger?.LogDebug("跳过白名单目录: {Dir}", dir);
                            continue;
                        }

                        // 检查目录特征
                        var hasMatchedFolder = context.MatchesFolderPattern(dir);
                        if (!hasMatchedFolder)
                            continue;

                        // 尝试验证目录中的主程序签名
                        var exeFiles = Directory.GetFiles(dir, "*.exe", SearchOption.TopDirectoryOnly);
                        var signatureInfo = SignatureInfo.NoSignature;
                        string? mainExe = null;

                        foreach (var exe in exeFiles.Take(5)) // 只检查前5个
                        {
                            try
                            {
                                var info = _signatureVerifier.Verify(exe);
                                if (info.HasSignature)
                                {
                                    signatureInfo = info;
                                    mainExe = exe;
                                    break;
                                }
                            }
                            catch
                            {
                                // 忽略
                            }
                        }

                        // 检查签名黑名单
                        var hasMatchedSignature = context.MatchesSignatureBlacklist(signatureInfo.SignerName);

                        // 计算风险评估
                        var assessment = CalculateRisk(
                            hasMatchedFolder,
                            hasMatchedSignature,
                            signatureInfo.IsValid,
                            false, // 目录不是进程
                            0,
                            Array.Empty<string>());

                        // 确定项目类型
                        var itemType = RogueItemType.Application;

                        items.Add(new RogueItem
                        {
                            Name = dirName,
                            Path = dir,
                            ItemType = itemType,
                            Description = $"安装目录: {dirName}",
                            Assessment = assessment,
                            Signer = signatureInfo.SignerName,
                            HasValidSignature = signatureInfo.IsValid,
                            Source = "DirectoryScanner"
                        });

                        Logger?.LogDebug("检测到可疑目录: {Name}, 路径: {Path}, 匹配目录: {MatchedFolder}, 匹配签名: {MatchedSignature}",
                            dirName, dir, hasMatchedFolder, hasMatchedSignature);
                    }
                    catch (UnauthorizedAccessException)
                    {
                        // 权限不足，跳过
                    }
                    catch (Exception ex)
                    {
                        Logger?.LogDebug(ex, "扫描目录失败: {Dir}", dir);
                    }
                }
            }
            catch (Exception ex)
            {
                Logger?.LogWarning(ex, "扫描基础目录失败: {BaseDir}", baseDir);
            }
        }

        return Task.FromResult(items);
    }
}
