using System.Diagnostics;
using Microsoft.Extensions.Logging;

namespace CleanTools.Plugins.Registry.Services;

/// <summary>
/// 注册表备份服务 — 清理前将受影响的键导出为 .reg 文件
/// </summary>
public class RegistryBackupService
{
    private readonly ILogger<RegistryBackupService> _logger;

    public RegistryBackupService(ILogger<RegistryBackupService> logger)
    {
        _logger = logger;
        BackupDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "CleanTools", "RegistryBackups");
    }

    public string BackupDirectory { get; }

    /// <summary>
    /// 在清理前对所有涉及的根键做 reg export 备份
    /// </summary>
    public async Task BackupBeforeCleanAsync(
        IEnumerable<string> keyPaths,
        CancellationToken cancellationToken = default)
    {
        var distinctRoots = keyPaths
            .Select(GetRootKeyForBackup)
            .Where(k => k != null)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (distinctRoots.Count == 0) return;

        Directory.CreateDirectory(BackupDirectory);
        var timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
        var successCount = 0;

        foreach (var root in distinctRoots)
        {
            if (cancellationToken.IsCancellationRequested) break;

            var safeFileName = root!.Replace('\\', '_').Replace(':', '_');
            if (safeFileName.Length > 60) safeFileName = safeFileName[..60];
            var backupFile = Path.Combine(BackupDirectory, $"{timestamp}_{safeFileName}.reg");

            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = "reg.exe",
                    Arguments = $"export \"{root}\" \"{backupFile}\" /y",
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true
                };

                using var process = Process.Start(psi);
                if (process == null) continue;

                await process.WaitForExitAsync(cancellationToken);
                if (process.ExitCode == 0)
                {
                    successCount++;
                    _logger.LogInformation("注册表备份成功: {BackupFile}", backupFile);
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "注册表备份失败: {Key}", root);
            }
        }

        _logger.LogInformation("注册表备份完成: {Success}/{Total} 个根键", successCount, distinctRoots.Count);
    }

    /// <summary>
    /// 从完整键路径提取要备份的父键路径（保留到二级，避免备份整个 HKLM\SOFTWARE）
    /// </summary>
    private static string? GetRootKeyForBackup(string fullKeyPath)
    {
        // 取前三段作为备份根，例如 HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\SharedDlls
        // 备份 HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion
        var parts = fullKeyPath.Split('\\');
        if (parts.Length < 2) return null;
        // 取完整路径（整个子键），让 reg export 保留所有子项
        return fullKeyPath;
    }
}
