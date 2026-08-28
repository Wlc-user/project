# ========================================
# 空战仿真系统 - 全流程启动
# ========================================
$ErrorActionPreference = "Continue"
$root = "E:\Downloads\fly"

Clear-Host
Write-Host "╔══════════════════════════════════════════════════════════╗" -ForegroundColor Cyan
Write-Host "║        空 战 仿 真 系 统 - 全 流 程 启 动              ║" -ForegroundColor Cyan
Write-Host "╚══════════════════════════════════════════════════════════╝" -ForegroundColor Cyan
Write-Host ""
Write-Host "数据链路检查..." -ForegroundColor Yellow
Write-Host ""

$modules = @(
    @{ Name = "物理引擎"; Path = "$root\AeroCombat.Core\AeroCombat.Core\Flight\SixDOF.cs" },
    @{ Name = "气动模型"; Path = "$root\AeroCombat.Core\AeroCombat.Core\Aerodynamics\DatcomStyleAeroModel.cs" },
    @{ Name = "共享内存"; Path = "$root\AeroCombat.Core\AeroCombat.Core\Network\SharedMemory\SharedMemoryCombatSystem.cs" },
    @{ Name = "状态机"; Path = "$root\AeroCombat.Core\AeroCombat.Core\Domain\FullStateMachine.cs" },
    @{ Name = "推演引擎"; Path = "$root\AirCombatSim\Combat\RealisticDecision.cs" },
    @{ Name = "贝叶斯决策"; Path = "$root\ShipSim\BayesianDecision.cs" },
    @{ Name = "船舶水动"; Path = "$root\ShipSim\ShipDynamics.cs" },
    @{ Name = "CFD验证"; Path = "$root\AeroCFD\Program.cs" }
)

$allOk = $true
foreach ($m in $modules) {
    if (Test-Path $m.Path) {
        Write-Host "  [OK] $($m.Name)" -ForegroundColor Green
    } else {
        Write-Host "  [MISSING] $($m.Name)" -ForegroundColor Red
        $allOk = $false
    }
}

Write-Host ""
if ($allOk) {
    Write-Host "  数据链路: 完整 OK" -ForegroundColor Green
} else {
    Write-Host "  数据链路: 不完整" -ForegroundColor Red
}
Write-Host ""

Write-Host "[1] 核心引擎验证" -ForegroundColor Yellow
Write-Host "[2] 空战推演" -ForegroundColor Yellow
Write-Host "[3] 船舶仿真" -ForegroundColor Yellow
Write-Host "[4] 贝叶斯决策" -ForegroundColor Yellow
Write-Host "[5] 编译全部" -ForegroundColor Yellow
Write-Host "[6] 可视化报告" -ForegroundColor Yellow
Write-Host "[Q] 退出" -ForegroundColor Yellow
Write-Host ""
$choice = Read-Host "选择"

switch ($choice.ToUpper()) {
    "1" { Set-Location "$root\AeroCFD"; dotnet run }
    "2" { Set-Location "$root\AirCombatSim"; dotnet run }
    "3" { Set-Location "$root\ShipSim"; dotnet run }
    "4" { Set-Location "$root\ShipSim"; dotnet run }
    "5" {
        Set-Location "$root"
        dotnet build "$root\AeroCombat.Core\AeroCombat.Core\AeroCombat.Core.csproj" --nologo -v quiet
        dotnet build "$root\AirCombatSim\AirCombatSim.csproj" --nologo -v quiet
        dotnet build "$root\ShipSim\ShipSim.csproj" --nologo -v quiet
        dotnet build "$root\AeroCFD\AeroCFD.csproj" --nologo -v quiet
        Write-Host "编译完成" -ForegroundColor Green
    }
    "6" {
        Start-Process "$root\EVIDENCE_REPORT.html"
        Start-Process "$root\knowledge_graph.html"
        Write-Host "报告已打开" -ForegroundColor Green
    }
}