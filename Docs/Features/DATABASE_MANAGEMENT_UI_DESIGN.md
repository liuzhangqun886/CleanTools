# 数据库管理UI设计

> **✅ 状态**: 已完成 (2025-12-02)  
> **📄 完成报告**: [PROGRESS_2025-12-02.md](../PROGRESS_2025-12-02.md)

## 概述

数据库管理UI是CleanTools的核心功能模块，用于管理FileTypes.db中的所有数据表，包括数据的增删改查、导入导出等操作。

**已完成功能**：
- ✅ 卡片式主页面（5个数据表）
- ✅ 表格编辑窗体（TableEditorWindow）
- ✅ 分页功能（每页50条）
- ✅ 导入/导出 CSV
- ✅ 保存修改到数据库
- ✅ 列名中文映射（47个字段）
- ✅ 自适应列宽和居中显示

## 设计目标

1. **直观易用**：清晰的卡片式布局，一目了然
2. **功能完整**：支持CRUD、导入导出、批量操作
3. **可扩展**：易于添加新的数据表管理
4. **安全可靠**：操作前确认，支持撤销
5. **性能优化**：分页加载，异步操作

## UI设计方案

### 主界面：卡片网格布局

```
┌───────────────────────────────────────────────────┐
│ 数据库管理                      [导出全部] [刷新]   │
├───────────────────────────────────────────────────┤
│ [🔍 搜索数据表...]                                 │
├───────────────────────────────────────────────────┤
│                                                   │
│  ┌──────────┐  ┌──────────┐  ┌──────────┐       │
│  │ 📄        │  │ 📁        │  │ 💬        │       │
│  │ 文件类型   │  │ 分类定义   │  │ 文件类型   │       │
│  │ FileTypes│  │Categories│  │ 描述      │       │
│  │          │  │          │  │          │       │
│  │  70条    │  │  15条    │  │  26条    │       │
│  │          │  │          │  │          │       │
│  │ [管理]    │  │ [管理]    │  │ [管理]    │       │
│  └──────────┘  └──────────┘  └──────────┘       │
│                                                   │
│  ┌──────────┐  ┌──────────┐                     │
│  │ 📂        │  │ ⚙️        │                     │
│  │ 文件夹描述 │  │ 类型规则   │                     │
│  │FolderDesc│  │Rules     │                     │
│  │          │  │          │                     │
│  │  41条    │  │  4条     │                     │
│  │          │  │          │                     │
│  │ [管理]    │  │ [管理]    │                     │
│  └──────────┘  └──────────┘                     │
│                                                   │
└───────────────────────────────────────────────────┘
```

### 编辑窗体：独立的Window

```
┌─────────────────────────────────────────────────┐
│ 文件类型管理 (FileTypes)              [_][□][X] │
├─────────────────────────────────────────────────┤
│ [+ 新增] [导出CSV] [导入CSV]  [🔍 搜索_______]  │
├─────────────────────────────────────────────────┤
│ ┌─┬──────┬────────┬──────┬──────┬────┬────┐  │
│ │#│扩展名│类型名称  │分类    │风险  │图标│操作│  │
│ ├─┼──────┼────────┼──────┼──────┼────┼────┤  │
│ │1│.log  │日志文件  │系统    │Low   │📄 │✏️❌│  │
│ │2│.tmp  │临时文件  │系统    │Low   │🗑️ │✏️❌│  │
│ │3│.txt  │文本文档  │文档    │Medium│📝 │✏️❌│  │
│ └─┴──────┴────────┴──────┴──────┴────┴────┘  │
│                                                 │
│ 每页10条  [<] [1] [2] [3] ... [7] [>]  共70条  │
└─────────────────────────────────────────────────┘
```

### 记录编辑对话框

```
┌───────────────────────────────┐
│ 编辑文件类型       [X]         │
├───────────────────────────────┤
│ 扩展名:      [.log_______]    │
│ 类型名称:    [日志文件____]    │
│ 分类:        [系统 ▼]         │
│ 子分类:      [日志 ▼]         │
│ 显示名称:    [日志文件____]    │
│ 风险等级:    ◉Low ○Med ○High  │
│ 图标:        [📄] [选择...]    │
│ 是否常见:    ☑                │
│ 是否系统文件: ☐                │
│ 是否临时文件: ☑                │
│ 描述:                         │
│ [_________________________]  │
│                               │
│     [保存] [取消] [删除]       │
└───────────────────────────────┘
```

