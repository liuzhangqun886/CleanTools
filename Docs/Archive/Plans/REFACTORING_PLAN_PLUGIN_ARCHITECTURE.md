# CleanTools 插件架构重构计划

> **目标**：将插件系统升级为完全自治的架构，插件控制扫描结果的组织和展示

**创建时间**：2024-12-04  
**状态**：进行中  
**优先级**：P0（核心架构）

---

## 📋 目录

1. [重构目标](#重构目标)
2. [架构对比](#架构对比)
3. [数据库改造](#数据库改造)
4. [插件目录重组](#插件目录重组)
5. [SDK接口重构](#sdk接口重构)
6. [UI层简化](#ui层简化)
7. [实施步骤](#实施步骤)
8. [测试验证](#测试验证)

---

## 🎯 重构目标

### 核心理念

**插件完全自治**：
- ✅ 插件决定扫描什么
- ✅ 插件决定如何分组
- ✅ 插件决定如何显示
- ✅ 插件决定默认选中什么

**UI层极简**：
- ✅ UI只负责渲染
- ✅ 不做业务逻辑
- ✅ 不做数据加工
- ✅ 插件即插即用

### 预期收益

1. **开发效率提升 10倍**
   - 开发新插件无需修改UI代码
   - 插件独立开发、独立测试

2. **用户体验一致**
   - 所有插件统一展示方式
   - 配置集中管理

3. **架构清晰**
   - 职责分离
   - 易于维护

---

## 🔄 架构对比

### 当前架构（问题）

```
❌ 现在：
┌─────────────────────────────────────────────────────────────┐
│ 插件系统                                                    │
│ ├─ 钉钉插件 → ScanAsync() → CleanItem[]                    │
│ └─ QQ插件   → ScanAsync() → CleanItem[]                    │
└─────────────────────────────────────────────────────────────┘
                    ↓
┌─────────────────────────────────────────────────────────────┐
│ UI层（ScanViewModel）                                       │
│ - 收集所有插件的扫描结果                                    │
│ - 统一分组、排序、显示                   ← 问题：UI负责！  │
│ - 创建 ScanResultGroup                                      │
└─────────────────────────────────────────────────────────────┘
                    ↓
┌─────────────────────────────────────────────────────────────┐
│ 扫描结果页面                                                │
│ ├─ 系统清理 (500MB)                      ← 谁决定的分组？  │
│ │  ├─ 回收站 (200MB)                                       │
│ │  └─ 临时文件 (300MB)                                     │
│ └─ 钉钉 (1GB)                            ← 谁决定的显示？  │
│    ├─ 缓存 (800MB)                                         │
│    └─ 日志 (200MB)                                         │
└─────────────────────────────────────────────────────────────┘
```

**问题**：
- 插件只返回 `CleanItem[]`，无法控制展示
- UI层负责分组逻辑，耦合严重
- 新增插件需要修改UI代码

---

### 目标架构（正确）

```
✅ 应该：
┌─────────────────────────────────────────────────────────────┐
│ 钉钉插件                                                    │
│ └─ ScanAsync() → PluginScanResult {                        │
│      DisplayName: "钉钉",                                  │
│      Icon: "dingtalk.png",                                 │
│      TotalSize: 1GB,                                       │
│      Groups: [                            ← 插件决定分组！  │
│        { Name: "缓存文件", Items: [...] },                 │
│        { Name: "日志文件", Items: [...] }                  │
│      ]                                                     │
│    }                                                       │
└─────────────────────────────────────────────────────────────┘
                    ↓
┌─────────────────────────────────────────────────────────────┐
│ UI层（只负责渲染）                                          │
│ - 接收插件返回的结构化结果                                  │
│ - 直接显示，不做任何加工              ← UI只负责显示！    │
└─────────────────────────────────────────────────────────────┘
                    ↓
┌─────────────────────────────────────────────────────────────┐
│ 扫描结果页面                                                │
│ ├─ 钉钉 (1GB) 🔽                         ← 插件提供的名称  │
│ │  ├─ 缓存文件 (800MB) ☑               ← 插件提供的分组  │
│ │  └─ 日志文件 (200MB) ☑                                  │
│ └─ QQ (2GB) 🔽                                              │
│    ├─ 聊天记录缓存 (1.5GB) ☑                               │
│    └─ 图片缓存 (500MB) ☑                                   │
└─────────────────────────────────────────────────────────────┘
```

**优势**：
- 插件完全控制展示
- UI层极简，只负责渲染
- 新增插件零UI改动

---

## 💾 数据库改造

### 第一步：创建核心表

#### 1. PluginRegistry（插件注册表）⭐ 最重要

```sql
CREATE TABLE PluginRegistry (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    PluginId VARCHAR(200) NOT NULL UNIQUE,        -- com.cleantools.official.chrome
    PluginName VARCHAR(200) NOT NULL,             -- Chrome浏览器清理
    PluginType VARCHAR(50) NOT NULL,              -- Official / ThirdParty
    Version VARCHAR(50) NOT NULL,                 -- 1.0.0
    Author VARCHAR(200),                          -- CleanTools Team
    Description TEXT,                             -- 插件描述
    InstallPath VARCHAR(500) NOT NULL,            -- 插件安装路径
    IsEnabled BOOLEAN DEFAULT 1,                  -- 是否启用
    IsOfficial BOOLEAN DEFAULT 0,                 -- 是否官方插件
    InstallDate DATETIME DEFAULT CURRENT_TIMESTAMP,
    LastUpdateDate DATETIME,
    LastScanDate DATETIME,                        -- 最后扫描时间
    ScanCount INTEGER DEFAULT 0,                  -- 扫描次数
    CleanCount INTEGER DEFAULT 0,                 -- 清理次数
    TotalItemsCleaned INTEGER DEFAULT 0,          -- 总清理项数
    TotalSpaceFreed INTEGER DEFAULT 0,            -- 总释放空间（字节）
    ConfigJson TEXT,                              -- 插件配置（JSON）
    Metadata TEXT,                                -- 插件元数据（JSON）
    CreatedAt DATETIME DEFAULT CURRENT_TIMESTAMP,
    UpdatedAt DATETIME DEFAULT CURRENT_TIMESTAMP
);

CREATE INDEX idx_plugin_type ON PluginRegistry(PluginType);
CREATE INDEX idx_plugin_enabled ON PluginRegistry(IsEnabled);
CREATE INDEX idx_plugin_official ON PluginRegistry(IsOfficial);
```

#### 2. PluginConfigurations（插件配置）

```sql
CREATE TABLE PluginConfigurations (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    PluginId VARCHAR(200) NOT NULL,               -- 关联 PluginRegistry.PluginId
    ConfigKey VARCHAR(200) NOT NULL,              -- 配置键（如：cleanCache）
    ConfigValue TEXT,                             -- 配置值
    ConfigType VARCHAR(50),                       -- Boolean/String/Integer/Json
    DisplayName VARCHAR(200),                     -- 显示名称
    Description TEXT,                             -- 配置说明
    DefaultValue TEXT,                            -- 默认值
    IsUserModified BOOLEAN DEFAULT 0,             -- 用户是否修改过
    CreatedAt DATETIME DEFAULT CURRENT_TIMESTAMP,
    UpdatedAt DATETIME DEFAULT CURRENT_TIMESTAMP,
    UNIQUE(PluginId, ConfigKey)
);

CREATE INDEX idx_plugin_config ON PluginConfigurations(PluginId);
```

#### 3. ScanHistory（扫描历史）

```sql
CREATE TABLE ScanHistory (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    ScanId VARCHAR(50) NOT NULL UNIQUE,           -- 扫描唯一ID（GUID）
    ScanDate DATETIME DEFAULT CURRENT_TIMESTAMP,  -- 扫描时间
    ScanDuration INTEGER,                         -- 扫描耗时（秒）
    TotalItemsFound INTEGER DEFAULT 0,            -- 发现的项数
    TotalSizeFound INTEGER DEFAULT 0,             -- 发现的总大小（字节）
    PluginCount INTEGER DEFAULT 0,                -- 参与扫描的插件数
    ScanType VARCHAR(50),                         -- Quick/Deep/Custom
    ScanStatus VARCHAR(50),                       -- Completed/Cancelled/Failed
    ErrorMessage TEXT,                            -- 错误信息
    ResultJson TEXT,                              -- 扫描结果摘要（JSON）
    CreatedAt DATETIME DEFAULT CURRENT_TIMESTAMP
);

CREATE INDEX idx_scan_date ON ScanHistory(ScanDate);
CREATE INDEX idx_scan_status ON ScanHistory(ScanStatus);
```

#### 4. CleanHistory（清理历史）

```sql
CREATE TABLE CleanHistory (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    CleanId VARCHAR(50) NOT NULL UNIQUE,          -- 清理唯一ID（GUID）
    ScanId VARCHAR(50),                           -- 关联的扫描ID（可选）
    CleanDate DATETIME DEFAULT CURRENT_TIMESTAMP, -- 清理时间
    CleanDuration INTEGER,                        -- 清理耗时（秒）
    TotalItemsCleaned INTEGER DEFAULT 0,          -- 清理的项数
    TotalSpaceFreed INTEGER DEFAULT 0,            -- 释放的空间（字节）
    TotalItemsFailed INTEGER DEFAULT 0,           -- 失败的项数
    PluginCount INTEGER DEFAULT 0,                -- 参与清理的插件数
    CleanOptions TEXT,                            -- 清理选项（JSON）
    CleanStatus VARCHAR(50),                      -- Completed/Cancelled/Failed
    ErrorMessage TEXT,
    ResultJson TEXT,                              -- 清理结果摘要（JSON）
    CreatedAt DATETIME DEFAULT CURRENT_TIMESTAMP
);

CREATE INDEX idx_clean_date ON CleanHistory(CleanDate);
CREATE INDEX idx_clean_scan ON CleanHistory(ScanId);
```

---

## 📁 插件目录重组

### 目录结构

```
d:\Work\CleanTools\
├── plugins/
│   ├── Official/                         # 官方插件源代码
│   │   ├── OfficialChromeCleaner/
│   │   ├── OfficialEdgeCleaner/
│   │   ├── OfficialRecycleBinCleaner/
│   │   ├── OfficialTempFilesCleaner/
│   │   ├── OfficialThumbnailCleaner/
│   │   ├── OfficialDownloadsCleaner/
│   │   ├── OfficialLargeFilesCleaner/
│   │   ├── OfficialDuplicateFilesCleaner/
│   │   └── OfficialCustomDirectoryCleaner/
│   │
│   └── ThirdParty/                       # 第三方插件源代码
│       └── (未来扩展)
```

### plugin.json 格式

```json
{
  "id": "com.cleantools.official.chrome",
  "name": "Chrome浏览器清理",
  "version": "1.0.0",
  "author": "CleanTools Team",
  "description": "清理Chrome浏览器的缓存、Cookie、历史记录等",
  "category": "浏览器清理",
  "type": "Official",
  "icon": "chrome.png",
  "assembly": "OfficialChromeCleaner.dll",
  "mainClass": "CleanTools.Plugins.Official.ChromeCleanerPlugin",
  "minAppVersion": "1.0.0",
  "permissions": [
    "FileSystem.Read",
    "FileSystem.Delete"
  ]
}
```

---

## 🔧 SDK接口重构

### 新增模型类

#### PluginScanResult（插件扫描结果）

```csharp
namespace CleanTools.SDK.Models;

/// <summary>
/// 插件扫描结果 - 插件完全控制结果的组织方式
/// </summary>
public class PluginScanResult
{
    /// <summary>
    /// 插件ID
    /// </summary>
    public string PluginId { get; set; } = string.Empty;
    
    /// <summary>
    /// 显示名称（如："钉钉"、"QQ"、"Chrome浏览器"）
    /// </summary>
    public string DisplayName { get; set; } = string.Empty;
    
    /// <summary>
    /// 图标（可选）
    /// </summary>
    public string? Icon { get; set; }
    
    /// <summary>
    /// 总大小
    /// </summary>
    public long TotalSize { get; set; }
    
    /// <summary>
    /// 总项数
    /// </summary>
    public int TotalItems { get; set; }
    
    /// <summary>
    /// 分组列表 - 插件决定如何分组
    /// </summary>
    public List<ScanResultGroup> Groups { get; set; } = new();
    
    /// <summary>
    /// 是否成功
    /// </summary>
    public bool Success { get; set; }
    
    /// <summary>
    /// 错误消息
    /// </summary>
    public string? ErrorMessage { get; set; }
}
```

#### ScanResultGroup（扫描结果分组）

```csharp
namespace CleanTools.SDK.Models;

/// <summary>
/// 扫描结果分组 - 由插件定义
/// </summary>
public class ScanResultGroup
{
    /// <summary>
    /// 分组名称（如："缓存文件"、"日志文件"）
    /// </summary>
    public string Name { get; set; } = string.Empty;
    
    /// <summary>
    /// 分组描述
    /// </summary>
    public string? Description { get; set; }
    
    /// <summary>
    /// 该分组的项
    /// </summary>
    public List<CleanItem> Items { get; set; } = new();
    
    /// <summary>
    /// 该分组的总大小
    /// </summary>
    public long Size { get; set; }
    
    /// <summary>
    /// 默认是否选中
    /// </summary>
    public bool IsSelectedByDefault { get; set; } = true;
    
    /// <summary>
    /// 子分组（支持嵌套）
    /// </summary>
    public List<ScanResultGroup>? SubGroups { get; set; }
}
```

### 修改插件接口

```csharp
namespace CleanTools.SDK.Abstractions;

public interface ICleanerPlugin : IAsyncDisposable
{
    PluginInfo Info { get; }
    
    Task InitializeAsync(IPluginContext context);
    
    Task<bool> IsSupportedAsync();
    
    /// <summary>
    /// 扫描可清理项 - 返回结构化结果
    /// </summary>
    /// <param name="options">通用扫描选项（插件根据这些参数调整行为）</param>
    /// <param name="progress">进度报告</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>结构化的扫描结果，包含分组信息</returns>
    Task<PluginScanResult> ScanAsync(
        ScanOptions options,
        IProgress<ScanProgress>? progress = null,
        CancellationToken cancellationToken = default);
    
    /// <summary>
    /// 执行清理
    /// </summary>
    Task<CleanResult> CleanAsync(
        IEnumerable<CleanItem> items,
        CleanOptions options,
        IProgress<CleanProgress>? progress = null,
        CancellationToken cancellationToken = default);
    
    object? GetConfigurationUI();
}
```

### ScanOptions 定义

根据 **ADR-001: 插件完全自治** 架构决策，`ScanOptions` 只包含通用参数：

```csharp
namespace CleanTools.SDK.Models;

/// <summary>
/// 扫描选项 - 只包含通用参数，不包含插件特定开关
/// </summary>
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

/// <summary>
/// 扫描模式
/// </summary>
public enum ScanMode
{
    /// <summary>快速扫描 - 只扫描常用位置</summary>
    Quick,
    
    /// <summary>深度扫描 - 扫描所有可能位置</summary>
    Deep,
    
    /// <summary>自定义扫描 - 根据用户配置</summary>
    Custom
}
```

**关键点**：
- ❌ 不包含 `IncludeTempFiles`、`IncludeBrowserCache` 等插件特定开关
- ✅ 只包含所有插件都能理解的通用参数
- ✅ 插件根据 `ScanMode` 自己决定扫描深度
- ✅ 通过 `SelectedModuleIds` 控制哪些插件参与扫描

详见 `Docs/Architecture/ADR-001-PLUGIN-AUTONOMY.md`

---

## 🎨 UI层简化

### ScanViewModel 简化

```csharp
public async Task StartScanAsync()
{
    // 获取所有启用的插件
    var plugins = _pluginManager.GetAllPlugins()
        .Where(p => p.Info.IsEnabled)
        .ToList();
    
    // 清空结果
    ScanResults.Clear();
    
    // 扫描每个插件
    foreach (var plugin in plugins)
    {
        try
        {
            // 插件返回结构化结果
            var result = await plugin.ScanAsync(options, progress, cancellationToken);
            
            if (result.Success)
            {
                // 直接添加到UI，不做任何加工
                ScanResults.Add(new PluginScanResultViewModel(result));
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "插件 {PluginId} 扫描失败", plugin.Info.Id);
        }
    }
}
```

### 删除的代码

- ❌ `ModuleCategoryGroup` - 不再需要
- ❌ `CleanerModuleViewModel` - 不再需要
- ❌ UI层的分组逻辑 - 不再需要
- ❌ UI层的排序逻辑 - 不再需要

---

## 📝 实施步骤

### 阶段1：数据库改造（1小时）

- [x] 步骤1.1：创建 PluginRegistry 表
- [x] 步骤1.2：创建 PluginConfigurations 表
- [x] 步骤1.3：创建 ScanHistory 表
- [x] 步骤1.4：创建 CleanHistory 表
- [x] 步骤1.5：复制数据库到输出目录

### 阶段2：插件目录重组（30分钟）

- [ ] 步骤2.1：创建 plugins/Official 目录
- [ ] 步骤2.2：创建 plugins/ThirdParty 目录
- [ ] 步骤2.3：移动现有插件到 Official 目录
- [ ] 步骤2.4：更新所有 plugin.json，添加 type 字段

### 阶段3：SDK接口重构（1小时）

- [ ] 步骤3.1：添加 PluginScanResult 类
- [ ] 步骤3.2：添加 ScanResultGroup 类
- [ ] 步骤3.3：修改 ICleanerPlugin 接口
- [ ] 步骤3.4：编译 SDK 项目

### 阶段4：插件适配（2小时）

- [ ] 步骤4.1：修改 Chrome 插件
- [ ] 步骤4.2：修改 Edge 插件
- [ ] 步骤4.3：修改 RecycleBin 插件
- [ ] 步骤4.4：修改 TempFiles 插件
- [ ] 步骤4.5：修改 Thumbnail 插件
- [ ] 步骤4.6：修改 Downloads 插件
- [ ] 步骤4.7：修改 LargeFiles 插件
- [ ] 步骤4.8：修改 DuplicateFiles 插件
- [ ] 步骤4.9：修改 CustomDirectory 插件

### 阶段5：PluginManager 升级（1小时）

- [ ] 步骤5.1：支持 Official/ThirdParty 目录加载
- [ ] 步骤5.2：插件注册到数据库
- [ ] 步骤5.3：从数据库读取配置
- [ ] 步骤5.4：保存配置到数据库

### 阶段6：UI层重构（2小时）

- [ ] 步骤6.1：删除 ModuleCategoryGroup
- [ ] 步骤6.2：删除 CleanerModuleViewModel
- [ ] 步骤6.3：创建 PluginScanResultViewModel
- [ ] 步骤6.4：重构 ScanViewModel
- [ ] 步骤6.5：重构 ScanPage.xaml
- [ ] 步骤6.6：重构 CleanViewModel
- [ ] 步骤6.7：重构 CleanPage.xaml

### 阶段7：测试验证（1小时）

- [ ] 步骤7.1：编译通过
- [ ] 步骤7.2：插件加载正常
- [ ] 步骤7.3：扫描功能正常
- [ ] 步骤7.4：清理功能正常
- [ ] 步骤7.5：配置保存正常
- [ ] 步骤7.6：历史记录正常

---

## ✅ 测试验证

### 功能测试

1. **插件加载**
   - [ ] 所有9个官方插件正常加载
   - [ ] 插件信息显示正确
   - [ ] 插件类型区分正确（Official）

2. **扫描功能**
   - [ ] 选择插件，执行扫描
   - [ ] 扫描结果按插件分组显示
   - [ ] 每个插件的分组正确
   - [ ] 大小统计正确

3. **清理功能**
   - [ ] 选择项目，执行清理
   - [ ] 清理成功
   - [ ] 空间释放统计正确

4. **配置管理**
   - [ ] 修改插件配置
   - [ ] 配置保存到数据库
   - [ ] 重启后配置保留

5. **历史记录**
   - [ ] 扫描历史记录正确
   - [ ] 清理历史记录正确
   - [ ] 统计数据正确

---

## 📊 预期成果

### 代码质量

- ✅ UI代码减少 **50%**
- ✅ 插件开发效率提升 **10倍**
- ✅ 架构清晰度提升 **100%**

### 用户体验

- ✅ 统一的插件展示方式
- ✅ 配置集中管理
- ✅ 历史记录可追溯

### 可扩展性

- ✅ 新增插件零UI改动
- ✅ 支持第三方插件
- ✅ 插件即插即用

---

## 🎯 成功标准

1. ✅ 所有9个官方插件正常工作
2. ✅ 扫描结果完全由插件控制
3. ✅ UI层不包含任何业务逻辑
4. ✅ 配置持久化到数据库
5. ✅ 历史记录完整
6. ✅ 编译无警告
7. ✅ 所有测试通过

---

**文档版本**：v1.0  
**最后更新**：2024-12-04  
**负责人**：AI助手 + 用户
