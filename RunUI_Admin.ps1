# Clean, rebuild, and run CleanTools UI
# Run this script with: powershell -ExecutionPolicy Bypass -File RunUI_Admin.ps1

Set-Location $PSScriptRoot

Write-Host "========================================" -ForegroundColor Cyan
Write-Host "CleanTools - Clean, Build and Run" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host ""

# Step 1: Clean
Write-Host "[1/2] Cleaning build artifacts..." -ForegroundColor Yellow
Write-Host ""
dotnet clean .\src\CleanTools.UI\CleanTools.UI.csproj -q
if ($LASTEXITCODE -ne 0) {
    Write-Host "❌ Clean failed!" -ForegroundColor Red
    Read-Host "Press Enter to exit"
    exit 1
}
Write-Host "✅ Clean completed" -ForegroundColor Green
Write-Host ""

# Step 2: Rebuild
Write-Host "[2/2] Rebuilding solution..." -ForegroundColor Yellow
Write-Host ""
dotnet build .\src\CleanTools.UI\CleanTools.UI.csproj -q
if ($LASTEXITCODE -ne 0) {
    Write-Host "❌ Build failed!" -ForegroundColor Red
    Read-Host "Press Enter to exit"
    exit 1
}
Write-Host "✅ Build completed" -ForegroundColor Green
Write-Host ""

# Step 3: Run
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "Starting CleanTools UI..." -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host ""

$exePath = ".\src\CleanTools.UI\bin\Debug\net8.0-windows\CleanTools.UI.exe"
if (Test-Path $exePath) {
    & $exePath
    $exitCode = $LASTEXITCODE
} else {
    Write-Host "❌ Executable not found: $exePath" -ForegroundColor Red
    $exitCode = 1
}

Write-Host ""
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "Exit Code: $exitCode" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host ""
Read-Host "Press Enter to exit"
