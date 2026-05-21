# 自定义目录清理 - 详细设计

> 版本: v1.0.0 | 最后更新: 2025-11-26

## 🎯 功能概述

自定义目录清理允许用户：
- 添加自定义清理规则
- 指定目录和文件模式
- 设置清理条件（大小、日期等）
- 保存和管理清理规则

---

## 🎨 界面设计

### 扫描页面中的自定义清理区域

```
┌─────────────────────────────────────────────────┐
│  扫描插件 (按分类启用/禁用)                     │
│  ┌─────────────────────────────────────────┐   │
│  │ ... (其他插件分类)                      │   │
│  │                                         │   │
│  │ 自定义清理 (2 个规则)                   │   │
│  │   ☑ 下载文件夹 (>30天)                  │   │
│  │   ☑ 项目临时文件 (*.tmp, *.log)         │   │
│  │                                         │   │
│  │   [+ 添加规则]  [管理规则]             │   │
│  └─────────────────────────────────────────┘   │
└─────────────────────────────────────────────────┘
```

### 添加/编辑自定义规则对话框

```
┌────────────────────────────────────────────────┐
│  添加自定义清理规则                 ─ □ ✕     │
├────────────────────────────────────────────────┤
│                                                │
│  规则名称                                      │
│  ┌──────────────────────────────────────────┐ │
│  │ 下载文件夹清理                           │ │
│  └──────────────────────────────────────────┘ │
│                                                │
│  目标目录                                      │
│  ┌──────────────────────────────────────────┐ │
│  │ C:\Users\Username\Downloads              │ │
│  └──────────────────────────────────────────┘ │
│  [浏览...]                                    │
│                                                │
│  清理条件                                      │
│  ┌──────────────────────────────────────────┐ │
│  │ 文件模式                                 │ │
│  │ ┌────────────────────────────────────┐   │ │
│  │ │ *.*                                │   │ │
│  │ └────────────────────────────────────┘   │ │
│  │ 多个模式用分号分隔，如: *.tmp;*.log      │ │
│  │                                          │ │
│  │ ☑ 包含子目录                             │ │
│  │                                          │ │
│  │ 时间条件                                 │ │
│  │ ○ 无限制                                 │ │
│  │ ● 修改时间超过 [30] 天                   │ │
│  │ ○ 创建时间超过 [  ] 天                   │ │
│  │                                          │ │
│  │ 大小条件                                 │ │
│  │ ○ 无限制                                 │ │
│  │ ○ 大于 [  ] MB                           │ │
│  │ ○ 小于 [  ] MB                           │ │
│  │                                          │ │
│  │ 排除条件                                 │ │
│  │ ┌────────────────────────────────────┐   │ │
│  │ │ *.exe;*.dll;*.sys                  │   │ │
│  │ └────────────────────────────────────┘   │ │
│  │ 排除的文件模式                           │ │
│  └──────────────────────────────────────────┘ │
│                                                │
│  安全选项                                      │
│  ┌──────────────────────────────────────────┐ │
│  │ ☑ 清理前需要确认                         │ │
│  │ ☑ 移到回收站（不直接删除）               │ │
│  │ ☐ 跳过只读文件                           │ │
│  │ ☐ 跳过隐藏文件                           │ │
│  └──────────────────────────────────────────┘ │
│                                                │
│  预览                                          │
│  ┌──────────────────────────────────────────┐ │
│  │ 将扫描: C:\Users\Username\Downloads      │ │
│  │ 文件模式: *.*                            │ │
│  │ 排除: *.exe, *.dll, *.sys                │ │
│  │ 条件: 修改时间 > 30 天                   │ │
│  │                                          │ │
│  │ [测试规则] - 预览将被清理的文件          │ │
│  └──────────────────────────────────────────┘ │
│                                                │
│  ┌──────────────────────────────────────────┐ │
│  │        [保存]  [取消]                    │ │
│  └──────────────────────────────────────────┘ │
│                                                │
└────────────────────────────────────────────────┘
```

