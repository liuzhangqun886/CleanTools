# CleanTools Project Cleanup Orchestrator
# Description: Coordinate all cleanup operations
# Usage: .\cleanup-project.ps1 [-Backup] [-Verify] [-WhatIf]

param(
    [switch]$Backup,
    [switch]$Verify,
    [switch]$WhatIf
)

$ErrorActionPreference = "Stop"
$scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$projectRoot = Split-Path -Parent $scriptDir

Write-Host "========================================" -ForegroundColor Cyan
Write-Host "  CleanTools Project Cleanup" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "Project Root: $projectRoot"
Write-Host "Timestamp: $(Get-Date -Format 'yyyy-MM-dd HH:mm:ss')"
if ($WhatIf) { Write-Host "[DRY RUN MODE]" -ForegroundColor Yellow }
Write-Host ""

$dbPath = Join-Path $projectRoot "data\FileTypes.db"
$migrationScript = Join-Path $projectRoot "data\migrations\004_cleanup_redundant_tables.sql"

# Step 1: Create backup if requested
if ($Backup) {
    Write-Host "=== Step 1: Creating Backup ===" -ForegroundColor Cyan
    $backupDir = Join-Path $projectRoot "data\backups"
    if (-not (Test-Path $backupDir)) {
        New-Item -ItemType Directory -Path $backupDir -Force | Out-Null
    }
    $timestamp = Get-Date -Format "yyyyMMdd_HHmmss"
    $backupPath = Join-Path $backupDir "FileTypes_Backup_$timestamp.db"
    
    if ($WhatIf) {
        Write-Host "Would backup to: $backupPath" -ForegroundColor Yellow
    } else {
        Copy-Item $dbPath $backupPath
        Write-Host "Backup created: $backupPath" -ForegroundColor Green
    }
    Write-Host ""
}

# Step 2: Execute database migration
Write-Host "=== Step 2: Database Migration ===" -ForegroundColor Cyan
if (Test-Path $migrationScript) {
    if ($WhatIf) {
        Write-Host "Would execute: $migrationScript" -ForegroundColor Yellow
    } else {
        try {
            $sqlContent = Get-Content $migrationScript -Raw
            # Use sqlite3 to execute the migration
            $sqlContent | sqlite3 $dbPath
            Write-Host "Database migration completed" -ForegroundColor Green
        } catch {
            Write-Host "Migration failed: $_" -ForegroundColor Red
            if ($Backup) {
                Write-Host "Restoring from backup..." -ForegroundColor Yellow
                Copy-Item $backupPath $dbPath -Force
                Write-Host "Database restored from backup" -ForegroundColor Green
            }
            exit 1
        }
    }
} else {
    Write-Host "Migration script not found: $migrationScript" -ForegroundColor Red
    exit 1
}
Write-Host ""

# Step 3: Execute file cleanup
Write-Host "=== Step 3: File Cleanup ===" -ForegroundColor Cyan
$cleanupScript = Join-Path $scriptDir "cleanup-files.ps1"
if ($WhatIf) {
    & $cleanupScript -WhatIf
} else {
    & $cleanupScript -Force
}
Write-Host ""

# Step 4: Execute project organization
Write-Host "=== Step 4: Project Organization ===" -ForegroundColor Cyan
$organizeScript = Join-Path $scriptDir "organize-project.ps1"
if ($WhatIf) {
    & $organizeScript -WhatIf
} else {
    & $organizeScript
}
Write-Host ""

# Step 5: Verify if requested
if ($Verify) {
    Write-Host "=== Step 5: Verification ===" -ForegroundColor Cyan
    
    # Check required tables exist
    $requiredTables = @("FileTypes", "Categories", "WhitelistRules", "PluginStates", "PluginConfigs")
    $tablesQuery = "SELECT name FROM sqlite_master WHERE type='table';"
    $existingTables = ($tablesQuery | sqlite3 $dbPath) -split "`n"
    
    $allTablesExist = $true
    foreach ($table in $requiredTables) {
        if ($existingTables -contains $table) {
            Write-Host "  [OK] Table exists: $table" -ForegroundColor Green
        } else {
            Write-Host "  [FAIL] Table missing: $table" -ForegroundColor Red
            $allTablesExist = $false
        }
    }
    
    # Check redundant tables are removed
    $redundantTables = @("PluginConfigurations", "PluginRegistry")
    foreach ($table in $redundantTables) {
        if ($existingTables -contains $table) {
            Write-Host "  [WARN] Redundant table still exists: $table" -ForegroundColor Yellow
        } else {
            Write-Host "  [OK] Redundant table removed: $table" -ForegroundColor Green
        }
    }
    
    # Check obsolete records are removed
    $obsoleteCheck = "SELECT COUNT(*) FROM PluginStates WHERE PluginId LIKE '%chrome' OR PluginId LIKE '%edge' OR PluginId LIKE '%windowstemp' OR PluginId LIKE '%prefetch' OR PluginId LIKE '%thumbnailcache' OR PluginId LIKE '%windowslogs';"
    $obsoleteCount = ($obsoleteCheck | sqlite3 $dbPath)
    if ($obsoleteCount -eq "0") {
        Write-Host "  [OK] Obsolete plugin records removed" -ForegroundColor Green
    } else {
        Write-Host "  [WARN] $obsoleteCount obsolete records still exist" -ForegroundColor Yellow
    }
    
    Write-Host ""
}

Write-Host "========================================" -ForegroundColor Cyan
Write-Host "  Cleanup Completed Successfully!" -ForegroundColor Green
Write-Host "========================================" -ForegroundColor Cyan
