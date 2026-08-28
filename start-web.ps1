# 一键启动：C#物理引擎 + Web前端
Write-Host "=== 空战仿真Web启动 ===" -ForegroundColor Cyan

# 1. 启动C# HTTP服务器（后台）
Write-Host "[1/3] 启动C#物理引擎(:8081)..." -ForegroundColor Yellow
Set-Location "E:\Downloads\fly\AeroCombatGame"
$csharp = Start-Process dotnet -ArgumentList "run","--","--web" -PassThru -WindowStyle Hidden
Start-Sleep 3

# 验证C#
try {
    $null = Invoke-RestMethod "http://localhost:8081/" -TimeoutSec 2
    Write-Host "[√] C#物理引擎运行正常" -ForegroundColor Green
} catch {
    Write-Host "[×] C#启动失败" -ForegroundColor Red
}

# 2. 启动Node静态服务器
Write-Host "[2/3] 启动Web前端(:8080)..." -ForegroundColor Yellow
Set-Location "E:\Downloads\fly\AeroWeb"
$node = Start-Process npm -ArgumentList "start" -PassThru -WindowStyle Hidden
Start-Sleep 2

# 3. 打开浏览器
Write-Host "[3/3] 打开浏览器..." -ForegroundColor Yellow
Start-Process "http://localhost:8080"

Write-Host ""
Write-Host "=== 运行中 ===" -ForegroundColor Green
Write-Host "  浏览器: http://localhost:8080" -ForegroundColor White
Write-Host "  C# API: http://localhost:8081" -ForegroundColor White
Write-Host "  控制: W/S油门, ↑/↓俯仰, A/D滚转" -ForegroundColor White
Write-Host "  停止: 按任意键" -ForegroundColor Yellow

$null = $Host.UI.RawUI.ReadKey("NoEcho,IncludeKeyDown")

# 清理
Stop-Process -Id $csharp.Id -Force -ErrorAction SilentlyContinue
Stop-Process -Id $node.Id -Force -ErrorAction SilentlyContinue
Write-Host "已停止" -ForegroundColor Green
