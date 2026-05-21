using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.Extensions.Logging;

namespace CleanTools.Plugins.RogueSoftware.Detection;

/// <summary>
/// 文件锁定解除器 - 查找并终止锁定指定文件的进程
/// 使用 Windows Restart Manager API
/// </summary>
public class FileLockResolver
{
    private readonly ILogger? _logger;

    public FileLockResolver(ILogger? logger = null)
    {
        _logger = logger;
    }

    #region Restart Manager API

    [DllImport("rstrtmgr.dll", CharSet = CharSet.Unicode)]
    private static extern int RmStartSession(out uint pSessionHandle, int dwSessionFlags, string strSessionKey);

    [DllImport("rstrtmgr.dll")]
    private static extern int RmEndSession(uint pSessionHandle);

    [DllImport("rstrtmgr.dll", CharSet = CharSet.Unicode)]
    private static extern int RmRegisterResources(
        uint pSessionHandle,
        uint nFiles,
        string[] rgsFilenames,
        uint nApplications,
        [In] RM_UNIQUE_PROCESS[]? rgApplications,
        uint nServices,
        string[]? rgsServiceNames);

    [DllImport("rstrtmgr.dll")]
    private static extern int RmGetList(
        uint dwSessionHandle,
        out uint pnProcInfoNeeded,
        ref uint pnProcInfo,
        [In, Out] RM_PROCESS_INFO[]? rgAffectedApps,
        out uint lpdwRebootReasons);

