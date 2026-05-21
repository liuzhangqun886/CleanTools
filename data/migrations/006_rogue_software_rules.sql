-- 流氓软件检测规则表
-- 参考 SoftCnKiller 的检测方案

-- 流氓软件目录特征表
CREATE TABLE IF NOT EXISTS RogueFolderPatterns (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    FolderName TEXT NOT NULL UNIQUE,      -- 目录名（如 \Thunder Network\）
    DisplayName TEXT,                      -- 显示名称
    Description TEXT,                      -- 描述
    RiskLevel TEXT DEFAULT 'High',         -- 风险等级: Low, Medium, High, Critical
    Category TEXT DEFAULT 'Rogue',         -- 分类: Rogue, Adware, Bundleware, PUP
    Source TEXT DEFAULT 'builtin',         -- 来源: builtin, user, community
    IsEnabled INTEGER DEFAULT 1,           -- 是否启用
    CreatedAt TEXT DEFAULT CURRENT_TIMESTAMP,
    UpdatedAt TEXT DEFAULT CURRENT_TIMESTAMP
);

-- 数字签名黑名单表
CREATE TABLE IF NOT EXISTS RogueSignatures (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    SignatureName TEXT NOT NULL UNIQUE,    -- 签名发布者名称
    DisplayName TEXT,                      -- 显示名称
    Description TEXT,                      -- 描述
    RiskLevel TEXT DEFAULT 'High',         -- 风险等级
    Source TEXT DEFAULT 'builtin',         -- 来源
    IsEnabled INTEGER DEFAULT 1,           -- 是否启用
    CreatedAt TEXT DEFAULT CURRENT_TIMESTAMP,
    UpdatedAt TEXT DEFAULT CURRENT_TIMESTAMP
);

-- 排除路径表（不扫描的路径）
CREATE TABLE IF NOT EXISTS RogueExcludePaths (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    PathPattern TEXT NOT NULL UNIQUE,      -- 路径模式
    Description TEXT,                      -- 描述
    Source TEXT DEFAULT 'builtin',         -- 来源
    IsEnabled INTEGER DEFAULT 1,           -- 是否启用
    CreatedAt TEXT DEFAULT CURRENT_TIMESTAMP
);

-- 白名单路径表（排除误报）
CREATE TABLE IF NOT EXISTS RogueWhitelist (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    PathPattern TEXT NOT NULL UNIQUE,      -- 路径模式（支持文件名或完整路径）
    Description TEXT,                      -- 描述
    Source TEXT DEFAULT 'user',            -- 来源: builtin, user
    IsEnabled INTEGER DEFAULT 1,           -- 是否启用
    CreatedAt TEXT DEFAULT CURRENT_TIMESTAMP
);

-- 元数据表（记录更新时间等）
CREATE TABLE IF NOT EXISTS RogueMetadata (
    Key TEXT PRIMARY KEY,
    Value TEXT,
    UpdatedAt TEXT DEFAULT CURRENT_TIMESTAMP
);

-- 创建索引
CREATE INDEX IF NOT EXISTS idx_rogue_folder_enabled ON RogueFolderPatterns(IsEnabled);
CREATE INDEX IF NOT EXISTS idx_rogue_signature_enabled ON RogueSignatures(IsEnabled);
CREATE INDEX IF NOT EXISTS idx_rogue_exclude_enabled ON RogueExcludePaths(IsEnabled);
CREATE INDEX IF NOT EXISTS idx_rogue_whitelist_enabled ON RogueWhitelist(IsEnabled);
