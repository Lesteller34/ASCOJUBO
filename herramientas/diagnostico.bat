@echo off
chcp 65001 >nul
cd /d "%~dp0.."
set "LOG=%~dp0diagnostico.log"
set "PATH=%PATH%;%USERPROFILE%\.dotnet\tools"
echo ==== %date% %time% ==== > "%LOG%"
echo ---- RUNTIMES ---- >> "%LOG%"
dotnet --list-runtimes >> "%LOG%" 2>&1
echo ---- EF VERBOSE ---- >> "%LOG%"
dotnet ef migrations list --project src\Ascojubo.Web --verbose >> "%LOG%" 2>&1
echo ==== FIN ==== >> "%LOG%"
timeout /t 3 >nul
