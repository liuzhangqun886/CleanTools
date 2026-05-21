using System.Diagnostics;
using System.Management;
using System.Runtime.Versioning;
using CleanTools.Plugins.RogueSoftware.Detection;
using CleanTools.Plugins.RogueSoftware.Models;
using CleanTools.SDK.Models;
using Microsoft.Extensions.Logging;

namespace CleanTools.Plugins.RogueSoftware.Scanners;

/// <summary>
/// 进程扫描器
/// 扫描运行中的进程，检测可疑程序
/// </summary>
[SupportedOSPlatform("windows")]
public class ProcessScanner : ScannerBase
{
    private readonly SignatureVerifier _signatureVerifier;

    // 系统进程白名单（始终跳过）
    private static readonly HashSet<string> SystemProcesses = new(StringComparer.OrdinalIgnoreCase)
    {
        "System", "Registry", "smss", "csrss", "wininit", "services", "lsass",
        "svchost", "dwm", "explorer", "taskhost", "taskhostw", "RuntimeBroker",
        "sihost", "fontdrvhost", "ctfmon", "conhost", "dllhost", "winlogon",
        "SearchIndexer", "SearchHost", "StartMenuExperienceHost", "ShellExperienceHost",
        "TextInputHost", "WindowsInternal.ComposableShell.Experiences.TextInput.InputApp",
        "SecurityHealthService", "SecurityHealthSystray", "MsMpEng", "NisSrv",
        "spoolsv", "WmiPrvSE", "LsaIso", "Memory Compression", "System Idle Process",
        "Idle", "audiodg", "dasHost", "SearchApp", "WidgetService", "PhoneExperienceHost"
    };

    public ProcessScanner(ILogger? logger = null) : base(logger)
    {
        _signatureVerifier = new SignatureVerifier(logger);
    }

    public override string Name => "进程扫描器";
    public override string Description => "扫描运行中的可疑进程";

    protected override async Task<List<RogueItem>> ScanCoreAsync(
        ScannerContext context,
        IProgress<ScanProgress>? progress,
        CancellationToken cancellationToken)
    {
        var items = new List<RogueItem>();

        // 获取所有进程
        var processes = Process.GetProcesses();
        var total = processes.Length;
        var current = 0;

        // 使用 WMI 获取进程路径（更可靠）
        var processPathMap = await GetProcessPathsViaWmiAsync(cancellationToken);

        foreach (var process in processes)
        {
            if (cancellationToken.IsCancellationRequested)
                break;

            current++;
            if (current % 20 == 0)
            {
                ReportProgress(progress, $"扫描进程 ({current}/{total})...", current * 100 / total);
            }

            try
            {
                var processName = process.ProcessName;

                // 跳过系统进程
                if (SystemProcesses.Contains(processName))
                    continue;

                // 获取进程路径
                string? processPath = null;

                // 先尝试从 WMI 结果获取
                if (processPathMap.TryGetValue(process.Id, out var wmiPath))
                {
                    processPath = wmiPath;
                }
                else
                {
                    // 尝试直接获取（可能因权限失败）
                    try
                    {
                        processPath = process.MainModule?.FileName;
                    }
                    catch (Exception)
                    {
                        // 权限不足，跳过
                        continue;
                    }
                }

                if (string.IsNullOrEmpty(processPath))
                    continue;

                // 检查是否应该跳过
                if (context.ShouldSkip(processPath))
                    continue;

                // 检查目录特征
                var matchedFolder = context.MatchesFolderPattern(processPath);

                // 验证数字签名
                var signatureInfo = _signatureVerifier.Verify(processPath);

                // 检查签名黑名单
                var matchedSignature = context.MatchesSignatureBlacklist(signatureInfo.SignerName);

                // 只有匹配规则的才返回
                if (!matchedFolder && !matchedSignature)
                    continue;

                // 计算风险评估（进程正在运行，额外加分）
                var assessment = CalculateRisk(
                    matchedFolder,
                    matchedSignature,
                    signatureInfo.IsValid,
                    isRunning: true);

                // 获取进程内存使用
                long memoryUsage = 0;
                try
                {
                    memoryUsage = process.WorkingSet64;
                }
                catch { }

                items.Add(new RogueItem
                {
                    Name = processName,
                    Path = processPath,
                    ItemType = RogueItemType.Process,
                    Size = memoryUsage,
                    Description = $"运行中的进程: {processName} (PID: {process.Id})",
                    Assessment = assessment,
                    ProcessId = process.Id,
                    Signer = signatureInfo.SignerName,
                    HasValidSignature = signatureInfo.IsValid,
                    Source = "ProcessScanner"
                });

                Logger?.LogDebug("检测到可疑进程: {Name} (PID: {Pid}), 路径: {Path}",
                    processName, process.Id, processPath);
            }
            catch (Exception ex)
            {
                Logger?.LogDebug(ex, "检查进程失败: {Process}", process.ProcessName);
            }
            finally
            {
                process.Dispose();
            }
        }

        return items;
    }