    [StructLayout(LayoutKind.Sequential)]
    private struct RM_UNIQUE_PROCESS
    {
        public int dwProcessId;
        public System.Runtime.InteropServices.ComTypes.FILETIME ProcessStartTime;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct RM_PROCESS_INFO
    {
        public RM_UNIQUE_PROCESS Process;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)]
        public string strAppName;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)]
        public string strServiceShortName;
        public int ApplicationType;
        public uint AppStatus;
        public uint TSSessionId;
        [MarshalAs(UnmanagedType.Bool)]
        public bool bRestartable;
    }

    private const int RmRebootReasonNone = 0;
    private const int ERROR_MORE_DATA = 234;

    #endregion

    /// <summary>
    /// 获取锁定指定文件的所有进程
    /// </summary>
    /// <param name="filePath">文件路径</param>
    /// <returns>锁定该文件的进程列表</returns>
    public List<Process> GetLockingProcesses(string filePath)
    {
        var processes = new List<Process>();

        if (string.IsNullOrEmpty(filePath) || !File.Exists(filePath))
            return processes;

        uint sessionHandle;
        var sessionKey = Guid.NewGuid().ToString();

        // 启动 Restart Manager 会话
        var result = RmStartSession(out sessionHandle, 0, sessionKey);
        if (result != 0)
        {
            _logger?.LogWarning("RmStartSession 失败，错误码: {ErrorCode}", result);
            return processes;
        }

        try
        {
            // 注册要检查的文件
            var files = new[] { filePath };
            result = RmRegisterResources(sessionHandle, (uint)files.Length, files, 0, null, 0, null);
            if (result != 0)
            {
                _logger?.LogWarning("RmRegisterResources 失败，错误码: {ErrorCode}", result);
                return processes;
            }

            // 获取锁定进程列表
            uint pnProcInfoNeeded = 0;
            uint pnProcInfo = 0;
            uint rebootReasons;

            result = RmGetList(sessionHandle, out pnProcInfoNeeded, ref pnProcInfo, null, out rebootReasons);

            if (result == ERROR_MORE_DATA && pnProcInfoNeeded > 0)
            {
                var processInfo = new RM_PROCESS_INFO[pnProcInfoNeeded];
                pnProcInfo = pnProcInfoNeeded;

                result = RmGetList(sessionHandle, out pnProcInfoNeeded, ref pnProcInfo, processInfo, out rebootReasons);

                if (result == 0)
                {
                    for (int i = 0; i < pnProcInfo; i++)
                    {
                        try
                        {
                            var process = Process.GetProcessById(processInfo[i].Process.dwProcessId);
                            processes.Add(process);
                        }
                        catch
                        {
                            // 进程可能已退出
                        }
                    }
                }
            }
        }
        finally
        {
            RmEndSession(sessionHandle);
        }

        return processes;
    }

    /// <summary>
    /// 解锁文件 - 终止所有锁定该文件的进程
    /// </summary>
    /// <param name="filePath">文件路径</param>
    /// <returns>被终止的进程数量</returns>
    public int UnlockFile(string filePath)
    {
        var processes = GetLockingProcesses(filePath);
        var terminatedCount = 0;

        foreach (var process in processes)
        {
            try
            {
                // 跳过系统关键进程
                if (IsSystemCriticalProcess(process))
                {
                    _logger?.LogWarning("跳过系统关键进程: {ProcessName} (PID: {Pid})",
                        process.ProcessName, process.Id);
                    continue;
                }

                _logger?.LogInformation("正在终止锁定进程: {ProcessName} (PID: {Pid})",
                    process.ProcessName, process.Id);

                process.Kill(entireProcessTree: true);
                process.WaitForExit(5000);
                terminatedCount++;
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
    /// 解锁目录下所有文件
    /// </summary>
    /// <param name="directoryPath">目录路径</param>
    /// <returns>被终止的进程数量</returns>
    public int UnlockDirectory(string directoryPath)
    {
        if (string.IsNullOrEmpty(directoryPath) || !Directory.Exists(directoryPath))
            return 0;

        var allLockingProcesses = new HashSet<int>();
        var processesToKill = new List<Process>();

        try
        {
            // 枚举目录下所有文件
            foreach (var file in Directory.EnumerateFiles(directoryPath, "*", SearchOption.AllDirectories))
            {
                try
                {
                    var processes = GetLockingProcesses(file);
                    foreach (var process in processes)
                    {
                        if (allLockingProcesses.Add(process.Id))
                        {
                            processesToKill.Add(process);
                        }
                        else
                        {
                            process.Dispose();
                        }
                    }
                }
                catch
                {
                    // 单个文件检查失败，继续下一个
                }
            }
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "枚举目录文件失败: {Path}", directoryPath);
        }

        // 终止所有找到的进程
        var terminatedCount = 0;
        foreach (var process in processesToKill)
        {
            try
            {
                if (IsSystemCriticalProcess(process))
                {
                    _logger?.LogWarning("跳过系统关键进程: {ProcessName}", process.ProcessName);
                    continue;
                }

                _logger?.LogInformation("正在终止锁定进程: {ProcessName} (PID: {Pid})",
                    process.ProcessName, process.Id);

                process.Kill(entireProcessTree: true);
                process.WaitForExit(5000);
                terminatedCount++;
            }
            catch (Exception ex)
            {
                _logger?.LogWarning(ex, "终止进程失败: {ProcessName}", process.ProcessName);
            }
            finally
            {
                process.Dispose();
            }
        }

        return terminatedCount;
    }

    /// <summary>
    /// 检查文件是否被锁定
    /// </summary>
    public bool IsFileLocked(string filePath)
    {
        if (string.IsNullOrEmpty(filePath) || !File.Exists(filePath))
            return false;

        try
        {
            using var stream = File.Open(filePath, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
            return false;
        }
        catch (IOException)
        {
            return true;
        }
    }

    /// <summary>
    /// 尝试删除文件，自动解锁
    /// </summary>
    /// <param name="filePath">文件路径</param>
    /// <param name="maxRetries">最大重试次数</param>
    /// <returns>是否删除成功</returns>
    public bool DeleteFileWithUnlock(string filePath, int maxRetries = 3)
    {
        if (string.IsNullOrEmpty(filePath))
            return true;

        if (!File.Exists(filePath))
            return true;

        for (int i = 0; i < maxRetries; i++)
        {
            try
            {
                File.Delete(filePath);
                return true;
            }
            catch (IOException) when (i < maxRetries - 1)
            {
                _logger?.LogDebug("文件被锁定，尝试解锁: {Path}", filePath);
                var unlocked = UnlockFile(filePath);
                if (unlocked > 0)
                {
                    Thread.Sleep(500); // 等待进程完全退出
                }
                else
                {
                    Thread.Sleep(1000); // 等待一下再重试
                }
            }
            catch (UnauthorizedAccessException)
            {
                _logger?.LogWarning("没有权限删除文件: {Path}", filePath);
                return false;
            }
        }

        return false;
    }

    /// <summary>
    /// 尝试删除目录，自动解锁
    /// </summary>
    /// <param name="directoryPath">目录路径</param>
    /// <param name="maxRetries">最大重试次数</param>
    /// <returns>是否删除成功</returns>
    public bool DeleteDirectoryWithUnlock(string directoryPath, int maxRetries = 3)
    {
        if (string.IsNullOrEmpty(directoryPath))
            return true;

        if (!Directory.Exists(directoryPath))
            return true;

        for (int i = 0; i < maxRetries; i++)
        {
            try
            {
                Directory.Delete(directoryPath, recursive: true);
                return true;
            }
            catch (IOException) when (i < maxRetries - 1)
            {
                _logger?.LogDebug("目录被锁定，尝试解锁: {Path}", directoryPath);
                var unlocked = UnlockDirectory(directoryPath);
                if (unlocked > 0)
                {
                    _logger?.LogInformation("已终止 {Count} 个锁定进程", unlocked);
                    Thread.Sleep(1000); // 等待进程完全退出
                }
                else
                {
                    Thread.Sleep(1000);
                }
            }
            catch (UnauthorizedAccessException)
            {
                _logger?.LogWarning("没有权限删除目录: {Path}", directoryPath);
                return false;
            }
        }

        return false;
    }

    /// <summary>
    /// 判断是否为系统关键进程
    /// </summary>
    private static bool IsSystemCriticalProcess(Process process)
    {
        var criticalProcesses = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "System", "smss", "csrss", "wininit", "services", "lsass",
            "svchost", "winlogon", "dwm", "explorer", "taskhostw",
            "RuntimeBroker", "ShellExperienceHost", "SearchHost"
        };

        return process.Id <= 4 || criticalProcesses.Contains(process.ProcessName);
    }
}
