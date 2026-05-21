# CleanTools 安装验证脚本
# 版本: 1.0.0

Write-Host "`n========================================" -ForegroundColor Cyan
Write-Host "  CleanTools 安装验证" -ForegroundColor Cyan
Write-Host "========================================`n" -ForegroundColor Cyan

$allPassed = $true

# 1. 检查 .NET SDK
Write-Host "1. 检查 .NET SDK..." -NoNewline
try {
    $dotnetVersion = dotnet --version
    if ($dotnetVersion -match "^8\.") {
        Write-Host " ✅ 通过 (版本: $dotnetVersion)" -ForegroundColor Green
    } else {
        Write-Host " ⚠️  警告 (版本: $dotnetVersion，推荐 8.0+)" -ForegroundColor Yellow
    }
} catch {
    Write-Host " ❌ 失败 (.NET SDK 未安装)" -ForegroundColor Red
    $allPassed = $false
}

# 2. 检查 Everything64.dll
Write-Host "2. 检查 Everything64.dll..." -NoNewline
if (Test-Path "libs\Everything64.dll") {
    $fileSize = (Get-Item "libs\Everything64.dll").Length
    Write-Host " ✅ 通过 (大小: $([math]::Round($fileSize/1KB, 2)) KB)" -ForegroundColor Green
} else {
    Write-Host " ❌ 失败 (文件不存在)" -ForegroundColor Red
    $allPassed = $false
}

# 3. 检查 Everything 进程
Write-Host "3. 检查 Everything 进程..." -NoNewline
$everythingProcess = Get-Process -Name "Everything" -ErrorAction SilentlyContinue
if ($everythingProcess) {
    Write-Host " ✅ 通过 (Everything 正在运行)" -ForegroundColor Green
} else {
    Write-Host " ⚠️  警告 (Everything 未运行)" -ForegroundColor Yellow
    Write-Host "   提示: 请启动 Everything 应用以获得最佳体验" -ForegroundColor Gray
}

# 4. 编译项目
Write-Host "4. 编译项目..." -NoNewline
$buildOutput = dotnet build --nologo --verbosity quiet 2>&1
if ($LASTEXITCODE -eq 0) {
    Write-Host " ✅ 通过" -ForegroundColor Green
} else {
    Write-Host " ❌ 失败" -ForegroundColor Red
    Write-Host $buildOutput -ForegroundColor Red
    $allPassed = $false
}

# 5. 检查输出目录中的 DLL
Write-Host "5. 检查输出目录..." -NoNewline
if (Test-Path "src\CleanTools.Core\bin\Debug\net8.0\Everything64.dll") {
    Write-Host " ✅ 通过 (Everything64.dll 已复制)" -ForegroundColor Green
} else {
    Write-Host " ❌ 失败 (DLL 未复制到输出目录)" -ForegroundColor Red
    $allPassed = $false
}

# 6. 运行测试
Write-Host "6. 运行测试..." -NoNewline
$testOutput = dotnet test tests/CleanTools.Core.Tests --filter "FullyQualifiedName~EverythingServiceTests" --nologo --verbosity quiet 2>&1
if ($LASTEXITCODE -eq 0) {
    # 提取测试结果
    $testResult = $testOutput | Select-String "已通过.*通过:\s+(\d+)" 
    if ($testResult) {
        $passedCount = $testResult.Matches.Groups[1].Value
        Write-Host " ✅ 通过 ($passedCount 个测试)" -ForegroundColor Green
    } else {
        Write-Host " ✅ 通过" -ForegroundColor Green
    }
} else {
    Write-Host " ❌ 失败" -ForegroundColor Red
    $allPassed = $false
}

# 7. 检查项目结构
Write-Host "7. 检查项目结构..." -NoNewline
$requiredDirs = @(
    "src\CleanTools.SDK",
    "src\CleanTools.Core",
    "src\CleanTools.PluginHost",
    "src\CleanTools.UI",
    "plugins\CleanTools.Plugins.System",
    "tests\CleanTools.Core.Tests",
    "Docs"
)

$missingDirs = @()
foreach ($dir in $requiredDirs) {
    if (!(Test-Path $dir)) {
        $missingDirs += $dir
    }
}

if ($missingDirs.Count -eq 0) {
    Write-Host " ✅ 通过 (所有目录存在)" -ForegroundColor Green
} else {
    Write-Host " ⚠️  警告 (缺少 $($missingDirs.Count) 个目录)" -ForegroundColor Yellow
    foreach ($dir in $missingDirs) {
        Write-Host "   - $dir" -ForegroundColor Gray
    }
}

# 总结
Write-Host "`n========================================" -ForegroundColor Cyan
if ($allPassed) {
    Write-Host "  ✅ 所有检查通过！" -ForegroundColor Green
    Write-Host "  CleanTools 已准备就绪" -ForegroundColor Green
} else {
    Write-Host "  ⚠️  部分检查未通过" -ForegroundColor Yellow
    Write-Host "  请查看上面的错误信息" -ForegroundColor Yellow
}
Write-Host "========================================`n" -ForegroundColor Cyan

# 显示下一步操作
if ($allPassed) {
    Write-Host "下一步操作:" -ForegroundColor Cyan
    Write-Host "  1. 运行 UI 应用: dotnet run --project src/CleanTools.UI" -ForegroundColor White
    Write-Host "  2. 运行所有测试: dotnet test" -ForegroundColor White
    Write-Host "  3. 查看文档: Docs/README.md" -ForegroundColor White
    Write-Host ""
}

# 返回状态
exit $(if ($allPassed) { 0 } else { 1 })
