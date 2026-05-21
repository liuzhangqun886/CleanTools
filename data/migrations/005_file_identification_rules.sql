-- Migration: 005_file_identification_rules
-- Description: Create FileIdentificationRules table for multi-dimensional file identification
-- Date: 2025-12-28

-- ========================================
-- FileIdentificationRules 表
-- 用于存储基于路径、文件名、大小、哈希等多维度的文件识别规则
-- ========================================
CREATE TABLE IF NOT EXISTS FileIdentificationRules (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    RuleName VARCHAR(200) NOT NULL,
    RuleType VARCHAR(50) NOT NULL,           -- Extension, PathPattern, FileNamePattern, SizeRange, Hash, Combined
    
    -- 匹配条件
    PathPattern VARCHAR(500),                 -- 路径模式 (支持通配符 *, ?)
    FileNamePattern VARCHAR(200),             -- 文件名模式 (支持通配符)
    Extension VARCHAR(50),                    -- 扩展名
    MinSizeBytes INTEGER,                     -- 最小文件大小
    MaxSizeBytes INTEGER,                     -- 最大文件大小
    Hash VARCHAR(128),                        -- 哈希值
    HashType VARCHAR(20) DEFAULT 'MD5',       -- 哈希类型 (MD5, SHA256)
    
    -- 文件类型信息
    Category VARCHAR(100) NOT NULL,
    DisplayName VARCHAR(200) NOT NULL,
    Description TEXT,
    RiskLevel VARCHAR(20) DEFAULT 'Low',
    Icon VARCHAR(50),
    
    -- 规则元数据
    Priority INTEGER DEFAULT 100,             -- 优先级 (越高越优先)
    IsEnabled BOOLEAN DEFAULT 1,
    IsCaseSensitive BOOLEAN DEFAULT 0,
    Source VARCHAR(50) DEFAULT 'user',        -- system, user
    
    CreatedAt DATETIME DEFAULT CURRENT_TIMESTAMP,
    UpdatedAt DATETIME DEFAULT CURRENT_TIMESTAMP
);

-- 创建索引以提高查询性能
CREATE INDEX IF NOT EXISTS idx_fir_rule_type ON FileIdentificationRules(RuleType);
CREATE INDEX IF NOT EXISTS idx_fir_priority ON FileIdentificationRules(Priority DESC);
CREATE INDEX IF NOT EXISTS idx_fir_extension ON FileIdentificationRules(Extension);
CREATE INDEX IF NOT EXISTS idx_fir_enabled ON FileIdentificationRules(IsEnabled);

-- 更新数据库版本
INSERT INTO DatabaseVersion (Version, ReleaseDate, Description, IsCurrent)
VALUES ('1.5.0', CURRENT_TIMESTAMP, '添加 FileIdentificationRules 表支持多维度文件识别', 0);

UPDATE DatabaseVersion SET IsCurrent = 0 WHERE IsCurrent = 1;
UPDATE DatabaseVersion SET IsCurrent = 1 WHERE Version = '1.5.0';
