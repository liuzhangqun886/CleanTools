# 数据库使用分析与优化方案

## 📊 当前数据库表结构

### 1. FileTypes（文件类型）
**用途**：存储文件扩展名的元数据
**字段**：Extension, Category, DisplayName, Description, Icon, RiskLevel, etc.
**当前使用**：✅ 已使用（文件类型识别、描述）

### 2. Categories（分类）
**用途**：文件类型的分类管理
**当前使用**：✅ 已使用

### 3. FileTypeRules（文件类型规则）
**用途**：文件类型的匹配规则
**当前使用**：✅ 已使用

### 4. UserFileTypes（用户自定义文件类型）
**用途**：用户添加的自定义文件类型
**当前使用**：✅ 已使用

### 5. WhitelistRules（白名单规则）
**用途**：保护重要文件不被清理
**当前使用**：✅ 已使用

### 6. FileTypeDescriptions（文件类型描述）
**用途**：文件类型的详细描述
**当前使用**：✅ 已使用

### 7. FolderDescriptions（文件夹描述）
**用途**：文件夹的详细描述
**当前使用**：✅ 已使用

### 8. Translations（翻译）
**用途**：多语言支持
**当前使用**：⚠️ 部分使用

---

## 🆕 需要新增的数据库表

### 1. PluginRegistry（插件注册表）⭐ 重要

**用途**：管理所有已安装的插件

```sql
CREATE TABLE PluginRegistry (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    PluginId VARCHAR(200) NOT NULL UNIQUE,        -- com.cleantools.builtin.chrome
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

**价值**：
- ✅ 统一管理官方和第三方插件
- ✅ 记录插件使用统计
- ✅ 持久化插件配置
- ✅ 支持插件版本管理

---

### 2. PluginConfigurations（插件配置）⭐ 重要

**用途**：存储每个插件的详细配置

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

**价值**：
- ✅ 灵活的配置管理
- ✅ 支持配置版本控制
- ✅ 区分默认值和用户修改值

---

### 3. ScanHistory（扫描历史）⭐ 重要

**用途**：记录每次扫描的历史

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

**价值**：
- ✅ 扫描历史追溯
- ✅ 性能分析
- ✅ 用户使用统计

---

### 4. ScanHistoryDetails（扫描历史详情）

**用途**：记录每次扫描中各插件的详细结果

```sql
CREATE TABLE ScanHistoryDetails (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    ScanId VARCHAR(50) NOT NULL,                  -- 关联 ScanHistory.ScanId
    PluginId VARCHAR(200) NOT NULL,               -- 插件ID
    ItemsFound INTEGER DEFAULT 0,                 -- 该插件发现的项数
    SizeFound INTEGER DEFAULT 0,                  -- 该插件发现的大小
    ScanDuration INTEGER,                         -- 该插件扫描耗时（毫秒）
    ScanStatus VARCHAR(50),                       -- Success/Failed
    ErrorMessage TEXT,
    ResultJson TEXT,                              -- 该插件的详细结果（JSON）
    CreatedAt DATETIME DEFAULT CURRENT_TIMESTAMP,
    FOREIGN KEY (ScanId) REFERENCES ScanHistory(ScanId)
);

CREATE INDEX idx_scan_detail_scan ON ScanHistoryDetails(ScanId);
CREATE INDEX idx_scan_detail_plugin ON ScanHistoryDetails(PluginId);
```

---

### 5. CleanHistory（清理历史）⭐ 重要

**用途**：记录每次清理操作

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

**价值**：
- ✅ 清理历史追溯
- ✅ 空间释放统计
- ✅ 失败原因分析

---

### 6. CleanHistoryDetails（清理历史详情）

**用途**：记录每次清理中各插件的详细结果

```sql
CREATE TABLE CleanHistoryDetails (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    CleanId VARCHAR(50) NOT NULL,                 -- 关联 CleanHistory.CleanId
    PluginId VARCHAR(200) NOT NULL,               -- 插件ID
    ItemsCleaned INTEGER DEFAULT 0,               -- 该插件清理的项数
    SpaceFreed INTEGER DEFAULT 0,                 -- 该插件释放的空间
    ItemsFailed INTEGER DEFAULT 0,                -- 失败的项数
    CleanDuration INTEGER,                        -- 清理耗时（毫秒）
    CleanStatus VARCHAR(50),                      -- Success/Partial/Failed
    ErrorMessage TEXT,
    FailedItems TEXT,                             -- 失败的项（JSON）
    CreatedAt DATETIME DEFAULT CURRENT_TIMESTAMP,
    FOREIGN KEY (CleanId) REFERENCES CleanHistory(CleanId)
);

