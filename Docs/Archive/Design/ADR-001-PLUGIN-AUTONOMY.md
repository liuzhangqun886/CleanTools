# ADR-001: 插件完全自治架构

**状态**: 已采纳  
**日期**: 2024-12-04  
**决策者**: CleanTools 团队

---

## 背景

在早期设计中，UI层通过 `ScanOptions` 的 `IncludeTempFiles`、`IncludeBrowserCache` 等属性来控制插件的扫描行为。这导致了以下问题：

1. **耦合严重**: UI层需要知道每个插件的具体功能
2. **扩展困难**: 新增插件需要修改 `ScanOptions` 和 UI 代码
3. **职责混乱**: UI层承担了本应由插件决定的业务逻辑

### 问题示例

```csharp
// ❌ 错误的设计
public class ScanOptions
{
    public bool IncludeTempFiles { get; set; }       // 为 WindowsTemp 插件准备
    public bool IncludeBrowserCache { get; set; }    // 为 Chrome/Edge 插件准备
    public bool IncludeRecycleBin { get; set; }      // 为 RecycleBin 插件准备
    // 每个插件都要加一个属性？扩展性极差！
}

// UI层需要知道插件细节
var options = new ScanOptions 
{ 
    IncludeTempFiles = true,      // UI决定插件扫不扫临时文件？
    IncludeBrowserCache = false   // UI决定插件扫不扫浏览器缓存？
};
```

---

## 决策

**采用"插件完全自治"架构**

### 核心原则

1. **插件决定扫描什么** - 插件根据自己的业务逻辑决定扫描哪些内容
2. **插件决定如何分组** - 插件决定扫描结果的组织方式
3. **插件决定如何显示** - 插件提供展示名称、图标、描述
4. **UI只负责渲染** - UI层不做任何业务逻辑判断

### ScanOptions 职责定义

`ScanOptions` 只包含**通用的扫描参数**，不包含**插件特定的开关**。

#### ✅ 应该包含（通用参数）

```csharp
public class ScanOptions
{
    /// <summary>
    /// 扫描模式 - 影响所有插件的扫描深度
    /// </summary>
    public ScanMode ScanMode { get; set; } = ScanMode.Quick;
    
    /// <summary>
    /// 最小文件大小（字节）- 过滤太小的文件
    /// </summary>
    public long MinFileSize { get; set; } = 0;
    
    /// <summary>
    /// 最大文件大小（字节）- 过滤太大的文件
    /// </summary>
    public long MaxFileSize { get; set; } = long.MaxValue;
    
    /// <summary>
    /// 修改时间过滤 - 只扫描此时间之后修改的文件
    /// </summary>
    public DateTime? ModifiedAfter { get; set; }
    
    /// <summary>
    /// 修改时间过滤 - 只扫描此时间之前修改的文件
    /// </summary>
    public DateTime? ModifiedBefore { get; set; }
    
    /// <summary>
    /// 目录深度限制 - 防止递归过深
    /// </summary>
    public int MaxDepth { get; set; } = 10;
    
    /// <summary>
    /// 选中的插件ID列表 - 控制哪些插件参与扫描
    /// </summary>
    public List<string> SelectedModuleIds { get; set; } = new();
}
```

#### ❌ 不应该包含（插件特定开关）

```csharp
// ❌ 删除这些属性
public bool IncludeTempFiles { get; set; }       // 这是 WindowsTemp 插件的事
public bool IncludeBrowserCache { get; set; }    // 这是浏览器插件的事
public bool IncludeRecycleBin { get; set; }      // 这是 RecycleBin 插件的事
public bool IncludeLogFiles { get; set; }        // 这是 WindowsLogs 插件的事
public bool IncludeLargeFiles { get; set; }      // 这是 LargeFiles 插件的事
```

---

## 插件如何使用 ScanOptions

### 示例1：根据 ScanMode 调整扫描深度

