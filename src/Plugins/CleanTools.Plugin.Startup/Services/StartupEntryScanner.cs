using CleanTools.Plugins.Startup.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Win32;

namespace CleanTools.Plugins.Startup.Services;

/// <summary>
/// 开机启动项扫描器 — 扫描所有来源的无效启动项
/// </summary>
public class StartupEntryScanner
{
    private readonly ILogger<StartupEntryScanner> _logger;

    private const string RunKeyRelative = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string RunOnceKeyRelative = @"Software\Microsoft\Windows\CurrentVersion\RunOnce";

    public StartupEntryScanner(ILogger<StartupEntryScanner> logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// 扫描所有来源的无效启动项
    /// </summary>
    public async Task<List<StartupEntry>> ScanInvalidEntriesAsync(CancellationToken cancellationToken = default)
    {
        var results = new List<StartupEntry>();

        await Task.Run(() =>
        {
            // 注册表 Run 键 — 当前用户
            ScanRegistryKey(Registry.CurrentUser, RunKeyRelative,
                StartupEntrySource.RegistryCurrentUser, results, cancellationToken);

            // 注册表 Run 键 — 本地机器（64位）
            ScanRegistryKey(Registry.LocalMachine, RunKeyRelative,
                StartupEntrySource.RegistryLocalMachine, results, cancellationToken);

            // 注册表 RunOnce 键 — 当前用户
            ScanRegistryKey(Registry.CurrentUser, RunOnceKeyRelative,
                StartupEntrySource.RegistryCurrentUser, results, cancellationToken);

            // 注册表 RunOnce 键 — 本地机器
            ScanRegistryKey(Registry.LocalMachine, RunOnceKeyRelative,
                StartupEntrySource.RegistryLocalMachine, results, cancellationToken);

            // 启动文件夹 — 当前用户
            var userStartup = Environment.GetFolderPath(Environment.SpecialFolder.Startup);
            ScanStartupFolder(userStartup, StartupEntrySource.StartupFolderUser, results, cancellationToken);

            // 启动文件夹 — 所有用户
            var commonStartup = Environment.GetFolderPath(Environment.SpecialFolder.CommonStartup);
            ScanStartupFolder(commonStartup, StartupEntrySource.StartupFolderAllUsers, results, cancellationToken);

        }, cancellationToken);

        return results;
    }

    private void ScanRegistryKey(
        RegistryKey hive,
        string keyPath,
        StartupEntrySource source,
        List<StartupEntry> results,
        CancellationToken cancellationToken)
    {
        try
        {
            using var key = hive.OpenSubKey(keyPath, writable: false);
            if (key == null) return;

            foreach (var valueName in key.GetValueNames())
            {
                if (cancellationToken.IsCancellationRequested) break;
                if (string.IsNullOrWhiteSpace(valueName)) continue;

                var command = key.GetValue(valueName)?.ToString() ?? string.Empty;
                if (string.IsNullOrWhiteSpace(command)) continue;

                var exePath = ExtractExecutablePath(command);

                if (string.IsNullOrEmpty(exePath))
                {
                    // 命令行格式无法解析（如系统命令 msiexec/rundll32），跳过
                    continue;
                }

                if (!File.Exists(exePath))
                {
                    results.Add(new StartupEntry
                    {
                        Name = valueName,
                        Command = command,
                        ExecutablePath = exePath,
                        Source = source,
                        RegistryKeyPath = $"{hive.Name}\\{keyPath}",
                        Reason = InvalidReason.FileNotFound
                    });
                    _logger.LogDebug("无效启动项: {Name} -> {Path}", valueName, exePath);
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "扫描注册表键失败: {Hive}\\{Key}", hive.Name, keyPath);
        }
    }

    private void ScanStartupFolder(
        string folderPath,
        StartupEntrySource source,
        List<StartupEntry> results,
        CancellationToken cancellationToken)
    {
        if (!Directory.Exists(folderPath)) return;

        try
        {
            foreach (var lnkFile in Directory.EnumerateFiles(folderPath, "*.lnk"))
            {
                if (cancellationToken.IsCancellationRequested) break;

                var targetPath = ReadShortcutTarget(lnkFile);
                if (targetPath == null) continue; // 无法解析，跳过

                if (!string.IsNullOrEmpty(targetPath) &&
                    !File.Exists(targetPath) &&
                    !Directory.Exists(targetPath))
                {
                    results.Add(new StartupEntry
                    {
                        Name = Path.GetFileNameWithoutExtension(lnkFile),
                        Command = lnkFile,
                        ExecutablePath = targetPath,
                        Source = source,
                        ShortcutPath = lnkFile,
                        Reason = InvalidReason.ShortcutTargetNotFound
                    });
                    _logger.LogDebug("无效启动快捷方式: {File} -> {Target}", lnkFile, targetPath);
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "扫描启动文件夹失败: {Path}", folderPath);
        }
    }

    /// <summary>
    /// 从命令行字符串中提取可执行文件路径（去除参数）
    /// </summary>
    private static string ExtractExecutablePath(string command)
    {
        if (string.IsNullOrWhiteSpace(command)) return string.Empty;

        command = command.Trim();

        // 系统命令（参数复杂，无法简单解析可执行文件路径），跳过
        var skipPrefixes = new[] { "msiexec", "rundll32", "regsvr32", "cmd ", "wscript", "powershell" };
        foreach (var prefix in skipPrefixes)
        {
            if (command.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                return string.Empty;
        }

        // 带引号路径："C:\path\to\app.exe" args
        if (command.StartsWith("\""))
        {
            var endQuote = command.IndexOf('"', 1);
            if (endQuote > 1)
            {
                var path = Environment.ExpandEnvironmentVariables(command.Substring(1, endQuote - 1));
                return NormalizePath(path);
            }
        }

        // 无引号：取第一个空格前的部分
        var spaceIndex = command.IndexOf(' ');
        var rawPath = spaceIndex > 0 ? command.Substring(0, spaceIndex) : command;
        rawPath = Environment.ExpandEnvironmentVariables(rawPath);
        return NormalizePath(rawPath);
    }

    private static string NormalizePath(string path)
    {
        if (string.IsNullOrEmpty(path)) return string.Empty;
        if (!Path.HasExtension(path))
            path += ".exe";
        return path;
    }

    /// <summary>
    /// 读取 .lnk 快捷方式的目标路径（解析 Shell Link Binary File Format）
    /// 规范参考：[MS-SHLLINK] 2.1 ShellLinkHeader
    /// </summary>
    private string? ReadShortcutTarget(string lnkPath)
    {
        try
        {
            using var stream = new FileStream(lnkPath, FileMode.Open, FileAccess.Read, FileShare.Read);
            using var reader = new BinaryReader(stream);

            // 验证头部魔数 0x0000004C
            if (stream.Length < 76) return null;
            var magic = reader.ReadUInt32();
            if (magic != 0x0000004CU) return null;

            // 跳过 CLSID（16字节） + LinkFlags（4） + FileAttributes（4）
            stream.Seek(4 + 16, SeekOrigin.Begin);
            var linkFlags = reader.ReadUInt32();

            // 检查 HasLinkTargetIDList 标志（bit 0）
            bool hasIDList = (linkFlags & 0x01) != 0;
            // 检查 HasLinkInfo 标志（bit 1）
            bool hasLinkInfo = (linkFlags & 0x02) != 0;
            // 检查 HasRelativePath 标志（bit 3）
            bool hasRelPath = (linkFlags & 0x08) != 0;
            // Unicode 字符串（bit 7）
            bool isUnicode = (linkFlags & 0x80) != 0;

            // 跳过剩余 Header（共 76 字节）
            stream.Seek(76, SeekOrigin.Begin);

            // 跳过 IDList
            if (hasIDList)
            {
                var idListSize = reader.ReadUInt16();
                stream.Seek(idListSize, SeekOrigin.Current);
            }

            // 读取 LinkInfo 段中的 LocalBasePath
            if (hasLinkInfo)
            {
                var linkInfoStart = stream.Position;
                var linkInfoSize = reader.ReadUInt32();
                var linkInfoHeaderSize = reader.ReadUInt32();
                /* LinkInfoFlags */ reader.ReadUInt32();
                /* VolumeIDOffset */ reader.ReadUInt32();
                var localBasePathOffset = reader.ReadUInt32();

                if (localBasePathOffset > 0)
                {
                    stream.Seek(linkInfoStart + localBasePathOffset, SeekOrigin.Begin);
                    var targetPath = ReadNullTerminatedString(reader);
                    if (!string.IsNullOrEmpty(targetPath))
                        return targetPath;
                }

                stream.Seek(linkInfoStart + linkInfoSize, SeekOrigin.Begin);
            }

            return null;
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "解析快捷方式失败: {Path}", lnkPath);
            return null;
        }
    }

    private static string ReadNullTerminatedString(BinaryReader reader)
    {
        var chars = new List<char>();
        while (reader.BaseStream.Position < reader.BaseStream.Length)
        {
            var b = reader.ReadByte();
            if (b == 0) break;
            chars.Add((char)b);
        }
        return new string(chars.ToArray());
    }
}
