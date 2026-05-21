# CleanTools 功能完善计划

## 概述

| 任务 | 优先级 | 预估复杂度 | 依赖 |
|------|--------|------------|------|
| 1. 删除计划任务代码 | P0 | 低 | 无 |
| 2. 设置持久化 | P1 | 中 | 无 |
| 3. 多语言支持 | P2 | 中 | 无 |
| 4. 清理报告导出 | P3 | 中 | 多语言（可选） |

---

## 1. 删除计划任务代码

**目标**：移除 Browser 插件中未使用的计划任务功能

**删除清单**：
```
src/Plugins/CleanTools.Plugin.Browser/Scheduling/
├── ScheduledTask.cs
├── ScheduledTaskService.cs
├── ScheduledTaskStore.cs
├── ScheduleFrequency.cs
└── TaskExecutionResult.cs

tests/CleanTools.Plugin.Browser.Tests/Scheduling/
├── ScheduledTaskServiceTests.cs
└── ScheduledTaskStoreTests.cs
```

**检查项**：
- [ ] 确认无其他代码引用这些类
- [ ] 删除文件
- [ ] 验证构建

---

## 2. 设置持久化

**目标**：将用户设置保存到 SQLite 数据库，重启后保留

### 2.1 数据库设计

```sql
CREATE TABLE IF NOT EXISTS Settings (
    Key TEXT PRIMARY KEY,
    Value TEXT NOT NULL,
    Type TEXT NOT NULL,        -- 'bool', 'int', 'string'
    UpdatedAt TEXT NOT NULL    -- ISO8601 时间戳
);
```

**预设 Key**：
| Key | Type | 默认值 | 说明 |
|-----|------|--------|------|
| `theme.dark` | bool | true | 深色主题 |
| `app.autoStart` | bool | false | 开机自启 |
| `app.minimizeToTray` | bool | true | 最小化到托盘 |
| `app.checkUpdatesOnStartup` | bool | true | 启动检查更新 |
| `app.language` | string | "zh-CN" | 语言 |
| `clean.confirmBeforeClean` | bool | true | 清理前确认 |
| `clean.moveToRecycleBin` | bool | true | 移到回收站 |
| `clean.maxParallelTasks` | int | 4 | 最大并行数 |
| `notification.enabled` | bool | true | 通知开关 |

### 2.2 服务接口

```csharp
// src/CleanTools.Core/Services/Config/ISettingsService.cs
public interface ISettingsService
{
    Task<T> GetAsync<T>(string key, T defaultValue);
    Task SetAsync<T>(string key, T value);
    Task<Dictionary<string, object>> GetAllAsync();
    event EventHandler<SettingChangedEventArgs>? SettingChanged;
}
```

### 2.3 实现步骤

1. [ ] 创建 `ISettingsService` 接口
2. [ ] 实现 `SqliteSettingsService`
3. [ ] 在 `App.xaml.cs` 注册服务
4. [ ] 修改 `SettingsViewModel` 使用服务
5. [ ] 启动时加载设置
6. [ ] 验证设置保存和恢复

---

## 3. 多语言支持（中英双语）

**目标**：支持中文/英文切换，默认中文

### 3.1 技术方案

使用 WPF 资源字典 + 动态切换：

```
src/CleanTools.UI/
├── Resources/
│   └── Languages/
│       ├── Strings.zh-CN.xaml   # 中文（默认）
│       └── Strings.en-US.xaml   # 英文
└── Services/
    └── LanguageService.cs       # 语言切换服务
```

### 3.2 资源字典结构

```xml
<!-- Strings.zh-CN.xaml -->
<ResourceDictionary>
    <!-- 通用 -->
    <sys:String x:Key="App.Name">CleanTools</sys:String>
    <sys:String x:Key="App.Confirm">确认</sys:String>
    <sys:String x:Key="App.Cancel">取消</sys:String>

    <!-- 导航 -->
    <sys:String x:Key="Nav.Scan">扫描清理</sys:String>
    <sys:String x:Key="Nav.Plugins">内置插件</sys:String>
    <sys:String x:Key="Nav.ThirdParty">三方插件</sys:String>
    <sys:String x:Key="Nav.Database">数据管理</sys:String>
    <sys:String x:Key="Nav.Settings">软件设置</sys:String>

    <!-- 设置页 -->
    <sys:String x:Key="Settings.Title">软件设置</sys:String>
    <sys:String x:Key="Settings.Theme">主题设置</sys:String>
    <sys:String x:Key="Settings.DarkMode">深色模式</sys:String>
    ...
</ResourceDictionary>
```

### 3.3 XAML 使用方式

```xml
<!-- 修改前 -->
<TextBlock Text="软件设置"/>

<!-- 修改后 -->
<TextBlock Text="{DynamicResource Settings.Title}"/>
```

### 3.4 实现步骤

1. [ ] 创建 `LanguageService`
2. [ ] 创建中文资源字典 `Strings.zh-CN.xaml`
3. [ ] 创建英文资源字典 `Strings.en-US.xaml`
4. [ ] 修改 `App.xaml` 引入资源
5. [ ] 逐页替换硬编码文本（约 15 个页面/对话框）
6. [ ] 设置页添加语言切换功能
7. [ ] 语言设置持久化（依赖任务2）

