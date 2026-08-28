@echo off
chcp 65001 > nul
echo 正在停止模拟器进程...
taskkill /F /IM AeroSim.exe 2>nul
taskkill /F /IM AeroView.exe 2>nul
echo 已停止
timeout /t 1 /nobreak > nul
