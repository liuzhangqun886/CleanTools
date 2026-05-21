using Microsoft.Extensions.Logging;
using System.Diagnostics;

namespace CleanTools.Core.Services.Everything;

/// <summary>
/// Everything 检测和状态检查服务
/// </summary>
public class EverythingChecker
{
    private readonly ILogger<EverythingChecker> _logger;
    private const string EverythingToolsFolder = "Everything";

    public EverythingChecker(ILogger<EverythingChecker> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// 获取内置便携版 Everything 路径
    /// </summary>
    public string? GetPortableExePath()
    {
        try
        {
            var appDir = AppDomain.CurrentDomain.BaseDirectory;
            var portablePath = System.IO.Path.Combine(appDir, "tools", EverythingToolsFolder, "Everything.exe");
            if (System.IO.File.Exists(portablePath))
            {
                _logger.LogDebug("找到内置便携版 Everything: {Path}", portablePath);
                return portablePath;
            }
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "获取便携版 Everything 路径失败");
            return null;
        }
    }

    /// <summary>
    /// 检查是否有内置便携版
    /// </summary>
    public bool HasPortableEverything() => !string.IsNullOrEmpty(GetPortableExePath());

    /// <summary>
    /// 获取内置 Everything 安装包路径
    /// </summary>
    public string? GetEmbeddedInstallerPath()
    {
        try
        {
            var appDir = AppDomain.CurrentDomain.BaseDirectory;
            var toolsDir = System.IO.Path.Combine(appDir, "tools", EverythingToolsFolder);
            
            var installerNames = Environment.Is64BitOperatingSystem
                ? new[] { "Everything-1.4.1.1030.x64-Setup.exe", "Everything64-Setup.exe", "Everything-Setup.exe" }
                : new[] { "Everything-1.4.1.1030.x86-Setup.exe", "Everything-Setup.exe" };
            
            foreach (var name in installerNames)
            {
                var path = System.IO.Path.Combine(toolsDir, name);
                if (System.IO.File.Exists(path))
                {
                    _logger.LogDebug("找到内置 Everything 安装包: {Path}", path);
                    return path;
                }
            }
            
            _logger.LogDebug("未找到内置 Everything 安装包，目录: {Dir}", toolsDir);
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "获取内置 Everything 安装包路径失败");
            return null;
        }
    }
    
    /// <summary>
    /// 检查是否有内置安装包
    /// </summary>
    public bool HasEmbeddedInstaller() => !string.IsNullOrEmpty(GetEmbeddedInstallerPath());

    
    /// <summary>
    /// 安装内置 Everything（静默安装）
    /// </summary>
    public async Task<bool> InstallEverythingAsync()
    {
        var installerPath = GetEmbeddedInstallerPath();
        if (string.IsNullOrEmpty(installerPath))
        {
            _logger.LogWarning("未找到内置 Everything 安装包");
            return false;
        }
        
        try
        {
            _logger.LogInformation("开始安装 Everything: {Path}", installerPath);
            
            var startInfo = new ProcessStartInfo
            {
                FileName = installerPath,
                Arguments = "/S",
                UseShellExecute = true,
                Verb = "runas"
            };
            
            var process = Process.Start(startInfo);
            if (process == null)
            {
                _logger.LogError("无法启动 Everything 安装程序");
                return false;
            }
            
            await Task.Run(() => process.WaitForExit(60000));
            
            if (!process.HasExited)
            {
                _logger.LogWarning("Everything 安装超时");
                return false;
            }
            
            _logger.LogInformation("Everything 安装完成，退出代码: {ExitCode}", process.ExitCode);
            await Task.Delay(3000);
            
            var status = CheckStatus();
            if (status.IsInstalled)
            {
                _logger.LogInformation("Everything 安装成功");
                return true;
            }
            
            _logger.LogWarning("Everything 安装后检测失败");
            return false;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "安装 Everything 失败");
            return false;
        }
    }

    /// <summary>
    /// 检查 Everything 状态
    /// </summary>
    public EverythingStatus CheckStatus()
    {
        var status = new EverythingStatus();

        try
        {
            status.IsProcessRunning = IsEverythingProcessRunning();
            status.IsInstalled = IsEverythingInstalled();

            if (status.IsProcessRunning)
            {
                try
                {
                    status.IsDatabaseLoaded = EverythingNative.Everything_IsDBLoaded();
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "无法检查 Everything 数据库状态");
                    status.IsDatabaseLoaded = false;
                }
            }

            if (status.IsProcessRunning && status.IsDatabaseLoaded)
            {
                try
                {
                    status.Version = EverythingNative.GetVersionString();
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "无法获取 Everything 版本");
                }
            }

            if (status.IsInstalled)
            {
                status.InstallPath = GetEverythingInstallPath();
            }

            status.OverallStatus = DetermineOverallStatus(status);

            _logger.LogInformation(
                "Everything 状态检查完成: {Status}, 已安装: {Installed}, 进程运行: {Running}, 数据库加载: {DBLoaded}",
                status.OverallStatus, status.IsInstalled, status.IsProcessRunning, status.IsDatabaseLoaded);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "检查 Everything 状态时出错");
            status.OverallStatus = EverythingOverallStatus.Error;
            status.ErrorMessage = ex.Message;
        }

        return status;
    }

    private bool IsEverythingProcessRunning()
    {
        try
        {
            var processes = Process.GetProcessesByName("Everything");
            return processes.Length > 0;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "检查 Everything 进程失败");
            return false;
        }
    }

    private bool IsEverythingInstalled()
    {
        try
        {
            // 1. 优先检查内置便携版
            if (HasPortableEverything())
            {
                _logger.LogDebug("检测到内置便携版 Everything");
                return true;
            }

            // 2. 检查注册表安装路径
            var installPath = GetEverythingInstallPath();
            if (!string.IsNullOrEmpty(installPath) && System.IO.Directory.Exists(installPath))
            {
                var exePath = System.IO.Path.Combine(installPath, "Everything.exe");
                if (System.IO.File.Exists(exePath))
                    return true;
            }

            // 3. 检查常用安装路径
            var commonPaths = new[]
            {
                System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Everything"),
                System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Everything"),
                System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Everything")
            };

            foreach (var path in commonPaths)
            {
                var exePath = System.IO.Path.Combine(path, "Everything.exe");
                if (System.IO.File.Exists(exePath))
                    return true;
            }

            return false;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "检查 Everything 安装状态失败");
            return false;
        }
    }


    private string? GetEverythingInstallPath()
    {
        try
        {
            using var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\voidtools\Everything");
            if (key != null)
            {
                var path = key.GetValue("Path") as string;
                if (!string.IsNullOrEmpty(path))
                    return path;
            }

            using var localMachineKey = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SOFTWARE\voidtools\Everything");
            if (localMachineKey != null)
            {
                var path = localMachineKey.GetValue("Path") as string;
                if (!string.IsNullOrEmpty(path))
                    return path;
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "从注册表读取 Everything 路径失败");
        }

        return null;
    }

    private static EverythingOverallStatus DetermineOverallStatus(EverythingStatus status)
    {
        if (!status.IsInstalled) return EverythingOverallStatus.NotInstalled;
        if (!status.IsProcessRunning) return EverythingOverallStatus.NotRunning;
        if (!status.IsDatabaseLoaded) return EverythingOverallStatus.DatabaseNotLoaded;
        return EverythingOverallStatus.Ready;
    }

    /// <summary>
    /// 尝试启动 Everything（优先便携版）
    /// </summary>
    public bool TryStartEverything()
    {
        try
        {
            string? exePath = null;

            // 1. 优先使用内置便携版
            exePath = GetPortableExePath();

            // 2. 检查注册表安装路径
            if (string.IsNullOrEmpty(exePath))
            {
                var installPath = GetEverythingInstallPath();
                if (!string.IsNullOrEmpty(installPath))
                {
                    var path = System.IO.Path.Combine(installPath, "Everything.exe");
                    if (System.IO.File.Exists(path))
                        exePath = path;
                }
            }

            // 3. 检查常用安装路径
            if (string.IsNullOrEmpty(exePath))
            {
                var commonPaths = new[]
                {
                    System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Everything", "Everything.exe"),
                    System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Everything", "Everything.exe"),
                    System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Everything", "Everything.exe")
                };

                foreach (var path in commonPaths)
                {
                    if (System.IO.File.Exists(path))
                    {
                        exePath = path;
                        break;
                    }
                }
            }

            if (string.IsNullOrEmpty(exePath))
            {
                _logger.LogWarning("无法找到 Everything 可执行文件");
                return false;
            }

            _logger.LogInformation("启动 Everything: {Path}", exePath);

            // 检查当前进程是否以管理员权限运行
            bool isAdmin = false;
            try
            {
                using var identity = System.Security.Principal.WindowsIdentity.GetCurrent();
                var principal = new System.Security.Principal.WindowsPrincipal(identity);
                isAdmin = principal.IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator);
            }
            catch { }

            var startInfo = new ProcessStartInfo
            {
                FileName = exePath,
                Arguments = "-startup", // 后台启动
                UseShellExecute = true,
                WorkingDirectory = System.IO.Path.GetDirectoryName(exePath)
            };

            // 如果当前是管理员，以管理员权限启动 Everything（避免 IPC 权限不匹配）
            if (isAdmin)
            {
                startInfo.Verb = "runas";
            }

            Process.Start(startInfo);
            Thread.Sleep(2000);

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "启动 Everything 失败");
            return false;
        }
    }

    /// <summary>
    /// 获取下载链接
    /// </summary>
    public EverythingDownloadInfo GetDownloadInfo() => new()
    {
        OfficialWebsite = "https://www.voidtools.com/",
        DownloadPageUrl = "https://www.voidtools.com/downloads/",
        DirectDownloadUrl = "https://www.voidtools.com/Everything-1.4.1.1030.x64-Setup.exe",
        MinimumVersion = "1.4.1",
        RecommendedVersion = "1.5.0 或更高"
    };
}

