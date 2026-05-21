-- Create tables if not exist
CREATE TABLE IF NOT EXISTS RogueFolderPatterns (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    FolderName TEXT NOT NULL UNIQUE,
    DisplayName TEXT,
    Description TEXT,
    RiskLevel TEXT DEFAULT 'High',
    Category TEXT DEFAULT 'Rogue',
    Source TEXT DEFAULT 'builtin',
    IsEnabled INTEGER DEFAULT 1,
    CreatedAt TEXT DEFAULT CURRENT_TIMESTAMP,
    UpdatedAt TEXT DEFAULT CURRENT_TIMESTAMP
);

CREATE TABLE IF NOT EXISTS RogueSignatures (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    SignatureName TEXT NOT NULL UNIQUE,
    DisplayName TEXT,
    Description TEXT,
    RiskLevel TEXT DEFAULT 'High',
    Source TEXT DEFAULT 'builtin',
    IsEnabled INTEGER DEFAULT 1,
    CreatedAt TEXT DEFAULT CURRENT_TIMESTAMP,
    UpdatedAt TEXT DEFAULT CURRENT_TIMESTAMP
);

CREATE TABLE IF NOT EXISTS RogueExcludePaths (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    PathPattern TEXT NOT NULL UNIQUE,
    Description TEXT,
    Source TEXT DEFAULT 'builtin',
    IsEnabled INTEGER DEFAULT 1,
    CreatedAt TEXT DEFAULT CURRENT_TIMESTAMP
);

CREATE TABLE IF NOT EXISTS RogueWhitelist (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    PathPattern TEXT NOT NULL UNIQUE,
    Description TEXT,
    Source TEXT DEFAULT 'user',
    IsEnabled INTEGER DEFAULT 1,
    CreatedAt TEXT DEFAULT CURRENT_TIMESTAMP
);

CREATE TABLE IF NOT EXISTS RogueMetadata (
    Key TEXT PRIMARY KEY,
    Value TEXT,
    UpdatedAt TEXT DEFAULT CURRENT_TIMESTAMP
);

-- Clear old online data
DELETE FROM RogueFolderPatterns WHERE Source = 'online';
DELETE FROM RogueSignatures WHERE Source = 'online';