```csharp
public class WindowsTempPlugin : ICleanerPlugin
{
    public async Task<PluginScanResult> ScanAsync(ScanOptions options, ...)
    {
        var groups = new List<ScanResultGroup>();
        
        // 插件根据 ScanMode 自己决定扫描什么
        if (options.ScanMode == ScanMode.Quick)
        {
            // 快速扫描：只扫描用户临时文件夹
            groups.Add(new ScanResultGroup
            {
                Name = "用户临时文件",
                Items = await ScanUserTempAsync()
            });
        }
        else // Deep 或 Custom
        {
            // 深度扫描：扫描系统和用户临时文件夹
            groups.Add(new ScanResultGroup
            {
                Name = "系统临时文件",
                Items = await ScanSystemTempAsync()
            });
            
            groups.Add(new ScanResultGroup
            {
                Name = "用户临时文件",
                Items = await ScanUserTempAsync()
            });
        }
        
        return new PluginScanResult
        {
            PluginId = Info.Id,
            DisplayName = Info.Name,
            Success = true,
            Groups = groups
        };
    }
}
```

### 示例2：使用文件大小过滤

```csharp
public class LargeFilesPlugin : ICleanerPlugin
{
    public async Task<PluginScanResult> ScanAsync(ScanOptions options, ...)
    {
        // 插件自己决定"大文件"的定义
        // 但会尊重用户在 ScanOptions 中设置的过滤条件
        
        long minSize = Math.Max(options.MinFileSize, 100 * 1024 * 1024); // 至少100MB
        
        var items = await FindLargeFilesAsync(minSize);
        
        // 应用 MaxFileSize 过滤
        if (options.MaxFileSize < long.MaxValue)
        {
            items = items.Where(i => i.Size <= options.MaxFileSize).ToList();
        }
        
        return new PluginScanResult
        {
            Groups = new List<ScanResultGroup>
            {
                new() { Name = "大文件", Items = items }
            }
        };
    }
}
```

---

## UI层如何处理扫描选项

### ✅ 正确的方式

```csharp
public class ScanViewModel
{
    // UI只管理通用参数
    private ScanMode _selectedScanMode = ScanMode.Quick;
    private long _minFileSize = 0;
    
    public async Task StartScanAsync()
    {
        // 构建通用扫描选项
        var options = new ScanOptions
        {
            ScanMode = _selectedScanMode,
            MinFileSize = _minFileSize,
            SelectedModuleIds = GetSelectedPluginIds() // 控制哪些插件参与扫描
        };
        
        // 获取启用的插件
        var plugins = _pluginManager.GetEnabledPlugins();
        
        // 扫描每个插件
        foreach (var plugin in plugins)
        {
            if (!options.SelectedModuleIds.Contains(plugin.Info.Id))
                continue; // 用户未选中此插件
            
            var result = await plugin.ScanAsync(options, progress, cancellationToken);
            
            // 直接显示插件返回的结果，不做任何加工
            ScanResults.Add(new PluginScanResultViewModel(result));
        }
    }
    
    private List<string> GetSelectedPluginIds()
    {
        // 从UI的复选框列表获取选中的插件ID
        return ModuleCategories
            .SelectMany(c => c.Modules)
            .Where(m => m.IsSelected)
            .Select(m => m.PluginId)
            .ToList();
    }
}
```

### ❌ 错误的方式

```csharp
// ❌ 不要这样做
public class ScanViewModel
{
    // ❌ UI层不应该知道插件的具体功能
    private bool _includeTempFiles = true;
    private bool _includeBrowserCache = true;
    
    var options = new ScanOptions
    {
        IncludeTempFiles = _includeTempFiles,        // ❌ 错误
        IncludeBrowserCache = _includeBrowserCache   // ❌ 错误
    };
}
```

---

## 如何控制插件是否参与扫描

### 方式1：启用/禁用插件（推荐）

```csharp
// 在插件管理页面
public class PluginManagementViewModel
{
    public void TogglePlugin(string pluginId, bool isEnabled)
    {
        _pluginManager.SetPluginEnabled(pluginId, isEnabled);
    }
}

// 扫描时只扫描启用的插件
var plugins = _pluginManager.GetEnabledPlugins();
```

**优点**：
- 简单直观
- 符合"插件自治"原则
- 用户在插件管理页面统一控制

### 方式2：扫描选项中选择插件

```csharp
// 在扫描页面
public class ScanViewModel
{
    // 显示所有启用的插件，让用户勾选
    public ObservableCollection<PluginCheckboxViewModel> AvailablePlugins { get; }
    
    var options = new ScanOptions
    {
        SelectedModuleIds = AvailablePlugins
            .Where(p => p.IsChecked)
            .Select(p => p.PluginId)
            .ToList()
    };
}
```

**优点**：
- 灵活性高
- 临时选择，不影响插件的启用/禁用状态

---

## 影响范围

### 需要修改的代码

