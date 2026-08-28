@echo off
chcp 65001 > nul
title AeroSim - 飞行训练模拟器（离线版）

echo ===============================================
echo   飞行训练模拟器 - 离线演示版
echo ===============================================
echo.
echo [1/2] 启动算法核心（AeroSim）...
start "AeroSim 算法核心" /MIN cmd /c "AeroSim\AeroSim.exe"

echo [2/2] 启动可视端（AeroView）...
timeout /t 1 /nobreak > nul
start "AeroView 可视端" AeroView\AeroView.exe

echo.
echo ===============================================
echo   已启动！请切换到 AeroView 窗口操作
echo ===============================================
echo.
echo 操作键：
echo   W/S = 升降舵（俯仰）
echo   A/D = 副翼（滚转）
echo   Q/E = 方向舵（偏航）
echo   R/F = 油门增/减
echo   Space = 刹车切换
echo   Backspace = 复位
echo   ESC = 退出
echo.
pause