### 管理自定义规则对话框

```
┌────────────────────────────────────────────────┐
│  管理自定义清理规则                 ─ □ ✕     │
├────────────────────────────────────────────────┤
│                                                │
│  ┌──────────────────────────────────────────┐ │
│  │ 规则列表                                 │ │
│  │                                          │ │
│  │ ☑ 下载文件夹清理                         │ │
│  │   目录: C:\Users\...\Downloads           │ │
│  │   条件: 修改时间 > 30 天                 │ │
│  │   [编辑] [删除] [测试]                   │ │
│  │                                          │ │
│  │ ☑ 项目临时文件                           │ │
│  │   目录: D:\Projects                      │ │
│  │   模式: *.tmp, *.log                     │ │
│  │   [编辑] [删除] [测试]                   │ │
│  │                                          │ │
│  │ ☐ 旧日志清理                             │ │
│  │   目录: C:\Logs                          │ │
│  │   条件: 修改时间 > 90 天                 │ │
│  │   [编辑] [删除] [测试]                   │ │
│  │                                          │ │
│  └──────────────────────────────────────────┘ │
│                                                │
│  [+ 新建规则]  [导入规则]  [导出规则]         │
│                                                │
│  ┌──────────────────────────────────────────┐ │
│  │              [关闭]                      │ │
│  └──────────────────────────────────────────┘ │
│                                                │
└────────────────────────────────────────────────┘
```

---

## 💻 数据模型

### CustomCleanRule.cs

```csharp
namespace CleanTools.SDK.Models;

/// <summary>
/// 自定义清理规则
/// </summary>
public class CustomCleanRule
{
    /// <summary>
    /// 规则 ID
    /// </summary>
    public string Id { get; set; } = Guid.NewGuid().ToString();

    /// <summary>
    /// 规则名称
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// 目标目录
    /// </summary>
    public string TargetDirectory { get; set; } = string.Empty;

    /// <summary>
    /// 文件模式（支持通配符）
    /// </summary>
    public List<string> FilePatterns { get; set; } = new() { "*.*" };

    /// <summary>
    /// 是否包含子目录
    /// </summary>
    public bool IncludeSubdirectories { get; set; } = true;

    /// <summary>
    /// 时间条件
    /// </summary>
    public TimeCondition? TimeCondition { get; set; }

    /// <summary>
    /// 大小条件
    /// </summary>
    public SizeCondition? SizeCondition { get; set; }

    /// <summary>
    /// 排除模式
    /// </summary>
    public List<string> ExcludePatterns { get; set; } = new();

    /// <summary>
    /// 是否启用
    /// </summary>
    public bool IsEnabled { get; set; } = true;

    /// <summary>
    /// 清理前需要确认
    /// </summary>
    public bool RequireConfirmation { get; set; } = true;

    /// <summary>
    /// 移到回收站
    /// </summary>
    public bool MoveToRecycleBin { get; set; } = true;

    /// <summary>
    /// 跳过只读文件
    /// </summary>
    public bool SkipReadOnly { get; set; } = false;

    /// <summary>
    /// 跳过隐藏文件
    /// </summary>
    public bool SkipHidden { get; set; } = false;

    /// <summary>
    /// 创建时间
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    /// <summary>
    /// 最后修改时间
    /// </summary>
    public DateTime UpdatedAt { get; set; } = DateTime.Now;
}

/// <summary>
/// 时间条件
/// </summary>
public class TimeCondition
{
    /// <summary>
    /// 条件类型
    /// </summary>
    public TimeConditionType Type { get; set; }

    /// <summary>
    /// 天数
    /// </summary>
    public int Days { get; set; }
}

public enum TimeConditionType
{
    None,               // 无限制
    ModifiedOlderThan,  // 修改时间超过
    CreatedOlderThan    // 创建时间超过
}

/// <summary>
/// 大小条件
/// </summary>
public class SizeCondition
{
    /// <summary>
    /// 条件类型
    /// </summary>
    public SizeConditionType Type { get; set; }

    /// <summary>
    /// 大小（字节）
    /// </summary>
    public long Size { get; set; }
}

public enum SizeConditionType
{
    None,           // 无限制
    LargerThan,     // 大于
    SmallerThan     // 小于
}
```

