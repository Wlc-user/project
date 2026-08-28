# ============================================
# DJI Drone Simulator - Complete Launcher
# Starts: DjiSim + AeroLine + AeroView
# ============================================

$ErrorActionPreference = "Stop"
$root = "E:\Downloads\fly"
Set-Location $root

Write-Host ""
Write-Host "==========================================" -ForegroundColor Cyan
Write-Host "    DJI Drone Simulator - Full Launch" -ForegroundColor Cyan
Write-Host "==========================================" -ForegroundColor Cyan
Write-Host ""

# ========== Clean up old processes ==========
Write-Host "[Cleanup] Stopping old processes..." -ForegroundColor Yellow
Get-Process | Where-Object {$_.ProcessName -like "*DjiSim*" -or $_.ProcessName -like "*AeroView*" -or $_.ProcessName -like "*AeroLine*" -or $_.ProcessName -like "*AeroSim*"} | Stop-Process -Force -ErrorAction SilentlyContinue
Start-Sleep -Seconds 2
Write-Host "[Cleanup] Done." -ForegroundColor Green
Write-Host ""

# ========== Build ==========
Write-Host "[Build] Building DjiSim..." -ForegroundColor Yellow
dotnet build "$root\DjiSim\DjiSim.csproj" --nologo -v minimal 2>&1 | Out-Null
if ($LASTEXITCODE -ne 0) {
    Write-Host "[Build] FAILED - showing errors:" -ForegroundColor Red
    dotnet build "$root\DjiSim\DjiSim.csproj" --nologo -v minimal 2>&1 | Select-String "error" | Select-Object -First 5
    Read-Host "Press Enter to exit"
    exit 1
}
Write-Host "[Build] DjiSim OK." -ForegroundColor Green
Write-Host ""

# ========== Start DjiSim ==========
Write-Host "[1/3] Starting DjiSim (drone physics)..." -ForegroundColor Yellow
$djiSim = Start-Process -FilePath "cmd.exe" -ArgumentList "/k","title [DjiSim] Drone Physics && cd /d $root && dotnet run --project DjiSim\DjiSim.csproj --no-build" -PassThru
Write-Host "      DjiSim PID = $($djiSim.Id)" -ForegroundColor Green
Start-Sleep -Seconds 4

# ========== Start AeroLine ==========
Write-Host "[2/3] Starting AeroLine (keyboard control)..." -ForegroundColor Yellow
$aeroLine = Start-Process -FilePath "cmd.exe" -ArgumentList "/k","title [AeroLine] Keyboard Control && cd /d $root && dotnet run --project AeroLine\AeroLine.csproj --no-build" -PassThru
Write-Host "      AeroLine PID = $($aeroLine.Id)" -ForegroundColor Green
Start-Sleep -Seconds 2

# ========== Start AeroView ==========
Write-Host "[3/3] Starting AeroView (3D visualization)..." -ForegroundColor Yellow
$aeroView = Start-Process -FilePath "cmd.exe" -ArgumentList "/k","title [AeroView] 3D Visualization && cd /d $root && dotnet run --project AeroView\AeroView.csproj --no-build" -PassThru
Write-Host "      AeroView PID = $($aeroView.Id)" -ForegroundColor Green

Write-Host ""
Write-Host "==========================================" -ForegroundColor Cyan
Write-Host "    ALL SYSTEMS STARTED" -ForegroundColor Cyan
Write-Host "==========================================" -ForegroundColor Cyan
Write-Host ""
Write-Host "  [DjiSim]  - drone physics (60Hz)" -ForegroundColor White
Write-Host "  [AeroLine] - keyboard controls (50Hz UDP)" -ForegroundColor White
Write-Host "  [AeroView] - 3D OpenGL visualization" -ForegroundColor White
Write-Host ""
Write-Host "  Controls (in AeroLine or AeroView window):" -ForegroundColor Yellow
Write-Host "    W/S = Forward/Backward (pitch)" -ForegroundColor White
Write-Host "    A/D = Left/Right (roll)" -ForegroundColor White
Write-Host "    Q/E = Rotate (yaw)" -ForegroundColor White
Write-Host "    R/F = Throttle up/down" -ForegroundColor White
Write-Host "    Space = Brake" -ForegroundColor White
Write-Host "    Backspace = Reset position" -ForegroundColor White
Write-Host "    ESC = Quit" -ForegroundColor White
Write-Host ""
Write-Host "  Flight Modes (click DjiSim window, then press):" -ForegroundColor Yellow
Write-Host "    1 = P-Mode (Position Hold)" -ForegroundColor White
Write-Host "    2 = S-Mode (Sport)" -ForegroundColor White
Write-Host "    3 = A-Mode (Attitude)" -ForegroundColor White
Write-Host "    4 = Manual" -ForegroundColor White
Write-Host "    H = Return to Home" -ForegroundColor White
Write-Host ""
Write-Host "  Press any key in THIS window to stop all..." -ForegroundColor Yellow
$null = $Host.UI.RawUI.ReadKey("NoEcho,IncludeKeyDown")

# ========== Stop all ==========
Write-Host ""
Write-Host "[Stop] Shutting down..." -ForegroundColor Yellow
Get-Process | Where-Object {$_.ProcessName -like "*DjiSim*" -or $_.ProcessName -like "*AeroView*" -or $_.ProcessName -like "*AeroLine*"} | Stop-Process -Force -ErrorAction SilentlyContinue
Start-Sleep -Seconds 1
Write-Host "[Stop] Done." -ForegroundColor Green