    /// <summary>
    /// 使用 WMI 获取所有进程的路径
    /// WMI 可以获取到更多进程的路径，包括一些需要管理员权限的进程
    /// </summary>
    private async Task<Dictionary<int, string>> GetProcessPathsViaWmiAsync(CancellationToken cancellationToken)
    {
        var result = new Dictionary<int, string>();

        await Task.Run(() =>
        {
            try
            {
                using var searcher = new ManagementObjectSearcher(
                    "SELECT ProcessId, ExecutablePath FROM Win32_Process WHERE ExecutablePath IS NOT NULL");

                foreach (ManagementObject obj in searcher.Get())
                {
                    if (cancellationToken.IsCancellationRequested)
                        break;

                    try
                    {
                        var pid = Convert.ToInt32(obj["ProcessId"]);
                        var path = obj["ExecutablePath"]?.ToString();

                        if (!string.IsNullOrEmpty(path))
                        {
                            result[pid] = path;
                        }
                    }
                    catch
                    {
                        // 忽略单个进程的错误
                    }
                }
            }
            catch (Exception ex)
            {
                Logger?.LogDebug(ex, "WMI 查询进程路径失败");
            }
        }, cancellationToken);

        return result;
    }

    /// <summary>
    /// 终止进程（供清理时调用）
    /// </summary>
    public static bool TerminateProcess(int processId)
    {
        // 先获取进程名（用于后续方法）
        string? processName = null;
        try
        {
            using var p = Process.GetProcessById(processId);
            processName = p.ProcessName;
        }
        catch { }

        // 尝试方法1: 直接 Kill
        try
        {
            using var process = Process.GetProcessById(processId);
            if (process.HasExited)
                return true;

            process.Kill(entireProcessTree: true);
            if (process.WaitForExit(5000))
                return true;
        }
        catch (ArgumentException)
        {
            return true; // 进程已不存在
        }
        catch (InvalidOperationException)
        {
            return true; // 进程已退出
        }
        catch
        {
            // 继续尝试其他方法
        }

        // 尝试方法2: 使用 taskkill /F /T /PID
        if (TryTaskkillByPid(processId))
            return true;

        // 尝试方法3: 使用 taskkill /F /IM（按进程名）
        if (!string.IsNullOrEmpty(processName) && TryTaskkillByName(processName))
        {
            if (!IsProcessRunning(processId))
                return true;
        }

        // 尝试方法4: 使用 WMI 终止
        if (TryWmiTerminate(processId))
            return true;

        // 尝试方法5: 使用 wmic 命令行
        if (TryWmicTerminate(processId))
            return true;

        // 检查进程是否真的还在运行
        return !IsProcessRunning(processId);
    }

    private static bool TryTaskkillByPid(int processId)
    {
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = "taskkill",
                Arguments = $"/F /T /PID {processId}",
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };

            using var taskkill = Process.Start(psi);
            if (taskkill != null && taskkill.WaitForExit(10000))
            {
                return taskkill.ExitCode == 0 || !IsProcessRunning(processId);
            }
        }
        catch { }
        return false;
    }

    private static bool TryTaskkillByName(string processName)
    {
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = "taskkill",
                Arguments = $"/F /IM \"{processName}.exe\"",
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };

            using var taskkill = Process.Start(psi);
            taskkill?.WaitForExit(10000);
            return true;
        }
        catch { }
        return false;
    }

    private static bool TryWmiTerminate(int processId)
    {
        try
        {
            using var searcher = new ManagementObjectSearcher(
                $"SELECT * FROM Win32_Process WHERE ProcessId = {processId}");

            foreach (ManagementObject obj in searcher.Get())
            {
                try
                {
                    var result = obj.InvokeMethod("Terminate", null);
                    obj.Dispose();
                    // 0 = 成功
                    if (result != null && (uint)result == 0)
                        return true;
                }
                catch { }
            }
        }
        catch { }
        return !IsProcessRunning(processId);
    }

    private static bool TryWmicTerminate(int processId)
    {
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = "wmic",
                Arguments = $"process where processid=\"{processId}\" delete",
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };

            using var wmic = Process.Start(psi);
            if (wmic != null && wmic.WaitForExit(10000))
            {
                return !IsProcessRunning(processId);
            }
        }
        catch { }
        return false;
    }

    /// <summary>
    /// 检查进程是否仍在运行
    /// </summary>
    public static bool IsProcessRunning(int processId)
    {
        try
        {
            using var process = Process.GetProcessById(processId);
            return !process.HasExited;
        }
        catch
        {
            return false;
        }
    }
}