## 数据表结构

### 支持的数据表

| 表名 | 显示名称 | 记录数 | 优先级 | 图标 |
|-----|---------|--------|--------|------|
| FileTypes | 文件类型 | 70 | P0 | 📄 |
| Categories | 分类定义 | 15 | P0 | 📁 |
| FileTypeDescriptions | 文件类型描述 | 26 | P1 | 💬 |
| FolderDescriptions | 文件夹描述 | 41 | P1 | 📂 |
| FileTypeRules | 类型规则 | 4 | P2 | ⚙️ |
| FileTypeAliases | 类型别名 | 0 | P3 | 🔗 |
| Translations | 翻译 | 0 | P3 | 🌐 |

### FileTypes 表结构

```sql
CREATE TABLE FileTypes (
    Id INTEGER PRIMARY KEY,
    Extension VARCHAR(50) NOT NULL,        -- 扩展名
    Category VARCHAR(100) NOT NULL,        -- 主分类
    SubCategory VARCHAR(100),              -- 子分类
    DisplayName VARCHAR(200) NOT NULL,     -- 显示名称
    Description TEXT,                      -- 描述
    Icon VARCHAR(50),                      -- 图标
    IconType VARCHAR(20) DEFAULT 'emoji',  -- 图标类型
    RiskLevel VARCHAR(20) DEFAULT 'Low',   -- 风险等级
    DeletionPriority INTEGER DEFAULT 50,   -- 删除优先级
    IsCommon BOOLEAN DEFAULT 1,            -- 是否常见
    IsSystemFile BOOLEAN DEFAULT 0,        -- 是否系统文件
    IsTempFile BOOLEAN DEFAULT 0,          -- 是否临时文件
    IsBackupFile BOOLEAN DEFAULT 0,        -- 是否备份文件
    Version INTEGER DEFAULT 1,             -- 版本
    CreatedAt DATETIME DEFAULT CURRENT_TIMESTAMP,
    UpdatedAt DATETIME DEFAULT CURRENT_TIMESTAMP,
    CreatedBy VARCHAR(100),
    Source VARCHAR(100) DEFAULT 'official'
);
```

## 组件架构

### 文件组织

```
CleanTools.UI/
├── Views/
│   ├── Pages/
│   │   └── DatabaseManagementPage.xaml       # 主页面（卡片网格）
│   ├── Windows/
│   │   ├── TableEditorWindow.xaml            # 表格编辑窗体
│   │   └── RecordEditDialog.xaml             # 记录编辑对话框
│   └── Controls/
│       └── DatabaseTableCard.xaml            # 数据表卡片控件
├── ViewModels/
│   ├── DatabaseManagementViewModel.cs        # 主页面ViewModel
│   ├── TableEditorViewModel.cs               # 表格编辑ViewModel
│   └── RecordEditViewModel.cs                # 记录编辑ViewModel
└── Models/
    ├── DatabaseTableInfo.cs                  # 数据表信息模型
    ├── TableRecordBase.cs                    # 记录基类
    └── FileTypeRecord.cs                     # 文件类型记录
```

### ViewModel 职责划分

#### DatabaseManagementViewModel
```csharp
public class DatabaseManagementViewModel : ObservableObject
{
    public ObservableCollection<DatabaseTableInfo> Tables { get; set; }
    
    [RelayCommand]
    private async Task OpenTableEditorAsync(DatabaseTableInfo table);
    
    [RelayCommand]
    private async Task ExportAllTablesAsync();
    
    [RelayCommand]
    private async Task RefreshStatisticsAsync();
}
```

#### TableEditorViewModel
```csharp
public class TableEditorViewModel : ObservableObject
{
    public ObservableCollection<TableRecordBase> Records { get; set; }
    public int CurrentPage { get; set; }
    public int TotalPages { get; set; }
    
    [RelayCommand]
    private async Task LoadTableAsync(string tableName);
    
    [RelayCommand]
    private async Task AddRecordAsync();
    
    [RelayCommand]
    private async Task EditRecordAsync(TableRecordBase record);
    
    [RelayCommand]
    private async Task DeleteRecordAsync(TableRecordBase record);
    
    [RelayCommand]
    private async Task ImportCsvAsync();
    
    [RelayCommand]
    private async Task ExportCsvAsync();
}
```

