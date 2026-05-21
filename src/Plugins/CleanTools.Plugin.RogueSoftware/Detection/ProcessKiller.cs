using System.Diagnostics;
using System.Management;
using System.Runtime.InteropServices;
using Microsoft.Extensions.Logging;

namespace CleanTools.Plugins.RogueSoftware.Detection;

/// <summary>
/// 进程终止器 - 查找并终止占用指定路径的进程
/// </summary>
public class ProcessKiller
{
    private readonly ILogger? _logger;

    public ProcessKiller(ILogger? logger = null)
    {
        _logger = logger;
    }

    /// <summary>
    /// 终止占用指定目录的所有进程
    /// </summary>
    /// <param name="directoryPath">目标目录路径</param>
    /// <returns>被终止的进程数量</returns>
    public int TerminateProcessesInDirectory(string directoryPath)
    {
        if (string.IsNullOrEmpty(directoryPath) || !Directory.Exists(directoryPath))
            return 0;

        var normalizedPath = Path.GetFullPath(directoryPath).TrimEnd('\\', '/');
        var terminatedCount = 0;
        var processesToKill = new List<Process>();

        try
        {
            // 使用 WMI 获取所有进程及其路径
            using var searcher = new ManagementObjectSearcher(
                "SELECT ProcessId, ExecutablePath FROM Win32_Process WHERE ExecutablePath IS NOT NULL");

            foreach (ManagementObject obj in searcher.Get())
            {
                try
                {
                    var exePath = obj["ExecutablePath"]?.ToString();
                    if (string.IsNullOrEmpty(exePath)) continue;

                    var exeDir = Path.GetDirectoryName(exePath);
                    if (string.IsNullOrEmpty(exeDir)) continue;

                    // 检查进程是否在目标目录下
                    if (exeDir.StartsWith(normalizedPath, StringComparison.OrdinalIgnoreCase))
                    {
                        var pid = Convert.ToInt32(obj["ProcessId"]);
                        if (pid <= 4) continue; // 跳过系统进程

                        try
                        {
                            var process = Process.GetProcessById(pid);
                            processesToKill.Add(process);
                        }
                        catch
                        {
                            // 进程可能已退出
                        }
                    }
                }
                catch
                {
                    // 单个进程处理失败，继续下一个
                }
            }
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "WMI 查询进程失败，尝试备用方法");
            // 备用方法：遍历所有进程
            processesToKill = FindProcessesByMainModule(normalizedPath);
        }

        // 终止找到的进程
        foreach (var process in processesToKill)
        {
            try
            {
                if (!process.HasExited)
                {
                    _logger?.LogInformation("正在终止占用进程: {ProcessName} (PID: {Pid})",
                        process.ProcessName, process.Id);

                    process.Kill(entireProcessTree: true);
                    process.WaitForExit(3000);
                    terminatedCount++;
                }
            }
            catch (Exception ex)
            {
                _logger?.LogWarning(ex, "终止进程 {ProcessName} 失败", process.ProcessName);
            }
            finally
            {
                process.Dispose();
            }
        }

        return terminatedCount;
    }

    /// <summary>
    /// 终止占用指定文件的进程
    /// </summary>
    /// <param name="filePath">目标文件路径</param>
    /// <returns>是否成功</returns>
    public bool TerminateProcessUsingFile(string filePath)
    {
        if (string.IsNullOrEmpty(filePath) || !File.Exists(filePath))
            return true;

        var normalizedPath = Path.GetFullPath(filePath);
        var terminated = false;

        try
        {
            using var searcher = new ManagementObjectSearcher(
                "SELECT ProcessId, ExecutablePath FROM Win32_Process WHERE ExecutablePath IS NOT NULL");

            foreach (ManagementObject obj in searcher.Get())
            {
                try
                {
                    var exePath = obj["ExecutablePath"]?.ToString();
                    if (string.IsNullOrEmpty(exePath)) continue;

                    if (string.Equals(Path.GetFullPath(exePath), normalizedPath, StringComparison.OrdinalIgnoreCase))
                    {
                        var pid = Convert.ToInt32(obj["ProcessId"]);
                        if (pid <= 4) continue;

                        try
                        {
                            using var process = Process.GetProcessById(pid);
                            if (!process.HasExited)
                            {
                                _logger?.LogInformation("正在终止进程: {ProcessName} (PID: {Pid})",
                                    process.ProcessName, pid);
                                process.Kill(entireProcessTree: true);
                                process.WaitForExit(3000);
                                terminated = true;
                            }
                        }
                        catch
                        {
                            // 进程可能已退出
                        }
                    }
                }
                catch
                {
                    // 继续处理下一个
                }
            }
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "查找占用文件的进程失败: {Path}", filePath);
        }

        return terminated;
    }

    /// <summary>
    /// 通过 MainModule 查找进程（备用方法）
    /// </summary>
    private List<Process> FindProcessesByMainModule(string directoryPath)
    {
        var result = new List<Process>();

        foreach (var process in Process.GetProcesses())
        {
            try
            {
                var mainModule = process.MainModule;
                if (mainModule?.FileName == null) continue;

                var exeDir = Path.GetDirectoryName(mainModule.FileName);
                if (!string.IsNullOrEmpty(exeDir) &&
                    exeDir.StartsWith(directoryPath, StringComparison.OrdinalIgnoreCase))
                {
                    result.Add(process);
                }
                else
                {
                    process.Dispose();
                }
            }
            catch
            {
                process.Dispose();
            }
        }

        return result;
    }

    /// <summary>
    /// 检查目录下是否有运行中的进程
    /// </summary>
    public bool HasRunningProcesses(string directoryPath)
    {
        if (string.IsNullOrEmpty(directoryPath) || !Directory.Exists(directoryPath))
            return false;

        var normalizedPath = Path.GetFullPath(directoryPath).TrimEnd('\\', '/');

        try
        {
            using var searcher = new ManagementObjectSearcher(
                "SELECT ProcessId, ExecutablePath FROM Win32_Process WHERE ExecutablePath IS NOT NULL");

            foreach (ManagementObject obj in searcher.Get())
            {
                try
                {
                    var exePath = obj["ExecutablePath"]?.ToString();
                    if (string.IsNullOrEmpty(exePath)) continue;

                    var exeDir = Path.GetDirectoryName(exePath);
                    if (!string.IsNullOrEmpty(exeDir) &&
                        exeDir.StartsWith(normalizedPath, StringComparison.OrdinalIgnoreCase))
                    {
                        return true;
                    }
                }
                catch
                {
                    // 继续检查下一个
                }
            }
        }
        catch
        {
            // WMI 失败时返回 false，后续删除时会处理
        }

        return false;
    }
}