---

## 💻 插件实现

### CustomDirectoryPlugin.cs

```csharp
using CleanTools.SDK;
using CleanTools.SDK.Abstractions;
using CleanTools.SDK.Models;
using Microsoft.Extensions.Logging;

namespace CleanTools.Plugins.Custom;

/// <summary>
/// 自定义目录清理插件
/// </summary>
[CleanerPlugin(
    Id = "custom-directory",
    Name = "自定义清理",
    Description = "根据用户自定义规则清理文件和目录",
    Author = "CleanTools Team",
    Version = "1.0.0",
    Category = "软件清理")]
public class CustomDirectoryPlugin : BaseCleanerPlugin
{
    private readonly IFileService _fileService;
    private readonly ILogger<CustomDirectoryPlugin> _logger;
    private List<CustomCleanRule> _rules = new();

    public CustomDirectoryPlugin(
        IPluginContext context,
        IFileService fileService,
        ILogger<CustomDirectoryPlugin> logger)
        : base(context)
    {
        _fileService = fileService;
        _logger = logger;
        LoadRules();
    }

    public override async Task<ScanResult> ScanAsync(
        ScanOptions options,
        IProgress<ScanProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        var items = new List<CleanItem>();
        var enabledRules = _rules.Where(r => r.IsEnabled);

        foreach (var rule in enabledRules)
        {
            if (cancellationToken.IsCancellationRequested)
                break;

            progress?.Report(new ScanProgress
            {
                Status = $"扫描自定义规则: {rule.Name}",
                CurrentPath = rule.TargetDirectory
            });

            var ruleItems = await ScanRuleAsync(rule, cancellationToken);
            items.AddRange(ruleItems);
        }

        return new ScanResult
        {
            Items = items,
            TotalSize = items.Sum(i => i.Size)
        };
    }

    private async Task<List<CleanItem>> ScanRuleAsync(
        CustomCleanRule rule,
        CancellationToken cancellationToken)
    {
        var items = new List<CleanItem>();

        try
        {
            if (!Directory.Exists(rule.TargetDirectory))
            {
                _logger.LogWarning("目录不存在: {Directory}", rule.TargetDirectory);
                return items;
            }

            var searchOption = rule.IncludeSubdirectories
                ? SearchOption.AllDirectories
                : SearchOption.TopDirectoryOnly;

            // 遍历所有文件模式
            foreach (var pattern in rule.FilePatterns)
            {
                var files = Directory.GetFiles(
                    rule.TargetDirectory,
                    pattern,
                    searchOption);

                foreach (var file in files)
                {
                    if (cancellationToken.IsCancellationRequested)
                        break;

                    // 检查是否匹配条件
                    if (!MatchesConditions(file, rule))
                        continue;

                    // 检查是否在排除列表中
                    if (IsExcluded(file, rule.ExcludePatterns))
                        continue;

                    var fileInfo = new FileInfo(file);

                    items.Add(new CleanItem
                    {
                        Path = file,
                        Size = fileInfo.Length,
                        Type = CleanItemType.File,
                        Category = $"自定义: {rule.Name}",
                        Description = $"匹配规则: {rule.Name}",
                        Risk = RiskLevel.Low,
                        LastModified = fileInfo.LastWriteTime
                    });
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "扫描规则失败: {Rule}", rule.Name);
        }

        return items;
    }

    private bool MatchesConditions(string filePath, CustomCleanRule rule)
    {
        try
        {
            var fileInfo = new FileInfo(filePath);

            // 检查只读/隐藏
            if (rule.SkipReadOnly && fileInfo.IsReadOnly)
                return false;

            if (rule.SkipHidden && (fileInfo.Attributes & FileAttributes.Hidden) != 0)
                return false;

            // 检查时间条件
            if (rule.TimeCondition != null)
            {
                var age = DateTime.Now - (rule.TimeCondition.Type == TimeConditionType.ModifiedOlderThan
                    ? fileInfo.LastWriteTime
                    : fileInfo.CreationTime);

                if (age.TotalDays < rule.TimeCondition.Days)
                    return false;
            }

            // 检查大小条件
            if (rule.SizeCondition != null)
            {
                switch (rule.SizeCondition.Type)
                {
                    case SizeConditionType.LargerThan:
                        if (fileInfo.Length <= rule.SizeCondition.Size)
                            return false;
                        break;

                    case SizeConditionType.SmallerThan:
                        if (fileInfo.Length >= rule.SizeCondition.Size)
                            return false;
                        break;
                }
            }

            return true;
        }
        catch
        {
            return false;
        }
    }

    private bool IsExcluded(string filePath, List<string> excludePatterns)
    {
        if (excludePatterns == null || !excludePatterns.Any())
            return false;

        var fileName = Path.GetFileName(filePath);

        foreach (var pattern in excludePatterns)
        {
            if (MatchesPattern(fileName, pattern))
                return true;
        }

        return false;
    }

    private bool MatchesPattern(string fileName, string pattern)
    {
        // 简单的通配符匹配
        var regex = "^" + Regex.Escape(pattern)
            .Replace("\\*", ".*")
            .Replace("\\?", ".") + "$";

        return Regex.IsMatch(fileName, regex, RegexOptions.IgnoreCase);
    }

    public override async Task<CleanResult> CleanAsync(
        IEnumerable<CleanItem> items,
        CleanOptions options,
        IProgress<CleanProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        // 使用 FileService 执行清理
        return await _fileService.DeleteFilesAsync(
            items,
            options,
            progress,
            cancellationToken);
    }

    /// <summary>
    /// 加载规则
    /// </summary>
    private void LoadRules()
    {
        try
        {
            var rulesFile = Path.Combine(Context.GetPluginDataDirectory(), "rules.json");

            if (File.Exists(rulesFile))
            {
                var json = File.ReadAllText(rulesFile);
                _rules = JsonSerializer.Deserialize<List<CustomCleanRule>>(json) ?? new();
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "加载自定义规则失败");
            _rules = new();
        }
    }

    /// <summary>
    /// 保存规则
    /// </summary>
    public void SaveRules()
    {
        try
        {
            var rulesFile = Path.Combine(Context.GetPluginDataDirectory(), "rules.json");
            var json = JsonSerializer.Serialize(_rules, new JsonSerializerOptions
            {
                WriteIndented = true
            });

            File.WriteAllText(rulesFile, json);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "保存自定义规则失败");
        }
    }

    /// <summary>
    /// 添加规则
    /// </summary>
    public void AddRule(CustomCleanRule rule)
    {
        _rules.Add(rule);
        SaveRules();
    }

    /// <summary>
    /// 更新规则
    /// </summary>
    public void UpdateRule(CustomCleanRule rule)
    {
        var existing = _rules.FirstOrDefault(r => r.Id == rule.Id);
        if (existing != null)
        {
            _rules.Remove(existing);
            _rules.Add(rule);
            SaveRules();
        }
    }

    /// <summary>
    /// 删除规则
    /// </summary>
    public void DeleteRule(string ruleId)
    {
        _rules.RemoveAll(r => r.Id == ruleId);
        SaveRules();
    }

    /// <summary>
    /// 获取所有规则
    /// </summary>
    public List<CustomCleanRule> GetRules() => _rules;
}
```

