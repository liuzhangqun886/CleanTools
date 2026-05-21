using System.Diagnostics;
using System.Runtime.Versioning;
using System.Xml.Linq;
using CleanTools.Plugins.RogueSoftware.Detection;
using CleanTools.Plugins.RogueSoftware.Models;
using CleanTools.SDK.Models;
using Microsoft.Extensions.Logging;

namespace CleanTools.Plugins.RogueSoftware.Scanners;

/// <summary>
/// 计划任务扫描器
/// 使用 schtasks.exe 命令获取计划任务信息
/// </summary>
[SupportedOSPlatform("windows")]
public class ScheduledTaskScanner : ScannerBase
{
    private readonly SignatureVerifier _signatureVerifier;

    // 系统任务路径前缀（跳过）
    private static readonly string[] SystemTaskPaths =
    {
        "\\Microsoft\\", "\\MicrosoftEdge", "\\Mozilla\\",
        "\\Google\\", "\\Apple\\", "\\Adobe\\",
        "\\OneDrive", "\\Lenovo\\", "\\Dell\\", "\\HP\\", "\\ASUS\\",
        "\\NVIDIA\\", "\\AMD\\", "\\Intel\\",
        "\\Windows\\", "\\WPD\\", "\\User_Feed_Synchronization-"
    };

    public ScheduledTaskScanner(ILogger? logger = null) : base(logger)
    {
        _signatureVerifier = new SignatureVerifier(logger);
    }

    public override string Name => "计划任务扫描器";
    public override string Description => "扫描 Windows 计划任务";

    protected override async Task<List<RogueItem>> ScanCoreAsync(
        ScannerContext context,
        IProgress<ScanProgress>? progress,
        CancellationToken cancellationToken)
    {
        var items = new List<RogueItem>();

        ReportProgress(progress, "获取计划任务列表...", 10);

        // 使用 schtasks 命令获取所有计划任务（XML 格式）
        var tasksXml = await GetScheduledTasksXmlAsync(cancellationToken);
        if (string.IsNullOrEmpty(tasksXml))
        {
            Logger?.LogWarning("无法获取计划任务列表");
            return items;
        }

        ReportProgress(progress, "分析计划任务...", 30);

        // 解析 XML
        var tasks = ParseTasksXml(tasksXml);
        var total = tasks.Count;
        var current = 0;

        foreach (var task in tasks)
        {
            if (cancellationToken.IsCancellationRequested)
                break;

            current++;
            if (current % 20 == 0)
            {
                ReportProgress(progress, $"扫描计划任务 ({current}/{total})...", 30 + current * 60 / total);
            }

            try
            {
                // 跳过系统任务
                if (IsSystemTask(task.TaskPath))
                    continue;

                var executablePath = task.Command;
                if (string.IsNullOrEmpty(executablePath))
                    continue;

                // 提取实际的可执行文件路径
                executablePath = ExtractExecutablePath(executablePath);

                // 检查是否应该跳过
                if (context.ShouldSkip(executablePath) || context.ShouldSkip(task.Command))
                    continue;

                // 检查目录特征
                var matchedFolder = context.MatchesFolderPattern(executablePath) ||
                                   context.MatchesFolderPattern(task.Command);

                // 验证数字签名
                var signatureInfo = !string.IsNullOrEmpty(executablePath) && File.Exists(executablePath)
                    ? _signatureVerifier.Verify(executablePath)
                    : SignatureInfo.NoSignature;

                // 检查签名黑名单
                var matchedSignature = context.MatchesSignatureBlacklist(signatureInfo.SignerName);

                // 只有匹配规则的才返回
                if (!matchedFolder && !matchedSignature)
                    continue;

                // 计算风险评估
                var assessment = CalculateRisk(
                    matchedFolder,
                    matchedSignature,
                    signatureInfo.IsValid,
                    isRunning: task.Status == "Running");

                items.Add(new RogueItem
                {
                    Name = task.TaskName,
                    Path = executablePath ?? task.Command,
                    ItemType = RogueItemType.ScheduledTask,
                    Description = $"计划任务: {task.TaskPath} - {task.Status}",
                    Assessment = assessment,
                    TaskName = task.TaskPath,
                    Signer = signatureInfo.SignerName,
                    HasValidSignature = signatureInfo.IsValid,
                    Source = "ScheduledTaskScanner"
                });

                Logger?.LogDebug("检测到可疑计划任务: {Name}, 命令: {Command}",
                    task.TaskName, task.Command);
            }
            catch (Exception ex)
            {
                Logger?.LogDebug(ex, "检查计划任务失败: {Task}", task.TaskName);
            }
        }

        return items;
    }

