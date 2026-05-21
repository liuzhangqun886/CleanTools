using CleanTools.Core.Services.Everything;
using System;
using System.Diagnostics;
using System.Threading.Tasks;

namespace CleanTools.UI.Helpers;

/// <summary>
/// Everything 安装辅助类
/// </summary>
public static class EverythingHelper
{
    /// <summary>
    /// 获取 EverythingInstaller 实例
    /// </summary>
    public static EverythingInstaller? GetInstaller()
    {
        return App.GetService<EverythingInstaller>();
    }

    /// <summary>
    /// 获取安装包路径
    /// </summary>
    public static string? GetInstallerPath()
    {
        return GetInstaller()?.GetInstallerPath();
    }

    /// <summary>
    /// 执行安装
    /// </summary>
    public static async Task<bool> InstallAsync(IProgress<string>? progress = null)
    {
        var installer = GetInstaller();
        if (installer == null) return false;
        return await installer.InstallAsync(progress);
    }

    /// <summary>
    /// 以管理员权限启动 Everything（后台模式）
    /// </summary>
    public static bool TryStartEverythingAsAdmin()
    {
        var installer = GetInstaller();
        var exePath = installer?.GetEverythingExePath();
        if (string.IsNullOrEmpty(exePath)) return false;

        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = exePath,
                Arguments = "-startup", // 后台启动
                UseShellExecute = true,
                Verb = "runas", // 管理员权限
                WorkingDirectory = System.IO.Path.GetDirectoryName(exePath)
            };

            var process = Process.Start(psi);
            return process != null;
        }
        catch
        {
            return false;
        }
    }
}