---

## 💻 ViewModel 实现

### CustomRuleViewModel.cs

```csharp
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CleanTools.UI.ViewModels;

[ObservableObject]
public partial class CustomRuleViewModel
{
    private readonly CustomDirectoryPlugin _plugin;
    private readonly IDialogService _dialogService;

    [ObservableProperty]
    private string _name = string.Empty;

    [ObservableProperty]
    private string _targetDirectory = string.Empty;

    [ObservableProperty]
    private string _filePatternsText = "*.*";

    [ObservableProperty]
    private bool _includeSubdirectories = true;

    [ObservableProperty]
    private TimeConditionType _timeConditionType = TimeConditionType.None;

    [ObservableProperty]
    private int _timeDays = 30;

    [ObservableProperty]
    private SizeConditionType _sizeConditionType = SizeConditionType.None;

    [ObservableProperty]
    private long _sizeMB = 0;

    [ObservableProperty]
    private string _excludePatternsText = string.Empty;

    [ObservableProperty]
    private bool _requireConfirmation = true;

    [ObservableProperty]
    private bool _moveToRecycleBin = true;

    [ObservableProperty]
    private bool _skipReadOnly = false;

    [ObservableProperty]
    private bool _skipHidden = false;

    public CustomRuleViewModel(
        CustomDirectoryPlugin plugin,
        IDialogService dialogService)
    {
        _plugin = plugin;
        _dialogService = dialogService;
    }

    [RelayCommand]
    private void BrowseDirectory()
    {
        var dialog = new Ookii.Dialogs.Wpf.VistaFolderBrowserDialog();
        
        if (dialog.ShowDialog() == true)
        {
            TargetDirectory = dialog.SelectedPath;
        }
    }

    [RelayCommand]
    private async Task TestRuleAsync()
    {
        var rule = BuildRule();
        
        // 测试规则，显示预览
        var items = await _plugin.ScanRuleAsync(rule, CancellationToken.None);
        
        await _dialogService.ShowMessageAsync(
            "测试结果",
            $"找到 {items.Count} 个文件\n" +
            $"总大小: {SizeHelper.FormatBytes(items.Sum(i => i.Size))}");
    }

    [RelayCommand]
    private void Save()
    {
        var rule = BuildRule();
        _plugin.AddRule(rule);
        
        // 关闭对话框
        RequestClose?.Invoke();
    }

    private CustomCleanRule BuildRule()
    {
        return new CustomCleanRule
        {
            Name = Name,
            TargetDirectory = TargetDirectory,
            FilePatterns = FilePatternsText.Split(';', StringSplitOptions.RemoveEmptyEntries).ToList(),
            IncludeSubdirectories = IncludeSubdirectories,
            TimeCondition = TimeConditionType != TimeConditionType.None
                ? new TimeCondition { Type = TimeConditionType, Days = TimeDays }
                : null,
            SizeCondition = SizeConditionType != SizeConditionType.None
                ? new SizeCondition { Type = SizeConditionType, Size = SizeMB * 1024 * 1024 }
                : null,
            ExcludePatterns = ExcludePatternsText.Split(';', StringSplitOptions.RemoveEmptyEntries).ToList(),
            RequireConfirmation = RequireConfirmation,
            MoveToRecycleBin = MoveToRecycleBin,
            SkipReadOnly = SkipReadOnly,
            SkipHidden = SkipHidden
        };
    }

    public event Action? RequestClose;
}
```

---

## ✅ 功能特性

### 1. 灵活的规则配置
- ✅ 支持通配符文件模式
- ✅ 时间条件（修改/创建时间）
- ✅ 大小条件（大于/小于）
- ✅ 排除模式

### 2. 安全保护
- ✅ 清理前确认
- ✅ 移到回收站
- ✅ 跳过只读/隐藏文件
- ✅ 路径安全检查

### 3. 规则管理
- ✅ 添加/编辑/删除规则
- ✅ 启用/禁用规则
- ✅ 导入/导出规则
- ✅ 测试规则预览

### 4. 持久化存储
- ✅ 规则保存为 JSON
- ✅ 自动加载规则
- ✅ 支持规则导入导出

---

**最后更新**: 2025-11-26
