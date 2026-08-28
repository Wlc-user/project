# DJI Drone Simulator - One Click Launcher
# Starts DjiSim + AeroView (visualization) + AeroLine (keyboard control)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
Set-Location $root

Write-Host ""
Write-Host "=== DJI Drone Simulator ===" -ForegroundColor Cyan
Write-Host ""

# Clean up old processes
Get-Process | Where-Object {$_.ProcessName -like "*DjiSim*" -or $_.ProcessName -like "*AeroView*" -or $_.ProcessName -like "*AeroLine*" -or $_.ProcessName -like "*AeroSim*"} | Stop-Process -Force -ErrorAction SilentlyContinue
Start-Sleep -Seconds 1

Write-Host "[1/3] Building DjiSim..." -ForegroundColor Yellow
dotnet build "$root\DjiSim\DjiSim.csproj" --nologo -v minimal
if ($LASTEXITCODE -ne 0) {
    Write-Host "Build failed." -ForegroundColor Red
    exit 1
}
Write-Host "Build OK." -ForegroundColor Green
Write-Host ""

Write-Host "[2/3] Starting DjiSim (drone core)..." -ForegroundColor Yellow
$djiSim = Start-Process -FilePath "cmd" -ArgumentList "/c","cd /d $root && dotnet run --project DjiSim\DjiSim.csproj --no-build" -PassThru
Write-Host "DjiSim PID=$($djiSim.Id)" -ForegroundColor Green

Start-Sleep -Seconds 3

Write-Host "[3/3] Starting AeroLine (keyboard control)..." -ForegroundColor Yellow
$aeroLine = Start-Process -FilePath "cmd" -ArgumentList "/c","cd /d $root && dotnet run --project AeroLine\AeroLine.csproj --no-build" -PassThru
Write-Host "AeroLine PID=$($aeroLine.Id)" -ForegroundColor Green

Write-Host ""
Write-Host "=== All Started ===" -ForegroundColor Cyan
Write-Host ""
Write-Host "Windows:" -ForegroundColor Yellow
Write-Host "  1. DjiSim console   - drone physics" -ForegroundColor White
Write-Host "  2. AeroLine console - keyboard controls" -ForegroundColor White
Write-Host ""
Write-Host "Controls (in AeroLine window):" -ForegroundColor Yellow
Write-Host "  W/S = Forward/Backward" -ForegroundColor White
Write-Host "  A/D = Left/Right" -ForegroundColor White
Write-Host "  Q/E = Rotate" -ForegroundColor White
Write-Host "  R/F = Throttle up/down" -ForegroundColor White
Write-Host "  Space = Brake" -ForegroundColor White
Write-Host "  Backspace = Reset" -ForegroundColor White
Write-Host "  ESC = Quit" -ForegroundColor White
Write-Host ""
Write-Host "Flight Modes (in DjiSim window):" -ForegroundColor Yellow
Write-Host "  1 = P-Mode  2 = S-Mode  3 = A-Mode  4 = Manual" -ForegroundColor White
Write-Host "  H = Return to Home" -ForegroundColor White
Write-Host ""
Write-Host "Press any key to stop all..." -ForegroundColor Yellow
$null = $Host.UI.RawUI.ReadKey("NoEcho,IncludeKeyDown")

Write-Host "Stopping..." -ForegroundColor Yellow
Get-Process | Where-Object {$_.ProcessName -like "*DjiSim*" -or $_.ProcessName -like "*AeroLine*"} | Stop-Process -Force -ErrorAction SilentlyContinue
Write-Host "Done." -ForegroundColor Green