1. **SDK层**
   - `ScanOptions.cs` - 删除 Include 属性
   
2. **UI层**
   - `ScanViewModel.cs` - 删除 Include 属性
   - `ScanPage.xaml` - 删除对应的UI控件（如果有）
   
3. **插件层**
   - `WindowsTempPlugin.cs` - 删除 `options.IncludeTempFiles` 检查
   - `RecycleBinPlugin.cs` - 删除 `options.IncludeRecycleBin` 检查
   - 其他插件类似

### 需要修改的文档

1. `Coding-Standards.md` - 更新 ScanOptions 示例
2. `UI-Design.md` - 更新扫描流程
3. `ScanPage-Design.md` - 更新BuildScanOptions方法
4. `Plugin-Development-Guide.md` - 更新插件开发指南

---

## 后果

### 正面影响

1. **架构清晰** - 职责分离明确
2. **扩展性强** - 新增插件无需修改 ScanOptions
3. **维护简单** - UI层代码大幅减少
4. **插件独立** - 插件可以独立开发和测试

### 负面影响

1. **灵活性降低** - 无法为单个插件设置特定参数
   - **缓解方案**: 插件可以提供自己的配置界面（通过 `GetConfigurationUI()`）

2. **用户控制粒度** - 用户只能启用/禁用整个插件
   - **缓解方案**: 通过扫描选项的 `SelectedModuleIds` 提供临时选择

---

## 示例对比

### 修改前

```csharp
// ScanOptions - 15个属性，每个插件一个
public class ScanOptions
{
    public bool IncludeTempFiles { get; set; }
    public bool IncludeBrowserCache { get; set; }
    public bool IncludeRecycleBin { get; set; }
    public bool IncludeLogFiles { get; set; }
    public bool IncludeLargeFiles { get; set; }
    public bool IncludeDuplicateFiles { get; set; }
    public bool IncludeDownloads { get; set; }
    // ... 更多插件，更多属性
}

// UI层 - 15个复选框
<CheckBox IsChecked="{Binding IncludeTempFiles}">临时文件</CheckBox>
<CheckBox IsChecked="{Binding IncludeBrowserCache}">浏览器缓存</CheckBox>
<CheckBox IsChecked="{Binding IncludeRecycleBin}">回收站</CheckBox>
// ... 更多复选框

// 插件 - 依赖UI层的参数
if (!options.IncludeTempFiles)
    return new PluginScanResult { Groups = new() };
```

### 修改后

```csharp
// ScanOptions - 6个通用参数，适用所有插件
public class ScanOptions
{
    public ScanMode ScanMode { get; set; }
    public long MinFileSize { get; set; }
    public long MaxFileSize { get; set; }
    public DateTime? ModifiedAfter { get; set; }
    public int MaxDepth { get; set; }
    public List<string> SelectedModuleIds { get; set; }
}

// UI层 - 只有通用选项
<ComboBox SelectedItem="{Binding SelectedScanMode}">
    <ComboBoxItem>快速扫描</ComboBoxItem>
    <ComboBoxItem>深度扫描</ComboBoxItem>
</ComboBox>

// 插件列表（在另一个区域）
<ItemsControl ItemsSource="{Binding AvailablePlugins}">
    <DataTemplate>
        <CheckBox IsChecked="{Binding IsSelected}">
            {Binding PluginName}
        </CheckBox>
    </DataTemplate>
</ItemsControl>

// 插件 - 完全自治
public async Task<PluginScanResult> ScanAsync(ScanOptions options, ...)
{
    // 根据 ScanMode 自己决定扫描深度
    if (options.ScanMode == ScanMode.Quick)
        return await QuickScanAsync();
    else
        return await DeepScanAsync();
}
```

---

## 遵循的设计原则

1. **单一职责原则 (SRP)** - `ScanOptions` 只负责通用参数，插件只负责自己的扫描逻辑
2. **开闭原则 (OCP)** - 新增插件不需要修改 `ScanOptions`
3. **依赖倒置原则 (DIP)** - UI层依赖抽象接口 `ICleanerPlugin`，不依赖具体插件
4. **最少知识原则** - UI层不需要知道插件的内部实现细节

---

## 相关决策

- ADR-002: 插件返回结构化结果 (PluginScanResult)
- ADR-003: UI层极简化原则

---

**状态**: 已采纳  
**生效日期**: 2024-12-04  
**审核者**: CleanTools 团队