### 3.5 文本提取清单

| 页面 | 预估文本数 |
|------|-----------|
| MainWindow | 10 |
| ScanPage | 25 |
| CleanPage | 20 |
| PluginsPage | 15 |
| ThirdPartyPluginsPage | 20 |
| SettingsPage | 30 |
| DatabasePage | 15 |
| 对话框（5个） | 40 |
| **总计** | ~175 |

---

## 4. 清理报告导出

**目标**：提供多格式报告导出，美观且信息完整

### 4.1 导出格式

| 格式 | 用途 | 优先级 |
|------|------|--------|
| **HTML** | 可视化查看、打印 | P0 |
| **JSON** | 程序处理、备份 | P1 |
| **CSV** | Excel 分析（已有） | 已实现 |
| TXT | 简单日志（已有） | 已实现 |

### 4.2 HTML 报告设计

```
┌─────────────────────────────────────────────────────┐
│  CleanTools 清理报告                                 │
│  生成时间: 2026-02-03 15:30:45                       │
├─────────────────────────────────────────────────────┤
│  📊 清理摘要                                         │
│  ┌─────────────┬─────────────┬─────────────┐        │
│  │ 清理文件数   │ 释放空间     │ 耗时        │        │
│  │ 1,234       │ 2.5 GB      │ 00:01:23    │        │
│  └─────────────┴─────────────┴─────────────┘        │
├─────────────────────────────────────────────────────┤
│  📁 按类别统计                                       │
│  ┌─────────────────────┬──────────┬─────────┐       │
│  │ 类别                 │ 文件数   │ 大小     │       │
│  ├─────────────────────┼──────────┼─────────┤       │
│  │ 浏览器缓存           │ 856      │ 1.8 GB  │       │
│  │ 系统临时文件         │ 234      │ 500 MB  │       │
│  │ 回收站              │ 144      │ 200 MB  │       │
│  └─────────────────────┴──────────┴─────────┘       │
├─────────────────────────────────────────────────────┤
│  ✅ 成功清理 (1,200 项)                              │
│  ┌─────────────────────────────────────────────┐    │
│  │ 文件名              │ 路径         │ 大小    │    │
│  │ cache.db            │ C:\Users\... │ 50 MB  │    │
│  │ ...                 │ ...          │ ...    │    │
│  └─────────────────────────────────────────────┘    │
├─────────────────────────────────────────────────────┤
│  ❌ 清理失败 (34 项)                                 │
│  ┌─────────────────────────────────────────────┐    │
│  │ 文件名     │ 原因                            │    │
│  │ locked.tmp │ 文件被占用                      │    │
│  └─────────────────────────────────────────────┘    │
├─────────────────────────────────────────────────────┤
│  ⏭️ 已跳过 (12 项)                                   │
│  ┌─────────────────────────────────────────────┐    │
│  │ 文件名      │ 原因                           │    │
│  │ important   │ 白名单保护                     │    │
│  └─────────────────────────────────────────────┘    │
└─────────────────────────────────────────────────────┘
```

### 4.3 服务接口

```csharp
// src/CleanTools.Core/Services/Report/IReportExportService.cs
public interface IReportExportService
{
    Task<string> ExportToHtmlAsync(CleanResult result, string? outputPath = null);
    Task<string> ExportToJsonAsync(CleanResult result, string? outputPath = null);
    Task<string> ExportToCsvAsync(CleanResult result, string? outputPath = null);
}
```

### 4.4 实现步骤

1. [ ] 创建 `IReportExportService` 接口
2. [ ] 实现 HTML 导出（内嵌 CSS，支持打印）
3. [ ] 实现 JSON 导出
4. [ ] 重构现有 CSV/TXT 导出到服务中
5. [ ] 清理完成页面添加导出按钮
6. [ ] 多语言支持报告文本

---

## 执行顺序

```
Week 1:
  [1] 删除计划任务代码 (0.5天)
  [2] 设置持久化 (2天)

Week 2:
  [3] 多语言支持 (3天)
      - 基础设施 (1天)
      - 文本提取和替换 (2天)

Week 3:
  [4] 清理报告导出 (2天)
      - HTML 报告 (1天)
      - JSON 导出 + UI 集成 (1天)
```

---

## 验收标准

### 1. 删除计划任务
- [ ] 相关代码全部删除
- [ ] 构建通过，无引用错误

### 2. 设置持久化
- [ ] 设置保存到数据库
- [ ] 重启后设置恢复
- [ ] 设置修改实时保存

### 3. 多语言
- [ ] 支持中英文切换
- [ ] 切换后 UI 文本全部更新
- [ ] 语言偏好持久化

### 4. 报告导出
- [ ] 支持 HTML/JSON/CSV 导出
- [ ] HTML 报告可在浏览器查看和打印
- [ ] 报告内容完整（摘要+详情+失败原因）
