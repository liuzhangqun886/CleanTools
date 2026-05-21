# 数据库描述系统规划

**状态**: 搁置待实现  
**创建时间**: 2025-12-01  
**优先级**: P2

## 一、功能概述

为CleanTools添加文件和文件夹的详细描述信息系统，通过鼠标悬停提示帮助用户了解文件/文件夹的作用，降低误删风险。

### 核心功能
- 鼠标悬停文件类型标签时，显示该文件类型的作用描述
- 鼠标悬停文件夹标签时，显示该文件夹的用途和删除影响
- 所有描述信息存储在SQLite数据库中，易于维护和扩展

## 二、数据库设计

### 表1: FileTypeDescriptions（文件类型描述）

```sql
CREATE TABLE IF NOT EXISTS FileTypeDescriptions (
    Extension TEXT PRIMARY KEY,          -- 扩展名 (.txt, .log)
    TypeName TEXT NOT NULL,              -- 类型名称（文档、日志）
    Description TEXT NOT NULL,           -- 文件作用描述
    RiskLevel TEXT,                      -- Low/Medium/High
    DeleteSafety TEXT,                   -- 删除安全性说明
    CommonUse TEXT,                      -- 常见用途
    CreatedAt DATETIME DEFAULT CURRENT_TIMESTAMP,
    UpdatedAt DATETIME DEFAULT CURRENT_TIMESTAMP
);

-- 示例数据
INSERT OR REPLACE INTO FileTypeDescriptions VALUES
('.log', '日志文件', '记录程序运行过程的事件、错误和调试信息。通常可安全删除，但可能影响问题诊断', 
 'Low', '安全删除，不影响系统运行', '调试、故障排查、审计', datetime('now'), datetime('now')),
 
('.tmp', '临时文件', '程序运行时创建的临时数据文件，程序关闭后通常无用', 
 'Low', '安全删除', '临时存储、缓存', datetime('now'), datetime('now')),
 
('.txt', '文本文档', '纯文本文件，可能包含重要信息或配置', 
 'Medium', '谨慎删除，确认内容', '文档、配置、笔记', datetime('now'), datetime('now')),
 
('.cache', '缓存文件', '加速程序运行的缓存数据，删除后可能导致首次运行变慢', 
 'Low', '安全删除，但可能降低性能', '性能优化', datetime('now'), datetime('now'));
```

### 表2: FolderDescriptions（文件夹描述）

```sql
CREATE TABLE IF NOT EXISTS FolderDescriptions (
    FolderName TEXT PRIMARY KEY,         -- 文件夹名称（Cache, Temp）
    Category TEXT,                       -- 分类（浏览器、系统）
    Description TEXT NOT NULL,           -- 文件夹作用描述
    Purpose TEXT,                        -- 用途
    DeleteSafety TEXT,                   -- 删除安全性
    Impact TEXT,                         -- 删除影响
    CreatedAt DATETIME DEFAULT CURRENT_TIMESTAMP,
    UpdatedAt DATETIME DEFAULT CURRENT_TIMESTAMP
);

-- 示例数据
INSERT OR REPLACE INTO FolderDescriptions VALUES
('Cache', '浏览器', '存储网页缓存数据，加速页面加载', 
 '提升网页访问速度', '安全', '清理后首次访问网页会较慢，之后自动重建', datetime('now'), datetime('now')),
 
('Temp', '系统', 'Windows临时文件夹，存储各类临时数据', 
 '系统和应用临时存储', '安全', '清理后不影响系统，部分程序可能需要重建临时数据', datetime('now'), datetime('now')),
 
('GPUCache', '浏览器', '浏览器GPU加速缓存，存储图形渲染数据', 
 'GPU加速优化', '安全', '清理后图形渲染可能暂时变慢', datetime('now'), datetime('now'));
```

## 三、技术架构

### 数据流
```
数据库 (FileTypes.db)
    ↓
数据服务层 (FileTypeDescriptionService)
    ↓
ViewModel (CleanItemViewModel)
    ↓
XAML (ToolTip绑定)
```

### 代码层次

#### 1. 数据服务层
```csharp
// Infrastructure层新增
public class FileTypeDescriptionService
{
    private readonly string _dbPath;
    private readonly Dictionary<string, string> _fileCache = new();
    private readonly Dictionary<string, string> _folderCache = new();

    public FileTypeDescriptionService(string dbPath)
    {
        _dbPath = dbPath;
        LoadCache(); // 启动时加载到内存，避免频繁查询
    }

    public string GetFileTooltip(string extension)
    {
        if (_fileCache.TryGetValue(extension, out var desc))
            return desc;
        
        return "该文件类型暂无详细说明";
    }

    public string GetFolderTooltip(string folderName)
    {
        if (_folderCache.TryGetValue(folderName, out var desc))
            return desc;
        
        return "该文件夹暂无详细说明";
    }

    private void LoadCache()
    {
        // 使用 SQLite 查询加载到内存缓存
    }
}
```

#### 2. ViewModel层
```csharp
// CleanItemViewModel.cs 添加
public string TooltipText
{
    get
    {
        // 优先使用已有描述
        if (!string.IsNullOrWhiteSpace(Model.Description))
            return FormatTooltip(Model.Description);
        
        // 文件夹：从数据库查询
        if (Model.Type == CleanItemType.Folder)
            return GetFolderTooltip();
        
        // 文件：从数据库查询
        return GetFileTooltip();
    }
}
```

#### 3. XAML层
```xml
<Border ToolTip="{Binding TooltipText}"
        Background="...">
    <TextBlock Text="{Binding FileTypeCategory}" .../>
</Border>
```

