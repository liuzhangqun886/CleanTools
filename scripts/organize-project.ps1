# CleanTools Project Organization Script
# Description: Move test resources to proper locations
# Usage: .\organize-project.ps1 [-WhatIf]

param(
    [switch]$WhatIf
)

$ErrorActionPreference = "Stop"
$scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$projectRoot = Split-Path -Parent $scriptDir

Write-Host "=== CleanTools Project Organization ===" -ForegroundColor Cyan
Write-Host "Project Root: $projectRoot"
if ($WhatIf) { Write-Host "[DRY RUN MODE]" -ForegroundColor Yellow }

# Move test whitelist folder
$sourceFolder = Join-Path $projectRoot "测试白名单"
$targetFolder = Join-Path $projectRoot "tests\TestData\Whitelist"

if (Test-Path $sourceFolder) {
    Write-Host "Found test whitelist folder: $sourceFolder"
    
    if ($WhatIf) {
        Write-Host "Would create: $targetFolder" -ForegroundColor Yellow
        Write-Host "Would move contents from: $sourceFolder" -ForegroundColor Yellow
    } else {
        # Create target directory
        if (-not (Test-Path $targetFolder)) {
            New-Item -ItemType Directory -Path $targetFolder -Force | Out-Null
            Write-Host "Created: $targetFolder" -ForegroundColor Green
        }
        
        # Move contents
        Get-ChildItem $sourceFolder | ForEach-Object {
            $dest = Join-Path $targetFolder $_.Name
            Move-Item $_.FullName $dest -Force
            Write-Host "Moved: $($_.Name)" -ForegroundColor Green
        }
        
        # Remove original folder
        Remove-Item $sourceFolder -Force
        Write-Host "Removed original folder: $sourceFolder" -ForegroundColor Green
    }
} else {
    Write-Host "Test whitelist folder not found (skipped)" -ForegroundColor Gray
}

Write-Host ""
Write-Host "Project organization completed!" -ForegroundColor Green
