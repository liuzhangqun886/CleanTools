using System.Diagnostics;
using System.Security.Principal;

namespace CleanTools.UI.Helpers;

/// <summary>
/// 管理员权限辅助类
/// </summary>
public static class AdminHelper
{
    /// <summary>
    /// 检查当前进程是否以管理员权限运行
    /// </summary>
    public static bool IsRunningAsAdministrator()
    {
        try
        {
            var identity = WindowsIdentity.GetCurrent();
            var principal = new WindowsPrincipal(identity);
            return principal.IsInRole(WindowsBuiltInRole.Administrator);
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// 重新以管理员权限启动应用
    /// </summary>
    public static void RestartAsAdministrator()
    {
        try
        {
            var processInfo = new ProcessStartInfo
            {
                FileName = Environment.ProcessPath ?? Process.GetCurrentProcess().MainModule?.FileName,
                UseShellExecute = true,
                Verb = "runas" // 请求管理员权限
            };

            Process.Start(processInfo);
            Environment.Exit(0);
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException("无法以管理员权限重新启动应用", ex);
        }
    }

    /// <summary>
    /// 获取当前用户名
    /// </summary>
    public static string GetCurrentUserName()
    {
        try
        {
            return WindowsIdentity.GetCurrent().Name;
        }
        catch
        {
            return "Unknown";
        }
    }
}
