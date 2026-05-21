# 批量修复构建问题脚本

Write-Host "=====================================" -ForegroundColor Cyan
Write-Host "批量修复构建问题" -ForegroundColor Cyan
Write-Host "=====================================" -ForegroundColor Cyan
Write-Host ""

# 1. 批量添加 using CleanTools.SDK.Enums; 到清理模块
Write-Host "1. 修复清理模块的 using 语句..." -ForegroundColor Yellow

$cleanerFiles = Get-ChildItem -Path "src\CleanTools.Core\Cleaners" -Filter "*.cs" -Recurse

foreach ($file in $cleanerFiles) {
    $content = Get-Content $file.FullName -Raw
    
    # 检查是否已经有 using CleanTools.SDK.Enums;
    if ($content -match "using CleanTools\.SDK\.Models;" -and 
        $content -notmatch "using CleanTools\.SDK\.Enums;") {
        
        # 在 using CleanTools.SDK.Models; 之前插入
        $newContent = $content -replace 
            "(using CleanTools\.SDK\.Abstractions;)", 
            "`$1`nusing CleanTools.SDK.Enums;"
        
        Set-Content -Path $file.FullName -Value $newContent -NoNewline
        Write-Host "  ✓ Fixed: $($file.Name)" -ForegroundColor Green
    }
}

# 2. 修复 ConfigFileDetectionService.cs 中的 File 调用
Write-Host "`n2. 修复 ConfigFileDetectionService.cs..." -ForegroundColor Yellow

$configFile = "src\CleanTools.Core\Services\SmartScan\ConfigFileDetectionService.cs"
if (Test-Path $configFile) {
    $content = Get-Content $configFile -Raw
    
    # 替换 File.ReadAllText 为 System.IO.File.ReadAllText
    $content = $content -replace "File\.ReadAllText", "System.IO.File.ReadAllText"
    $content = $content -replace "File\.ReadAllLines", "System.IO.File.ReadAllLines"
    
    Set-Content -Path $configFile -Value $content -NoNewline
    Write-Host "  ✓ Fixed: ConfigFileDetectionService.cs" -ForegroundColor Green
}

# 3. 修复 HeuristicAnalysisService.cs 中的 File 调用
Write-Host "`n3. 修复 HeuristicAnalysisService.cs..." -ForegroundColor Yellow

$heuristicFile = "src\CleanTools.Core\Services\SmartScan\HeuristicAnalysisService.cs"
if (Test-Path $heuristicFile) {
    $content = Get-Content $heuristicFile -Raw
    
    # 替换 File.Exists 为 System.IO.File.Exists
    $content = $content -replace "(?<!System\.IO\.)File\.Exists", "System.IO.File.Exists"
    $content = $content -replace "(?<!System\.IO\.)File\.GetLastWriteTime", "System.IO.File.GetLastWriteTime"
    
    Set-Content -Path $heuristicFile -Value $content -NoNewline
    Write-Host "  ✓ Fixed: HeuristicAnalysisService.cs" -ForegroundColor Green
}

Write-Host "`n=====================================" -ForegroundColor Cyan
Write-Host "修复完成！" -ForegroundColor Green
Write-Host "=====================================" -ForegroundColor Cyan
Write-Host ""
Write-Host "现在运行: dotnet build" -ForegroundColor Yellow
