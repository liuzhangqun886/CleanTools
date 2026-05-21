using Microsoft.Extensions.Logging;
using System.Diagnostics;

namespace CleanTools.Core.Services.Everything;

public class EverythingInstaller
{
    private readonly ILogger<EverythingInstaller> _logger;

    public EverythingInstaller(ILogger<EverythingInstaller> logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// 获取内置便携版 Everything 路径
    /// </summary>
    public string? GetPortableExePath()
    {
        var appDir = AppDomain.CurrentDomain.BaseDirectory;
        var portablePath = System.IO.Path.Combine(appDir, "tools", "Everything", "Everything.exe");
        if (System.IO.File.Exists(portablePath))
        {
            _logger.LogDebug("Found portable Everything: {Path}", portablePath);
            return portablePath;
        }
        return null;
    }

    /// <summary>
    /// 检查是否有可用的 Everything（便携版或系统安装版）
    /// </summary>
    public bool IsEverythingInstalled()
    {
        // 1. 优先检查内置便携版
        var portablePath = GetPortableExePath();
        if (portablePath != null)
        {
            _logger.LogInformation("Everything portable found: {Path}", portablePath);
            return true;
        }

        // 2. 检查系统安装版（注册表）
        try
        {
            using var key = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SOFTWARE\voidtools\Everything");
            if (key != null)
            {
                var path = key.GetValue("InstallDir") as string;
                if (!string.IsNullOrEmpty(path) && System.IO.File.Exists(System.IO.Path.Combine(path, "Everything.exe")))
                {
                    _logger.LogInformation("Everything installed at: {Path}", path);
                    return true;
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "注册表查询失败，尝试常用路径");
        }

        // 3. 检查常用安装路径
        var paths = GetCommonPaths();
        foreach (var path in paths)
        {
            if (System.IO.File.Exists(path))
            {
                _logger.LogInformation("Everything found at: {Path}", path);
                return true;
            }
        }

        _logger.LogInformation("Everything not found");
        return false;
    }

    public string? GetEverythingExePath()
    {
        // 1. 优先使用内置便携版
        var portablePath = GetPortableExePath();
        if (portablePath != null)
            return portablePath;

        // 2. 检查系统安装版（注册表）
        try
        {
            using var key = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SOFTWARE\voidtools\Everything");
            if (key != null)
            {
                var installDir = key.GetValue("InstallDir") as string;
                if (!string.IsNullOrEmpty(installDir))
                {
                    var exePath = System.IO.Path.Combine(installDir, "Everything.exe");
                    if (System.IO.File.Exists(exePath))
                        return exePath;
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "注册表查询失败，尝试常用路径");
        }

        // 3. 检查常用安装路径
        var paths = GetCommonPaths();
        foreach (var path in paths)
        {
            if (System.IO.File.Exists(path))
                return path;
        }
        return null;
    }

    private static string[] GetCommonPaths()
    {
        return new[]
        {
            System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Everything", "Everything.exe"),
            System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Everything", "Everything.exe"),
            @"C:\Program Files\Everything\Everything.exe",
            @"C:\Program Files (x86)\Everything\Everything.exe"
        };
    }

    public string? GetInstallerPath()
    {
        var appDir = AppDomain.CurrentDomain.BaseDirectory;
        var toolsDir = System.IO.Path.Combine(appDir, "tools", "Everything");
        
        // 优先使用 64 位安装包
        var installer64Path = System.IO.Path.Combine(toolsDir, "Everything-1.4.1.1030.x64-Setup.exe");
        if (System.IO.File.Exists(installer64Path))
        {
            _logger.LogInformation("Found 64-bit installer: {Path}", installer64Path);
            return installer64Path;
        }
        
        // 回退到 32 位安装包
        var installer32Path = System.IO.Path.Combine(toolsDir, "Everything-1.4.1.1030.x86-Setup.exe");
        if (System.IO.File.Exists(installer32Path))
        {
            _logger.LogInformation("Found 32-bit installer: {Path}", installer32Path);
            return installer32Path;
        }

        _logger.LogWarning("Installer not found in: {Dir}", toolsDir);
        return null;
    }

    public async Task<bool> InstallAsync(IProgress<string>? progress = null)
    {
        var installerPath = GetInstallerPath();
        if (string.IsNullOrEmpty(installerPath))
        {
            _logger.LogError("Installer not found");
            return false;
        }

        try
        {
            progress?.Report("正在安装...");
            _logger.LogInformation("Installing Everything: {Path}", installerPath);

            var psi = new ProcessStartInfo
            {
                FileName = installerPath,
                Arguments = "/S",
                UseShellExecute = true,
                Verb = "runas"
            };

            Process? process;
            try
            {
                process = Process.Start(psi);
            }
            catch (System.ComponentModel.Win32Exception ex) when (ex.NativeErrorCode == 1223)
            {
                _logger.LogWarning("User cancelled UAC");
                progress?.Report("需要管理员权限");
                return false;
            }

            if (process == null)
            {
                _logger.LogError("Failed to start installer");
                return false;
            }

            progress?.Report("正在安装 Everything...");
            await Task.Run(() => process.WaitForExit(120000));

            if (!process.HasExited)
            {
                _logger.LogWarning("Install timeout");
                try { process.Kill(); } catch { }
                return false;
            }

            _logger.LogInformation("Installer exit code: {Code}", process.ExitCode);
            progress?.Report("验证安装...");
            await Task.Delay(2000);

            var installed = IsEverythingInstalled();

            if (installed)
            {
                _logger.LogInformation("Everything installed successfully");
                progress?.Report("正在启动 Everything...");
                
                // 安装程序通常会自动启动 Everything，等待一下
                await Task.Delay(3000);
                
                // 如果没有自动启动，手动启动
                if (!IsEverythingRunning())
                {
                    _logger.LogInformation("Everything not running after install, starting manually...");
                    TryStartEverything();
                    await Task.Delay(3000);
                }
                
                progress?.Report("安装完成！");
            }
            else
            {
                _logger.LogWarning("Installation verification failed");
                progress?.Report("安装可能失败");
            }

            return installed;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Install failed: {Message}", ex.Message);
            return false;
        }
    }

    public bool IsEverythingRunning()
    {
        _logger.LogInformation("[DEBUG] IsEverythingRunning() 开始检测...");
        
        // 使用进程检测
        try
        {
            var processes = Process.GetProcessesByName("Everything");
            _logger.LogInformation("[DEBUG] 进程检测: 找到 {Count} 个 Everything 进程", processes.Length);
            
            foreach (var p in processes)
            {
                _logger.LogInformation("[DEBUG] 进程: PID={PID}, Name={Name}", p.Id, p.ProcessName);
            }
            
            if (processes.Length > 0)
            {
                return true;
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "[DEBUG] 进程检测异常: {Message}", ex.Message);
        }

        _logger.LogInformation("[DEBUG] IsEverythingRunning() 返回 false");
        return false;
    }

    /// <summary>
    /// 检查 Everything 是否就绪（进程运行且数据库已加载）
    /// </summary>
    public bool IsEverythingReady()
    {
        _logger.LogInformation("[DEBUG] IsEverythingReady() 开始检测...");
        
        var running = IsEverythingRunning();
        _logger.LogInformation("[DEBUG] 进程运行状态: {Running}", running);
        
        if (!running)
            return false;

        try
        {
            var dbLoaded = EverythingNative.Everything_IsDBLoaded();
            var lastError = EverythingNative.Everything_GetLastError();
            _logger.LogInformation("[DEBUG] SDK Everything_IsDBLoaded() 返回: {DBLoaded}, LastError: {Error}", dbLoaded, lastError);
            return dbLoaded;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "[DEBUG] SDK 调用异常: {Message}", ex.Message);
            return false;
        }
    }

    /// <summary>
    /// 检查是否存在 IPC 通信错误（通常是权限不匹配导致）
    /// </summary>
    public bool HasIpcError()
    {
        try
        {
            // 先调用一次 IsDBLoaded 触发错误
            EverythingNative.Everything_IsDBLoaded();
            var lastError = EverythingNative.Everything_GetLastError();
            return lastError == EverythingNative.ErrorCode.Ipc;
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "检查 IPC 错误时发生异常");
            return false;
        }
    }

    /// <summary>
    /// 等待 Everything 数据库加载完成
    /// </summary>
    public async Task<bool> WaitForReadyAsync(int timeoutSeconds = 60, IProgress<string>? progress = null)
    {
        _logger.LogInformation("[DEBUG] WaitForReadyAsync() 开始，超时={Timeout}s", timeoutSeconds);
        
        if (!IsEverythingRunning())
        {
            _logger.LogWarning("[DEBUG] Everything 进程未运行，直接返回 false");
            return false;
        }

        for (int i = 0; i < timeoutSeconds; i++)
        {
            try
            {
                var dbLoaded = EverythingNative.Everything_IsDBLoaded();
                var lastError = EverythingNative.Everything_GetLastError();
                _logger.LogInformation("[DEBUG] 第 {Second}s: Everything_IsDBLoaded() = {Result}, LastError = {Error}", i + 1, dbLoaded, lastError);
                
                if (dbLoaded)
                {
                    _logger.LogInformation("[DEBUG] 数据库已加载，耗时 {Seconds}s", i + 1);
                    return true;
                }
                
                // 如果是 IPC 错误，记录详细信息
                if (lastError == EverythingNative.ErrorCode.Ipc)
                {
                    _logger.LogWarning("[DEBUG] IPC 通信失败，Everything 可能未启用 IPC 或权限不匹配");
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning("[DEBUG] 第 {Second}s: SDK 调用异常: {Message}", i + 1, ex.Message);
            }

            progress?.Report($"等待 Everything 加载数据库... ({i + 1}s)");
            await Task.Delay(1000);
        }

        _logger.LogWarning("[DEBUG] 等待超时，{Seconds}s 后数据库仍未加载", timeoutSeconds);
        return false;
    }

    public bool TryStartEverything()
    {
        var exePath = GetEverythingExePath();
        if (string.IsNullOrEmpty(exePath))
        {
            _logger.LogWarning("Everything executable not found");
            return false;
        }

        _logger.LogInformation("Starting Everything: {Path}", exePath);

        // 检查当前进程是否以管理员权限运行
        bool isAdmin = false;
        try
        {
            using var identity = System.Security.Principal.WindowsIdentity.GetCurrent();
            var principal = new System.Security.Principal.WindowsPrincipal(identity);
            isAdmin = principal.IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator);
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "检查管理员权限时发生异常，假定为非管理员");
        }

        _logger.LogInformation("[DEBUG] 当前进程管理员权限: {IsAdmin}", isAdmin);

        // 如果当前以管理员权限运行，需要以管理员权限启动 Everything
        // 否则 IPC 通信会因为权限不匹配而失败
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = exePath,
                Arguments = "-startup", // 后台启动，不显示前台界面
                UseShellExecute = true,
                WorkingDirectory = System.IO.Path.GetDirectoryName(exePath)
            };

            // 如果当前是管理员，以管理员权限启动 Everything
            if (isAdmin)
            {
                psi.Verb = "runas";
                _logger.LogInformation("[DEBUG] 以管理员权限后台启动 Everything");
            }

            var process = Process.Start(psi);
            if (process != null)
            {
                _logger.LogInformation("Everything started in background, PID: {PID}", process.Id);
                return true;
            }
        }
        catch (System.ComponentModel.Win32Exception ex) when (ex.NativeErrorCode == 1223)
        {
            // 用户取消了 UAC 提示，尝试以普通权限启动
            _logger.LogWarning("User cancelled UAC, trying without elevation");
            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = exePath,
                    Arguments = "-startup", // 后台启动
                    UseShellExecute = true,
                    WorkingDirectory = System.IO.Path.GetDirectoryName(exePath)
                };
                var process = Process.Start(psi);
                if (process != null)
                {
                    _logger.LogInformation("Everything started in background without elevation, PID: {PID}", process.Id);
                    return true;
                }
            }
            catch (Exception ex2)
            {
                _logger.LogWarning(ex2, "Failed to start Everything without elevation");
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to start Everything");
        }

        return false;
    }
}