    /// <summary>
    /// 使用 schtasks 命令获取计划任务列表（XML 格式）
    /// </summary>
    private async Task<string?> GetScheduledTasksXmlAsync(CancellationToken cancellationToken)
    {
        try
        {
            using var process = new Process
            {
                StartInfo = new ProcessStartInfo
                {
                    FileName = "schtasks.exe",
                    Arguments = "/query /xml ONE",
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true,
                    StandardOutputEncoding = System.Text.Encoding.Unicode
                }
            };

            process.Start();

            var output = await process.StandardOutput.ReadToEndAsync(cancellationToken);
            await process.WaitForExitAsync(cancellationToken);

            return output;
        }
        catch (Exception ex)
        {
            Logger?.LogWarning(ex, "执行 schtasks 命令失败");
            return null;
        }
    }

    /// <summary>
    /// 解析 schtasks XML 输出
    /// </summary>
    private List<ScheduledTaskInfo> ParseTasksXml(string xml)
    {
        var tasks = new List<ScheduledTaskInfo>();

        try
        {
            // schtasks /xml ONE 输出的是多个 XML 文档拼接在一起
            // 需要分割处理
            var xmlParts = xml.Split(new[] { "<?xml" }, StringSplitOptions.RemoveEmptyEntries);

            foreach (var part in xmlParts)
            {
                if (string.IsNullOrWhiteSpace(part))
                    continue;

                try
                {
                    var xmlDoc = "<?xml" + part;

                    // 跳过顶层的任务列表元素，只处理单个任务
                    if (xmlDoc.Contains("<Tasks"))
                        continue;

                    var doc = XDocument.Parse(xmlDoc);
                    var task = ParseSingleTask(doc);
                    if (task != null)
                    {
                        tasks.Add(task);
                    }
                }
                catch
                {
                    // 解析单个任务失败，继续处理下一个
                }
            }
        }
        catch (Exception ex)
        {
            Logger?.LogDebug(ex, "解析计划任务 XML 失败");
        }

        // 如果 XML 解析失败，尝试使用 CSV 格式
        if (tasks.Count == 0)
        {
            tasks = GetTasksViaCsv();
        }

        return tasks;
    }

