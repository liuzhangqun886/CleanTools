# CleanTools File Cleanup Script
# Description: Delete redundant files from project root
# Usage: .\cleanup-files.ps1 [-WhatIf] [-Force]

param(
    [switch]$WhatIf,
    [switch]$Force
)

$ErrorActionPreference = "Stop"
$scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$projectRoot = Split-Path -Parent $scriptDir

Write-Host "=== CleanTools File Cleanup ===" -ForegroundColor Cyan
Write-Host "Project Root: $projectRoot"
if ($WhatIf) { Write-Host "[DRY RUN MODE]" -ForegroundColor Yellow }

# Files to delete
$filesToDelete = @(
    "FileTypes.db",
    "FileTypes.db-shm",
    "FileTypes.db-wal",
    "LEGACY_CLEANUP_PLAN.md",
    "PLUGIN_MIGRATION_PLAN.md",
    "--help",
    "ui_error.log"
)

# Verify primary database exists
$primaryDb = Join-Path $projectRoot "data\FileTypes.db"
if (-not (Test-Path $primaryDb)) {
    Write-Host "ERROR: Primary database not found at $primaryDb" -ForegroundColor Red
    exit 1
}
Write-Host "Primary database verified: $primaryDb" -ForegroundColor Green

$deletedCount = 0
$skippedCount = 0

foreach ($file in $filesToDelete) {
    $filePath = Join-Path $projectRoot $file
    if (Test-Path $filePath) {
        if ($WhatIf) {
            Write-Host "Would delete: $file" -ForegroundColor Yellow
        } else {
            try {
                Remove-Item $filePath -Force
                Write-Host "Deleted: $file" -ForegroundColor Green
                $deletedCount++
            } catch {
                Write-Host "Failed to delete: $file - $_" -ForegroundColor Red
                $skippedCount++
            }
        }
    } else {
        Write-Host "Not found (skipped): $file" -ForegroundColor Gray
        $skippedCount++
    }
}

Write-Host ""
Write-Host "=== Summary ===" -ForegroundColor Cyan
Write-Host "Deleted: $deletedCount files"
Write-Host "Skipped: $skippedCount files"
Write-Host "Cleanup completed!" -ForegroundColor Green