CREATE INDEX idx_clean_detail_clean ON CleanHistoryDetails(CleanId);
CREATE INDEX idx_clean_detail_plugin ON CleanHistoryDetails(PluginId);
```

---

### 7. PluginStatistics（插件统计）⭐ 重要

**用途**：插件使用统计（聚合数据）

```sql
CREATE TABLE PluginStatistics (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    PluginId VARCHAR(200) NOT NULL UNIQUE,        -- 插件ID
    TotalScans INTEGER DEFAULT 0,                 -- 总扫描次数
    TotalCleans INTEGER DEFAULT 0,                -- 总清理次数
    TotalItemsFound INTEGER DEFAULT 0,            -- 总发现项数
    TotalItemsCleaned INTEGER DEFAULT 0,          -- 总清理项数
    TotalSpaceFreed INTEGER DEFAULT 0,            -- 总释放空间（字节）
    AverageScanDuration INTEGER DEFAULT 0,        -- 平均扫描耗时（毫秒）
    AverageCleanDuration INTEGER DEFAULT 0,       -- 平均清理耗时（毫秒）
    LastScanDate DATETIME,                        -- 最后扫描时间
    LastCleanDate DATETIME,                       -- 最后清理时间
    SuccessRate REAL DEFAULT 100.0,               -- 成功率（%）
    UpdatedAt DATETIME DEFAULT CURRENT_TIMESTAMP
);

CREATE INDEX idx_plugin_stats ON PluginStatistics(PluginId);
```

**价值**：
- ✅ 插件性能分析
- ✅ 用户使用习惯分析
- ✅ 插件推荐依据

---

### 8. UserPreferences（用户偏好）

**用途**：存储用户的全局偏好设置

```sql
CREATE TABLE UserPreferences (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    PreferenceKey VARCHAR(200) NOT NULL UNIQUE,   -- 偏好键
    PreferenceValue TEXT,                         -- 偏好值
    PreferenceType VARCHAR(50),                   -- Boolean/String/Integer/Json
    Category VARCHAR(100),                        -- 分类（UI/Scan/Clean/Plugin）
    Description TEXT,                             -- 描述
    DefaultValue TEXT,                            -- 默认值
    IsUserModified BOOLEAN DEFAULT 0,
    CreatedAt DATETIME DEFAULT CURRENT_TIMESTAMP,
    UpdatedAt DATETIME DEFAULT CURRENT_TIMESTAMP
);

CREATE INDEX idx_pref_category ON UserPreferences(Category);
```

---

## 🔄 数据库使用场景

### 场景1：插件安装
```
1. 用户安装新插件（钉钉清理）
2. 插入 PluginRegistry 记录
3. 插入默认配置到 PluginConfigurations
4. 更新 PluginStatistics（初始化）
```

### 场景2：扫描操作
```
1. 用户点击"开始扫描"
2. 创建 ScanHistory 记录（ScanId）
3. 调用各插件的 ScanAsync()
4. 每个插件完成后，插入 ScanHistoryDetails
5. 更新 PluginStatistics（扫描次数、最后扫描时间）
6. 更新 ScanHistory（总结果）
```

### 场景3：清理操作
```
1. 用户点击"开始清理"
2. 创建 CleanHistory 记录（CleanId，关联 ScanId）
3. 调用各插件的 CleanAsync()
4. 每个插件完成后，插入 CleanHistoryDetails
5. 更新 PluginStatistics（清理次数、释放空间）
6. 更新 PluginRegistry（总统计）
7. 更新 CleanHistory（总结果）
```

### 场景4：插件配置
```
1. 用户修改插件配置（钉钉插件：不清理聊天记录）
2. 更新 PluginConfigurations（IsUserModified = 1）
3. 插件读取配置时从数据库加载
```

### 场景5：历史查询
```
1. 用户查看"扫描历史"
2. 查询 ScanHistory + ScanHistoryDetails
3. 展示每次扫描的详细信息

1. 用户查看"清理历史"
2. 查询 CleanHistory + CleanHistoryDetails
3. 展示每次清理的详细信息
```

### 场景6：统计分析
```
1. 用户查看"统计报告"
2. 查询 PluginStatistics
3. 展示：
   - 最常用的插件
   - 释放空间最多的插件
   - 平均扫描/清理时间
   - 成功率
```

---

## 📈 数据库优化建议

### 1. 性能优化
- ✅ 已添加必要的索引
- ✅ 使用 JSON 字段存储复杂数据
- ✅ 分离历史表和统计表（减少主表负担）

### 2. 数据清理策略
```sql
-- 定期清理旧的扫描历史（保留最近30天）
DELETE FROM ScanHistory WHERE ScanDate < datetime('now', '-30 days');
DELETE FROM ScanHistoryDetails WHERE ScanId NOT IN (SELECT ScanId FROM ScanHistory);

-- 定期清理旧的清理历史（保留最近30天）
DELETE FROM CleanHistory WHERE CleanDate < datetime('now', '-30 days');
DELETE FROM CleanHistoryDetails WHERE CleanId NOT IN (SELECT CleanId FROM CleanHistory);
```

### 3. 备份策略
- 每日备份 PluginRegistry、PluginConfigurations、UserPreferences
- 每周备份完整数据库
- 清理历史可选择性备份

---

## 🎯 实施优先级

### P0（立即实施）
1. ✅ PluginRegistry - 插件管理核心
2. ✅ PluginConfigurations - 配置管理

### P1（近期实施）
3. ✅ ScanHistory + ScanHistoryDetails - 扫描历史
4. ✅ CleanHistory + CleanHistoryDetails - 清理历史

### P2（后续实施）
5. ✅ PluginStatistics - 统计分析
6. ✅ UserPreferences - 用户偏好

---

## 📝 总结

数据库应该成为：
- ✅ 插件注册中心
- ✅ 配置管理中心
- ✅ 历史记录中心
- ✅ 统计分析中心

而不仅仅是文件类型的元数据存储！