/// <summary>
/// Everything 状态信息
/// </summary>
public class EverythingStatus
{
    public bool IsInstalled { get; set; }
    public bool IsProcessRunning { get; set; }
    public bool IsDatabaseLoaded { get; set; }
    public string? Version { get; set; }
    public string? InstallPath { get; set; }
    public EverythingOverallStatus OverallStatus { get; set; }
    public string? ErrorMessage { get; set; }
    public bool IsReady => OverallStatus == EverythingOverallStatus.Ready;

    public string GetStatusDescription() => OverallStatus switch
    {
        EverythingOverallStatus.Ready => "Everything 已就绪",
        EverythingOverallStatus.NotInstalled => "Everything 未安装",
        EverythingOverallStatus.NotRunning => "Everything 未运行",
        EverythingOverallStatus.DatabaseNotLoaded => "Everything 数据库未加载",
        EverythingOverallStatus.Error => $"检查失败: {ErrorMessage}",
        _ => "未知状态"
    };

    public string GetSuggestedAction() => OverallStatus switch
    {
        EverythingOverallStatus.Ready => "无需操作",
        EverythingOverallStatus.NotInstalled => "请下载并安装 Everything",
        EverythingOverallStatus.NotRunning => "请启动 Everything 应用程序",
        EverythingOverallStatus.DatabaseNotLoaded => "请等待 Everything 数据库加载完成",
        EverythingOverallStatus.Error => "请检查错误信息",
        _ => "请检查 Everything 状态"
    };
}

public enum EverythingOverallStatus
{
    NotInstalled,
    NotRunning,
    DatabaseNotLoaded,
    Ready,
    Error
}

public class EverythingDownloadInfo
{
    public string OfficialWebsite { get; set; } = string.Empty;
    public string DownloadPageUrl { get; set; } = string.Empty;
    public string DirectDownloadUrl { get; set; } = string.Empty;
    public string MinimumVersion { get; set; } = string.Empty;
    public string RecommendedVersion { get; set; } = string.Empty;
}
