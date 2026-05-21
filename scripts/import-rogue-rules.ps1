# Import rogue software rules to database
# From SoftCnKiller local data files

param(
    [string]$DatabasePath = ".\data\FileTypes.db",
    [string]$FolderFile = ".\tools\SoftCnKiller2.85\Data\folder.txt",
    [string]$SignFile = ".\tools\SoftCnKiller2.85\Data\sign.txt",
    [string]$WhiteFile = ".\tools\SoftCnKiller2.85\Data\whitepath.txt"
)

# Check if files exist
if (-not (Test-Path $DatabasePath)) {
    Write-Error "Database file not found: $DatabasePath"
    exit 1
}

if (-not (Test-Path $FolderFile)) {
    Write-Error "folder.txt not found: $FolderFile"
    exit 1
}

if (-not (Test-Path $SignFile)) {
    Write-Error "sign.txt not found: $SignFile"
    exit 1
}

Write-Host "Starting import of rogue software rules..." -ForegroundColor Cyan
Write-Host "Database: $DatabasePath"
Write-Host "Folder patterns: $FolderFile"
Write-Host "Signature blacklist: $SignFile"

# Load SQLite assembly
$sqliteDll = ".\src\CleanTools.UI\bin\Debug\net8.0-windows\System.Data.SQLite.dll"
if (Test-Path $sqliteDll) {
    Add-Type -Path $sqliteDll -ErrorAction SilentlyContinue
} else {
    Write-Error "SQLite DLL not found. Please build the project first."
    exit 1
}

# Read file content (supports GBK and UTF-8)
function Read-FileContent {
    param([string]$Path)
    
    $bytes = [System.IO.File]::ReadAllBytes($Path)
    
    # Check BOM
    if ($bytes.Length -ge 3 -and $bytes[0] -eq 0xEF -and $bytes[1] -eq 0xBB -and $bytes[2] -eq 0xBF) {
        return [System.Text.Encoding]::UTF8.GetString($bytes, 3, $bytes.Length - 3)
    }
    
    # Try UTF-8 first
    try {
        $utf8 = [System.Text.UTF8Encoding]::new($false, $true)
        return $utf8.GetString($bytes)
    } catch {
        # Fallback to system default (usually GBK on Chinese Windows)
        return [System.Text.Encoding]::Default.GetString($bytes)
    }
}

# Read and parse files
$folderContent = Read-FileContent -Path $FolderFile
$signContent = Read-FileContent -Path $SignFile

$folders = $folderContent -split "`r?`n" | Where-Object { $_.Trim() -ne "" -and -not $_.StartsWith("#") }
$signatures = $signContent -split "`r?`n" | Where-Object { $_.Trim() -ne "" -and -not $_.StartsWith("#") }

Write-Host "Found $($folders.Count) folder patterns" -ForegroundColor Green
Write-Host "Found $($signatures.Count) signature entries" -ForegroundColor Green

# Read whitelist if exists
$whitelist = @()
if (Test-Path $WhiteFile) {
    $whiteContent = Read-FileContent -Path $WhiteFile
    $whitelist = $whiteContent -split "`r?`n" | Where-Object { $_.Trim() -ne "" -and -not $_.StartsWith("#") }
    Write-Host "Found $($whitelist.Count) whitelist entries" -ForegroundColor Green
}

# Connect to database
$connectionString = "Data Source=$DatabasePath;Version=3;"
$connection = New-Object System.Data.SQLite.SQLiteConnection($connectionString)
$connection.Open()

try {
    # Begin transaction
    $transaction = $connection.BeginTransaction()
    
    # Ensure tables exist
    $createTablesSql = @"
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
"@
    
    $cmd = $connection.CreateCommand()
    $cmd.CommandText = $createTablesSql
    $cmd.ExecuteNonQuery() | Out-Null
    
    # Clear old online data
    Write-Host "Clearing old data..." -ForegroundColor Yellow
    $cmd.CommandText = "DELETE FROM RogueFolderPatterns WHERE Source = 'online'"
    $cmd.ExecuteNonQuery() | Out-Null
    $cmd.CommandText = "DELETE FROM RogueSignatures WHERE Source = 'online'"
    $cmd.ExecuteNonQuery() | Out-Null
    
    # Import folder patterns
    Write-Host "Importing folder patterns..." -ForegroundColor Yellow
    $cmd.CommandText = "INSERT OR REPLACE INTO RogueFolderPatterns (FolderName, Source, IsEnabled, UpdatedAt) VALUES (@name, 'online', 1, datetime('now'))"
    $cmd.Parameters.Clear()
    $param = $cmd.Parameters.Add("@name", [System.Data.DbType]::String)
    
    $count = 0
    foreach ($folder in $folders) {
        $param.Value = $folder.Trim()
        $cmd.ExecuteNonQuery() | Out-Null
        $count++
        if ($count % 100 -eq 0) {
            Write-Host "  Imported $count folder patterns..."
        }
    }
    Write-Host "  Completed: $count folder patterns" -ForegroundColor Green
    
    # Import signature blacklist
    Write-Host "Importing signature blacklist..." -ForegroundColor Yellow
    $cmd.CommandText = "INSERT OR REPLACE INTO RogueSignatures (SignatureName, Source, IsEnabled, UpdatedAt) VALUES (@name, 'online', 1, datetime('now'))"
    $cmd.Parameters.Clear()
    $param = $cmd.Parameters.Add("@name", [System.Data.DbType]::String)
    
    $count = 0
    foreach ($sign in $signatures) {
        $param.Value = $sign.Trim()
        $cmd.ExecuteNonQuery() | Out-Null
        $count++
    }
    Write-Host "  Completed: $count signatures" -ForegroundColor Green
    
    # Import whitelist
    if ($whitelist.Count -gt 0) {
        Write-Host "Importing whitelist..." -ForegroundColor Yellow
        $cmd.CommandText = "INSERT OR IGNORE INTO RogueWhitelist (PathPattern, Source, IsEnabled) VALUES (@path, 'online', 1)"
        $cmd.Parameters.Clear()
        $param = $cmd.Parameters.Add("@path", [System.Data.DbType]::String)
        
        foreach ($white in $whitelist) {
            $param.Value = $white.Trim()
            $cmd.ExecuteNonQuery() | Out-Null
        }
        Write-Host "  Completed: $($whitelist.Count) whitelist entries" -ForegroundColor Green
    }
    
    # Record update time
    $cmd.CommandText = "INSERT OR REPLACE INTO RogueMetadata (Key, Value) VALUES ('LastUpdateTime', datetime('now'))"
    $cmd.Parameters.Clear()
    $cmd.ExecuteNonQuery() | Out-Null
    
    $stats = "Folders:$($folders.Count),Signs:$($signatures.Count),White:$($whitelist.Count)"
    $cmd.CommandText = "INSERT OR REPLACE INTO RogueMetadata (Key, Value) VALUES ('LastUpdateStats', '$stats')"
    $cmd.ExecuteNonQuery() | Out-Null
    
    # Commit transaction
    $transaction.Commit()
    
    Write-Host ""
    Write-Host "========================================" -ForegroundColor Cyan
    Write-Host "Import completed!" -ForegroundColor Green
    Write-Host "  Folder patterns: $($folders.Count)" -ForegroundColor White
    Write-Host "  Signatures: $($signatures.Count)" -ForegroundColor White
    Write-Host "  Whitelist: $($whitelist.Count)" -ForegroundColor White
    Write-Host "========================================" -ForegroundColor Cyan
    
} catch {
    $transaction.Rollback()
    Write-Error "Import failed: $_"
} finally {
    $connection.Close()
}