## 四、数据库维护方案

### 方案1：内置数据库管理界面（推荐）

在CleanTools中添加"数据库管理"页面，提供可视化编辑界面。

**优点**：
- 无需额外工具
- 与主程序集成，可实时预览效果
- 支持表格编辑，直观方便
- 支持搜索、筛选、批量操作

**界面设想**：
```
软件设置 > 数据库管理

┌─────────────────────────────────────┐
│ [文件类型] [文件夹] [清理规则]       │
├─────────────────────────────────────┤
│ 扩展名  │ 类型  │ 描述              │ [新增] [导入CSV]
├─────────────────────────────────────┤
│ .log    │ 日志  │ 记录程序运行...   │ [编辑] [删除]
│ .tmp    │ 临时  │ 程序运行时创建... │ [编辑] [删除]
│ .txt    │ 文档  │ 纯文本文件...     │ [编辑] [删除]
└─────────────────────────────────────┘
```

### 方案2：CSV批量导入/导出

支持通过CSV文件批量维护数据，便于使用Excel编辑。

**优点**：
- Excel编辑体验好
- 支持批量操作
- 易于版本管理（Git友好）
- 社区可以贡献CSV文件

**CSV格式**：
```csv
Extension,TypeName,Description,RiskLevel,DeleteSafety
.log,日志文件,记录程序运行过程的事件,Low,安全删除
.tmp,临时文件,程序运行时创建的临时数据,Low,安全删除
.txt,文本文档,纯文本文件，可能包含重要信息,Medium,谨慎删除
```

**功能**：
- 导出：将数据库内容导出为CSV
- 导入：从CSV文件导入到数据库（支持覆盖或追加）
- 模板：提供标准CSV模板下载

### 方案3：独立数据库管理工具

开发轻量级WPF工具：`CleanTools.DataManager.exe`

**优点**：
- 独立运行，不影响主程序
- 可供开发者和高级用户使用
- 支持多数据库管理

**缺点**：
- 需要额外维护一个项目
- 用户需要下载额外工具

### 方案4：JSON配置文件

使用JSON文件存储描述信息，不依赖数据库。

**优点**：
- 文本文件，易于编辑
- Git友好，易于版本控制
- 无需数据库查询

**缺点**：
- 不适合大量数据
- 没有数据库的查询能力
- 与现有架构不符

### 方案5：代码生成工具

提供小工具从CSV生成SQL INSERT语句。

```bash
# 用法
DataGenerator.exe input.csv output.sql
```

**优点**：
- 简单直接
- 支持批量

**缺点**：
- 仍需手动执行SQL
- 维护不方便

## 五、推荐实施方案

### 组合方案：方案1 + 方案2

**主力：内置管理界面**
- 日常维护：直接在软件中编辑
- 实时预览：修改后立即看到效果
- 用户友好：不需要懂SQL

**辅助：CSV导入/导出**
- 批量操作：导出CSV → Excel编辑 → 导入
- 社区贡献：接受社区提交的CSV文件
- 备份恢复：导出CSV作为备份

### 实施顺序
1. **Phase 1**：CSV导入功能（简单，立即可用）
2. **Phase 2**：内置管理界面（完整体验）

## 六、附加想法：社区数据库

建立社区驱动的文件类型数据库生态。

### GitHub仓库
- 维护公共文件类型数据库：`CleanTools-Database`
- 格式：CSV文件
- 社区可通过PR贡献数据

### 在线更新
- 软件内置"更新数据库"按钮
- 从GitHub下载最新CSV
- 自动合并到本地数据库

### 用户贡献
- 扫描到NoDB时，提示用户补充描述
- 保存到本地数据库
- 可选上传到社区（需审核）

### 数据质量
- 建立审核机制
- 标准化描述格式
- 定期清理和更新

### 多语言支持
- 数据库支持多语言字段
- 根据系统语言自动选择
- 社区可贡献翻译

## 七、性能优化

### 缓存策略
- 启动时将数据库内容加载到内存
- 使用Dictionary缓存，O(1)查询
- 数据修改时同步更新缓存

### 延迟加载
- 只在需要时查询数据库
- 查询结果缓存
- 避免重复查询

### 批量操作
- CSV导入时使用事务
- 批量INSERT提升性能

## 八、工作量估算

- 创建数据库表：5分钟
- 实现数据服务：20分钟
- 集成到ViewModel：10分钟
- XAML绑定：5分钟
- **总计：约40分钟**

后续数据补充可逐步进行，每次发现新文件类型就添加一条记录。

## 九、未来扩展

### 更多信息类型
- 文件大小建议（超过XX MB应清理）
- 文件年龄建议（超过XX天应清理）
- 相关程序信息（该文件由哪个程序创建）

### 智能建议
- 根据文件特征智能判断删除安全性
- 机器学习识别文件类型
- 用户删除行为分析

### 统计分析
- 统计常见文件类型分布
- 清理效果分析
- 磁盘空间趋势

## 十、风险和注意事项

### 数据准确性
- 描述信息需要准确
- 定期审核和更新
- 避免误导用户

### 性能影响
- 缓存占用内存
- 数据库文件大小控制
- 查询性能优化

### 维护成本
- 数据需要持续维护
- 社区贡献需要审核
- 多语言翻译工作量

## 十一、参考资料

- SQLite文档：https://www.sqlite.org/docs.html
- WPF DataGrid：https://learn.microsoft.com/en-us/dotnet/desktop/wpf/controls/datagrid
- CSV处理：CsvHelper库

---

**文档版本**: v1.0  
**最后更新**: 2025-12-01
