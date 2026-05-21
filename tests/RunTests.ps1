# CleanTools 测试运行脚本

Write-Host "=====================================" -ForegroundColor Cyan
Write-Host "CleanTools 单元测试" -ForegroundColor Cyan
Write-Host "=====================================" -ForegroundColor Cyan
Write-Host ""

# 设置工作目录
$scriptPath = Split-Path -Parent $MyInvocation.MyCommand.Path
Set-Location $scriptPath

# 运行测试
Write-Host "正在运行测试..." -ForegroundColor Yellow
Write-Host ""

dotnet test CleanTools.Core.Tests\CleanTools.Core.Tests.csproj `
    --logger "console;verbosity=detailed" `
    --collect:"XPlat Code Coverage"

$exitCode = $LASTEXITCODE

Write-Host ""
Write-Host "=====================================" -ForegroundColor Cyan

if ($exitCode -eq 0) {
    Write-Host "✓ 所有测试通过!" -ForegroundColor Green
} else {
    Write-Host "✗ 部分测试失败" -ForegroundColor Red
}

Write-Host "=====================================" -ForegroundColor Cyan

exit $exitCode