#### RecordEditViewModel
```csharp
public class RecordEditViewModel : ObservableObject
{
    public TableRecordBase Record { get; set; }
    public bool IsNew { get; set; }
    
    [RelayCommand]
    private async Task SaveAsync();
    
    [RelayCommand]
    private void Cancel();
    
    [RelayCommand]
    private async Task DeleteAsync();
}
```

## 服务层设计

### 新增服务

#### IDatabaseTableService
```csharp
public interface IDatabaseTableService
{
    /// <summary>
    /// 获取所有表的信息
    /// </summary>
    Task<List<DatabaseTableInfo>> GetAllTablesAsync();
    
    /// <summary>
    /// 获取表的记录（分页）
    /// </summary>
    Task<PagedResult<T>> GetRecordsAsync<T>(string tableName, int page, int pageSize);
    
    /// <summary>
    /// 添加记录
    /// </summary>
    Task<bool> AddRecordAsync<T>(string tableName, T record);
    
    /// <summary>
    /// 更新记录
    /// </summary>
    Task<bool> UpdateRecordAsync<T>(string tableName, T record);
    
    /// <summary>
    /// 删除记录
    /// </summary>
    Task<bool> DeleteRecordAsync(string tableName, int id);
    
    /// <summary>
    /// 搜索记录
    /// </summary>
    Task<List<T>> SearchRecordsAsync<T>(string tableName, string keyword);
}
```

## 实现计划

### Phase 1：基础框架（优先）
- [x] WindowService 实现
- [ ] 主页面卡片布局重构
- [ ] DatabaseTableInfo 模型
- [ ] 基础导航逻辑

### Phase 2：表格编辑窗体
- [ ] TableEditorWindow XAML
- [ ] TableEditorViewModel
- [ ] 数据加载和分页
- [ ] 搜索过滤功能

### Phase 3：CRUD功能
- [ ] RecordEditDialog
- [ ] RecordEditViewModel
- [ ] 新增/编辑/删除逻辑
- [ ] 数据验证

### Phase 4：服务层
- [ ] DatabaseTableService 实现
- [ ] 泛型记录操作
- [ ] 事务支持
- [ ] 数据验证

### Phase 5：导入导出增强
- [ ] 批量导出所有表
- [ ] CSV格式检测（已实现）
- [ ] 智能类型匹配（已实现）
- [ ] 导入进度显示

### Phase 6：高级功能
- [ ] 批量编辑
- [ ] 数据同步
- [ ] 版本控制
- [ ] 变更历史

## 技术选型

### UI框架
- **WPF** + **MVVM**
- **MaterialDesignInXamlToolkit** - 现代化UI
- **CommunityToolkit.Mvvm** - MVVM工具包

### 数据访问
- **SQLite** + **Microsoft.Data.Sqlite**
- **Dapper**（可选，用于复杂查询）

### 其他
- **CsvHelper** - CSV导入导出（已使用）
- **Serilog** - 日志记录（已使用）

## 用户体验优化

### 1. 操作确认
```csharp
// 删除前确认
var confirmed = await _dialogService.ShowConfirmAsync(
    "确认删除",
    $"确定要删除 {record.DisplayName} 吗？此操作不可撤销。"
);

if (confirmed)
{
    await DeleteRecordAsync(record);
}
```

### 2. 进度提示
```csharp
// 导入时显示进度
await _windowService.ShowDialogAsync<ProgressDialog, ProgressViewModel>(vm =>
{
    vm.Title = "导入中...";
    vm.Message = "正在导入文件类型数据";
    vm.Progress = importProgress;
});
```

### 3. 错误处理
```csharp
try
{
    await SaveRecordAsync(record);
    await _dialogService.ShowMessageAsync("成功", "保存成功");
}
catch (SqliteException ex)
{
    await _dialogService.ShowErrorAsync("保存失败", $"数据库错误: {ex.Message}");
    _logger.LogError(ex, "保存记录失败");
}
```

## 相关文档

- [WindowService架构设计](../Architecture/WINDOW_SERVICE_DESIGN.md)
- [数据库描述系统](DATABASE_DESCRIPTION_SYSTEM.md)
- [CSV导入导出进度](DATABASE_DESCRIPTION_TODO.md)

## 版本历史

- **v1.0** (2025-12-01)
  - 初始设计
  - 卡片布局方案
  - 窗体架构设计
  - 实现计划