    /// <summary>
    /// 解析单个任务的 XML
    /// </summary>
    private ScheduledTaskInfo? ParseSingleTask(XDocument doc)
    {
        try
        {
            var root = doc.Root;
            if (root == null)
                return null;

            var ns = root.GetDefaultNamespace();

            // 获取任务路径
            var uri = root.Attribute("uri")?.Value ?? root.Element(ns + "URI")?.Value;
            if (string.IsNullOrEmpty(uri))
            {
                // 尝试从 RegistrationInfo 获取
                uri = root.Element(ns + "RegistrationInfo")?.Element(ns + "URI")?.Value;
            }

            // 获取执行命令
            var actions = root.Element(ns + "Actions");
            var execAction = actions?.Element(ns + "Exec");
            var command = execAction?.Element(ns + "Command")?.Value;
            var arguments = execAction?.Element(ns + "Arguments")?.Value;

            if (string.IsNullOrEmpty(command))
                return null;

            // 组合命令和参数
            var fullCommand = string.IsNullOrEmpty(arguments) ? command : $"{command} {arguments}";

            return new ScheduledTaskInfo
            {
                TaskPath = uri ?? "",
                TaskName = Path.GetFileName(uri ?? ""),
                Command = fullCommand,
                Status = "Ready"
            };
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// 使用 CSV 格式获取任务列表（备用方法）
    /// </summary>
    private List<ScheduledTaskInfo> GetTasksViaCsv()
    {
        var tasks = new List<ScheduledTaskInfo>();

        try
        {
            using var process = new Process
            {
                StartInfo = new ProcessStartInfo
                {
                    FileName = "schtasks.exe",
                    Arguments = "/query /fo CSV /v",
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true
                }
            };

            process.Start();
            var output = process.StandardOutput.ReadToEnd();
            process.WaitForExit();

            var lines = output.Split('\n', StringSplitOptions.RemoveEmptyEntries);
            if (lines.Length <= 1)
                return tasks;

            // 解析 CSV 头
            var headers = ParseCsvLine(lines[0]);
            var taskNameIndex = Array.FindIndex(headers, h => h.Contains("TaskName"));
            var taskPathIndex = Array.FindIndex(headers, h => h.Contains("Task To Run"));
            var statusIndex = Array.FindIndex(headers, h => h.Contains("Status"));

            if (taskNameIndex < 0 || taskPathIndex < 0)
                return tasks;

            // 解析数据行
            for (int i = 1; i < lines.Length; i++)
            {
                try
                {
                    var values = ParseCsvLine(lines[i]);
                    if (values.Length <= Math.Max(taskNameIndex, taskPathIndex))
                        continue;

                    var taskName = values[taskNameIndex];
                    var command = taskPathIndex < values.Length ? values[taskPathIndex] : "";
                    var status = statusIndex >= 0 && statusIndex < values.Length ? values[statusIndex] : "";

                    if (!string.IsNullOrEmpty(taskName) && !string.IsNullOrEmpty(command))
                    {
                        tasks.Add(new ScheduledTaskInfo
                        {
                            TaskPath = taskName,
                            TaskName = Path.GetFileName(taskName),
                            Command = command,
                            Status = status
                        });
                    }
                }
                catch
                {
                    // 忽略解析错误
                }
            }
        }
        catch (Exception ex)
        {
            Logger?.LogDebug(ex, "使用 CSV 格式获取计划任务失败");
        }

        return tasks;
    }

    /// <summary>
    /// 解析 CSV 行
    /// </summary>
    private string[] ParseCsvLine(string line)
    {
        var values = new List<string>();
        var current = new System.Text.StringBuilder();
        var inQuotes = false;

        foreach (var c in line)
        {
            if (c == '"')
            {
                inQuotes = !inQuotes;
            }
            else if (c == ',' && !inQuotes)
            {
                values.Add(current.ToString().Trim());
                current.Clear();
            }
            else
            {
                current.Append(c);
            }
        }

        values.Add(current.ToString().Trim());
        return values.ToArray();
    }

    /// <summary>
    /// 检查是否为系统任务
    /// </summary>
    private bool IsSystemTask(string taskPath)
    {
        if (string.IsNullOrEmpty(taskPath))
            return false;

        foreach (var prefix in SystemTaskPaths)
        {
            if (taskPath.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) ||
                taskPath.Contains(prefix, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// 从命令行中提取可执行文件路径
    /// </summary>
    private string? ExtractExecutablePath(string command)
    {
        if (string.IsNullOrEmpty(command))
            return null;

        var cmd = command.Trim();

        // 处理带引号的路径
        if (cmd.StartsWith('"'))
        {
            var endQuote = cmd.IndexOf('"', 1);
            if (endQuote > 1)
            {
                return cmd.Substring(1, endQuote - 1);
            }
        }

        // 处理不带引号的路径
        var spaceIndex = cmd.IndexOf(' ');
        if (spaceIndex > 0)
        {
            var potentialPath = cmd.Substring(0, spaceIndex);
            if (File.Exists(potentialPath))
                return potentialPath;
        }

        // 展开环境变量
        var expanded = Environment.ExpandEnvironmentVariables(cmd);

        // 尝试找到 .exe 的位置
        var exeIndex = expanded.IndexOf(".exe", StringComparison.OrdinalIgnoreCase);
        if (exeIndex > 0)
        {
            var path = expanded.Substring(0, exeIndex + 4);
            // 去掉可能的引号
            path = path.Trim('"');
            return path;
        }

        return expanded;
    }

    /// <summary>
    /// 删除计划任务
    /// </summary>
    public static bool DeleteTask(string taskPath)
    {
        try
        {
            using var process = new Process
            {
                StartInfo = new ProcessStartInfo
                {
                    FileName = "schtasks.exe",
                    Arguments = $"/delete /tn \"{taskPath}\" /f",
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true
                }
            };

            process.Start();
            process.WaitForExit(10000);
            return process.ExitCode == 0;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// 禁用计划任务
    /// </summary>
    public static bool DisableTask(string taskPath)
    {
        try
        {
            using var process = new Process
            {
                StartInfo = new ProcessStartInfo
                {
                    FileName = "schtasks.exe",
                    Arguments = $"/change /tn \"{taskPath}\" /disable",
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true
                }
            };

            process.Start();
            process.WaitForExit(10000);
            return process.ExitCode == 0;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// 计划任务信息
    /// </summary>
    private class ScheduledTaskInfo
    {
        public string TaskPath { get; set; } = string.Empty;
        public string TaskName { get; set; } = string.Empty;
        public string Command { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
    }
}
