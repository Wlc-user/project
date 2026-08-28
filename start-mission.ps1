$root = "E:\Downloads\fly"
Set-Location $root

Write-Host "=== Drone Mission Simulator ===" -ForegroundColor Cyan
Write-Host ""

# 清理旧进程
Get-Process | Where-Object {$_.ProcessName -like "*DroneSim*" -or $_.ProcessName -like "*AeroLine*" -or $_.ProcessName -like "*AeroView*"} | Stop-Process -Force -ErrorAction SilentlyContinue
Start-Sleep -Seconds 2

# 构建
Write-Host "[Build]..." -ForegroundColor Yellow
dotnet build DroneSim\DroneSim.csproj --nologo -v minimal 2>&1 | Out-Null

# 启动3窗口
Write-Host "[1/3] DroneSim (Mission Control)..." -ForegroundColor Yellow
Start-Process cmd -ArgumentList "/k","title DroneSim-Mission && cd /d $root && dotnet run --project DroneSim\DroneSim.csproj --no-build"
Start-Sleep -Seconds 3

Write-Host "[2/3] AeroLine (Keyboard)..." -ForegroundColor Yellow
Start-Process cmd -ArgumentList "/k","title AeroLine-Keyboard && cd /d $root && dotnet run --project AeroLine\AeroLine.csproj --no-build"
Start-Sleep -Seconds 2

Write-Host "[3/3] AeroView (3D)..." -ForegroundColor Yellow
Start-Process cmd -ArgumentList "/k","title AeroView-3D && cd /d $root && dotnet run --project AeroView\AeroView.csproj --no-build"

Write-Host ""
Write-Host "=== Started ===" -ForegroundColor Green
Write-Host "  在DroneSim窗口按R开始任务" -ForegroundColor White
Write-Host "  在AeroLine窗口用键盘手动控制" -ForegroundColor White
Write-Host "  AeroView显示3D飞行" -ForegroundColor White